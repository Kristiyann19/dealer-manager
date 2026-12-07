using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.DomainValidations;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Domain.Enums.DomainValidations;

namespace DealerManager.Infrastructure.Service.DomainValidations
{
    public class DomainValidatorService : IDomainValidatorService
    {
        [DoesNotReturn]
        public void ThrowErrorMessage(Enum errorCode, DomainErrorAction? errorAction = null, string errorText = null, int? errorCount = null)
        {
            throw new DomainErrorException(new DomainErrorMessage(errorCode, errorAction, errorText, errorCount));
        }
    }
}
