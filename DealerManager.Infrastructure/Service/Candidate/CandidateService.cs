using AutoMapper;
#nullable enable
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.FilterDtos.Candidate;
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.Candidate;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using DealerManager.Application.IService.Validations.Candidate;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Infrastructure.Service.Candidate
{
    public class CandidateService : ICandidateService
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly ICandidateFinancialCalculator calculator;
        private readonly TimeProvider timeProvider;
        private readonly IMapper mapper;
        private readonly ICandidateValidationService candidateValidationService;
        private readonly ICandidateEstimateValidationService candidateEstimateValidationService;

        public CandidateService(
            IUnitOfWork unitOfWork,
            ICandidateFinancialCalculator calculator,
            TimeProvider timeProvider, IMapper mapper,
            ICandidateValidationService candidateValidationService,
            ICandidateEstimateValidationService candidateEstimateValidationService)
        {
            this.unitOfWork = unitOfWork;
            this.calculator = calculator;
            this.timeProvider = timeProvider;
            this.mapper = mapper;
            this.candidateValidationService = candidateValidationService;
            this.candidateEstimateValidationService = candidateEstimateValidationService;
        }

        public async Task<CandidateDetailsDto> CreateCandidate(CreateCandidateRequest request, CancellationToken cancellationToken)
        {
            candidateValidationService.CreateValidation(request);
            var now = timeProvider.GetUtcNow();

            cancellationToken.ThrowIfCancellationRequested();

            var candidate = new CandidateEntity
            {
                AcquisitionType = request.AcquisitionType,
                AuctionDetails = request.AuctionDetails == null ? null : ApplyAuctionDetails(new CandidateAuctionDetails(), request.AuctionDetails),
                Make = request.Make.Trim(),
                Model = request.Model.Trim(),
                Year = request.Year,
                Mileage = request.Mileage,
                AskingPrice = request.AskingPrice,
                Vin = Normalize(request.Vin)?.ToUpperInvariant(),
                Notes = Normalize(request.Notes),
                Status = CandidateStatus.UnderReview,
                CreatedAt = now,
                RejectedAt = null,
                PurchasedAt = null
            };

            await unitOfWork.Candidates.Create(candidate);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return ToDetails(candidate);
        }

        public async Task<CandidateListResultDto> GetCandidates(CandidateFilterDto filter, CancellationToken cancellationToken)
        {
            filter ??= new CandidateFilterDto();
            candidateValidationService.FilterValidation(filter);

            var (entities, totalCount) = await unitOfWork.Candidates.GetAll(
                filter, cancellationToken,
                orderBy: query => query.OrderByDescending(candidate => candidate.Id));

            // Load only the latest estimates for the page in one batch (no N+1 or full histories).
            var candidateIds = entities.Select(candidate => candidate.Id).ToList();
            var estimateQuery = unitOfWork.CandidateEstimates.GetQueryByProperties(_ => true);
            var latestEstimates = candidateIds.Count == 0 ? [] : await unitOfWork.CandidateEstimates.GetListByProperties(
                estimate => candidateIds.Contains(estimate.CandidateId)
                    && !estimateQuery.Any(newer => newer.CandidateId == estimate.CandidateId
                        && (newer.Version > estimate.Version || (newer.Version == estimate.Version && newer.Id > estimate.Id))),
                cancellationToken, query => query.Include(estimate => estimate.CandidateEstimateItems));
            var latestByCandidate = latestEstimates.ToDictionary(estimate => estimate.CandidateId);

            return new CandidateListResultDto
            {
                Items = entities.Select(candidate => ToListDto(candidate, latestByCandidate.GetValueOrDefault(candidate.Id))).ToList(),
                TotalCount = totalCount
            };
        }

        public async Task<CandidateDetailsDto> GetCandidateDetails(int id, CancellationToken cancellationToken)
        {
            var candidate = await LoadCandidate(id, cancellationToken);
            return ToDetails(candidate);
        }

        public Task<CandidateEstimateDto> CreateCandidateEstimate(CreateCandidateEstimateRequest request, CancellationToken cancellationToken)
        {
            candidateEstimateValidationService.ValidateProperties(request);

            var purchasePrice = request.Items.Single(item => item.Category == CostCategory.Purchase).EstimatedAmount;

            // Validate aggregate arithmetic before anything is tracked or written.
            calculator.Calculate(request.ExpectedSellingPrice, request.Items.Select(item => item.EstimatedAmount));

            return unitOfWork.ExecuteInTransaction(async token =>
            {
                var candidate = await unitOfWork.Candidates.GetById(request.CandidateId, token, query => query.AsTracking().Include(c => c.AuctionDetails));
                candidateValidationService.CandidateExistsValidation(candidate);
                candidateEstimateValidationService.CreateValidation(candidate, request);

                var highestVersion = await unitOfWork.CandidateEstimates.GetQueryByProperties(estimate => estimate.CandidateId == request.CandidateId)
                    .Select(estimate => (int?)estimate.Version).MaxAsync(token) ?? 0;
                candidateEstimateValidationService.VersionValidation(highestVersion);

                var estimate = new CandidateEstimate
                {
                    AuctionTerms = GetAuctionTerms(candidate, request),
                    CandidateId = request.CandidateId,
                    Version = highestVersion + 1,
                    ExpectedSellingPrice = request.ExpectedSellingPrice,
                    Notes = Normalize(request.Notes),
                    CreatedAt = timeProvider.GetUtcNow(),
                    IsDecisionSnapshot = false,
                    CandidateEstimateItems = request.Items.Select(item => new CandidateEstimateItem
                    {
                        Category = item.Category,
                        Description = item.Description?.Trim() ?? string.Empty,
                        EstimatedAmount = item.EstimatedAmount
                    }).ToList()
                };

                calculator.Calculate(estimate); // Includes fees/reserve; validate before tracking the new graph.

                // Leave inverse navigations unset until AddAsync performs EF relationship fixup.
                // BaseRepository.Create traverses the new graph before tracking it.
                await unitOfWork.CandidateEstimates.Create(estimate);
                // The current negotiated price and its estimate are committed together.
                if (candidate.AcquisitionType == CandidateAcquisitionType.DirectPurchase)
                    candidate.AskingPrice = purchasePrice;
                candidate.ExpectedSellingPrice = request.ExpectedSellingPrice;
                unitOfWork.Candidates.SetEntryModified(candidate);
                await unitOfWork.SaveChangesAsync(token);
                return ToEstimateDto(estimate);
            }, cancellationToken);
        }

        public async Task<IReadOnlyList<CandidateEstimateDto>> GetEstimateHistory(int candidateId, CancellationToken cancellationToken)
        {
            var candidate = await LoadCandidate(candidateId, cancellationToken);
            return candidate.CandidateEstimates.OrderByDescending(estimate => estimate.Version)
                .ThenByDescending(estimate => estimate.Id).Select(ToEstimateDto).ToList();
        }

        public Task<CandidateDetailsDto> ApproveCandidate(int id, CancellationToken cancellationToken)
        {
            return unitOfWork.ExecuteInTransaction(async token =>
            {
                var candidate = await LoadCandidate(id, token, tracking: true);
                candidateValidationService.ApproveValidation(candidate);

                if (candidate.Status != CandidateStatus.Approved)
                {
                    candidate.Status = CandidateStatus.Approved;
                    unitOfWork.Candidates.SetEntryModified(candidate);
                    await unitOfWork.SaveChangesAsync(token);
                }

                // Approval never changes historical estimates or chooses a decision snapshot.
                return ToDetails(candidate);
            }, cancellationToken);
        }

        public Task<CandidateDetailsDto> RejectCandidate(int id, RejectCandidateRequest request, CancellationToken cancellationToken)
        {
            candidateValidationService.ValidateProperties(request);
            return unitOfWork.ExecuteInTransaction(async token =>
            {
                var candidate = await LoadCandidate(id, token, tracking: true);
                candidateValidationService.RejectValidation(candidate);

                if (candidate.Status != CandidateStatus.Rejected)
                {
                    candidate.Status = CandidateStatus.Rejected;
                    candidate.RejectedAt = timeProvider.GetUtcNow();
                    var reason = Normalize(request.Reason);
                    if (reason != null)
                    {
                        var rejectionNote = $"Rejection reason: {reason}";
                        candidate.Notes = string.IsNullOrWhiteSpace(candidate.Notes)
                            ? rejectionNote : $"{candidate.Notes}\n{rejectionNote}";
                    }

                    unitOfWork.Candidates.SetEntryModified(candidate);
                    await unitOfWork.SaveChangesAsync(token);
                }

                return ToDetails(candidate);
            }, cancellationToken);
        }

        private async Task<CandidateEntity> LoadCandidate(int id, CancellationToken cancellationToken, bool tracking = false)
        {
            var candidate = await unitOfWork.Candidates.GetById(id, cancellationToken, query =>
                (tracking ? query.AsTracking() : query)
                    .Include(candidate => candidate.AuctionDetails)
                    .Include(candidate => candidate.Vehicle)
                    .Include(candidate => candidate.CandidateEstimates)
                    .ThenInclude(estimate => estimate.CandidateEstimateItems));
            candidateValidationService.CandidateExistsValidation(candidate);
            return candidate;
        }

        private CandidateListDto ToListDto(CandidateEntity candidate, CandidateEstimate? latest)
        {
            var analysis = latest == null ? null : calculator.Calculate(latest);
            return mapper.Map(candidate, new CandidateListDto
            {
                ExpectedSellingPrice = latest?.ExpectedSellingPrice, EstimatedTotalCost = analysis?.EstimatedTotalCost,
                ExpectedProfit = analysis?.ExpectedProfit, ExpectedRoi = analysis?.ExpectedRoi
            });
        }

        private CandidateDetailsDto ToDetails(CandidateEntity candidate)
        {
            var history = candidate.CandidateEstimates.OrderByDescending(estimate => estimate.Version)
                .ThenByDescending(estimate => estimate.Id).Select(ToEstimateDto).ToList();
            var latest = history.FirstOrDefault();
            return mapper.Map(candidate, new CandidateDetailsDto
            {
                ExpectedSellingPrice = latest?.ExpectedSellingPrice, EstimateHistory = history, LatestEstimate = latest,

                EstimatedTotalCost = latest?.FinancialAnalysis.EstimatedTotalCost,
                ExpectedProfit = latest?.FinancialAnalysis.ExpectedProfit,
                ExpectedRoi = latest?.FinancialAnalysis.ExpectedRoi
            });
        }

        private CandidateEstimateDto ToEstimateDto(CandidateEstimate estimate)
        {
            var auction = estimate.AuctionTerms == null ? null : calculator.CalculateAuction(estimate);
            return mapper.Map(estimate, new CandidateEstimateDto
            {
                FinancialAnalysis = auction?.FinancialAnalysis ?? calculator.Calculate(estimate),
                AuctionAnalysis = auction
            });
        }

        public async Task<AuctionEstimateAnalysisDto> PreviewAuctionEstimate(CreateCandidateEstimateRequest request, CancellationToken cancellationToken)
        {
            candidateEstimateValidationService.ValidateProperties(request);
            var candidate = await unitOfWork.Candidates.GetById(request.CandidateId, cancellationToken, q => q.Include(c => c.AuctionDetails));
            candidateValidationService.CandidateExistsValidation(candidate);
            candidateEstimateValidationService.PreviewValidation(candidate, request);
            return calculator.CalculateAuction(new CandidateEstimate
            {
                ExpectedSellingPrice = request.ExpectedSellingPrice,
                AuctionTerms = GetAuctionTerms(candidate, request),
                CandidateEstimateItems = request.Items.Select(i => new CandidateEstimateItem {
                    Category = i.Category, EstimatedAmount = i.EstimatedAmount
                }).ToList()
            });
        }

        private CandidateAuctionEstimateTerms? GetAuctionTerms(CandidateEntity candidate, CreateCandidateEstimateRequest request)
        {
            if (candidate.AcquisitionType == CandidateAcquisitionType.DirectPurchase)
                return null;
            var terms = mapper.Map<CandidateAuctionEstimateTerms>(request.AuctionTerms);
            // The version captures the current personal limit; clients cannot overwrite it through an estimate.
            terms.PersonalMaxBid = candidate.AuctionDetails?.MaxBid;
            return terms;
        }

        public Task<CandidateDetailsDto> UpdateAuctionDetails(int id, CandidateAuctionDetailsDto request, CancellationToken cancellationToken)
        {
            candidateValidationService.AuctionDetailsValidation(request);
            return unitOfWork.ExecuteInTransaction(async token =>
            {
                var candidate = await LoadCandidate(id, token, tracking: true);
                candidateValidationService.UpdateAuctionDetailsValidation(candidate);
                ApplyAuctionDetails(candidate.AuctionDetails!, request);
                await unitOfWork.SaveChangesAsync(token);
                return ToDetails(candidate);
            }, cancellationToken);
        }

        private static CandidateAuctionDetails ApplyAuctionDetails(CandidateAuctionDetails target, CandidateAuctionDetailsDto request)
        {
            target.Platform = request.Platform.Trim();
            target.LotNumber = request.LotNumber.Trim();
            target.ListingUrl = Normalize(request.ListingUrl);
            target.Country = Normalize(request.Country);
            target.EndsAt = request.EndsAt?.ToUniversalTime();
            target.ObservedBid = request.ObservedBid;
            target.MaxBid = request.MaxBid;
            return target;
        }

        private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
