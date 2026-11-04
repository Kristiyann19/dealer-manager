// Numeric values match DealerManager.Domain.Enums and the API JSON contract.
export enum CandidateAcquisitionType {
  DirectPurchase = 0,
  Auction = 1,
}
export interface CandidateAuctionDetails {
  platform: string;
  lotNumber: string;
  listingUrl: string | null;
  country: string | null;
  endsAt: string | null;
  observedBid: number | null;
  maxBid: number | null;
}

export enum CandidateStatus {
  UnderReview = 0,
  Approved = 1,
  Rejected = 2,
  Purchased = 3,
}
export enum CostCategory {
  Purchase = 0,
  Transport = 1,
  Repair = 2,
  Parts = 3,
  Labor = 4,
  Cleaning = 5,
  Detailing = 6,
  Documents = 7,
  Registration = 8,
  AuctionFee = 9,
  Taxes = 10,
  Fuel = 11,
  Advertising = 12,
  Other = 13,
}
export const CANDIDATE_STATUS_LABELS: Record<CandidateStatus, string> = {
  [CandidateStatus.UnderReview]: 'status.Under Review',
  [CandidateStatus.Approved]: 'status.Approved',
  [CandidateStatus.Rejected]: 'status.Rejected',
  [CandidateStatus.Purchased]: 'status.Purchased',
};
export const COST_CATEGORIES = [
  'Purchase',
  'Transport',
  'Repair',
  'Parts',
  'Labor',
  'Cleaning',
  'Detailing',
  'Documents',
  'Registration',
  'Auction fee',
  'Taxes',
  'Fuel',
  'Advertising',
  'Other',
].map((label, value) => ({ label: 'cost.' + value, value: value as CostCategory }));

export interface CreateCandidateRequest {
  acquisitionType?: CandidateAcquisitionType;
  auctionDetails?: CandidateAuctionDetails | null;
  vin?: string | null;
  make: string;
  model: string;
  year: number | null;
  mileage: number | null;
  askingPrice: number | null;
  notes: string | null;
}
export interface CandidateListItem {
  acquisitionType?: CandidateAcquisitionType;
  id: number;
  make: string;
  model: string;
  year: number | null;
  mileage: number | null;
  status: CandidateStatus;
  askingPrice: number | null;
  expectedSellingPrice: number | null;
  createdAt: string;
  estimatedTotalCost: number | null;
  expectedProfit: number | null;
  expectedRoi: number | null;
}
export interface CandidateListResult {
  items: CandidateListItem[];
  totalCount: number;
}
export interface CandidateDetails extends CandidateListItem {
  auctionDetails?: CandidateAuctionDetails | null;
  vehicleId: number | null;
  vin: string | null;
  source: string | null;
  location: string | null;
  notes: string | null;
  rejectedAt: string | null;
  purchasedAt: string | null;
  estimateHistory: CandidateEstimate[];
  latestEstimate: CandidateEstimate | null;
}
export interface CreateEstimateItemRequest {
  category: CostCategory;
  description: string;
  estimatedAmount: number;
}
export enum AuctionFeeType {
  Fixed = 0,
  Percentage = 1,
}
export interface AuctionEstimateTermsRequest {
  targetProfit: number;
  feeType: AuctionFeeType;
  feeValue: number;
  minimumFee: number;
  contingency: number;
}
export interface AuctionEstimateTerms extends AuctionEstimateTermsRequest {
  personalMaxBid: number | null;
}
export interface AuctionEstimateAnalysis {
  financialAnalysis: { estimatedTotalCost: number; expectedProfit: number; expectedRoi: number };
  calculatedFee: number;
  recommendedMaxBid: number | null;
  personalMaxBid: number | null;
  profitAtPersonalMaxBid: number | null;
  personalLimitExceedsRecommended: boolean;
  scenarioBelowTarget: boolean;
}
export interface CreateEstimateRequest {
  auctionTerms?: AuctionEstimateTermsRequest | null;
  candidateId: number;
  expectedSellingPrice: number;
  notes: string | null;
  items: CreateEstimateItemRequest[];
}
export interface CandidateEstimate {
  auctionTerms?: AuctionEstimateTerms | null;
  auctionAnalysis?: AuctionEstimateAnalysis | null;
  id: number;
  candidateId: number;
  version: number;
  expectedSellingPrice: number;
  notes: string | null;
  createdAt: string;
  isDecisionSnapshot: boolean;
  items: (CreateEstimateItemRequest & { id: number })[];
  financialAnalysis: { estimatedTotalCost: number; expectedProfit: number; expectedRoi: number };
}
