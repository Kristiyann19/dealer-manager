using System.Diagnostics.CodeAnalysis;
using DealerManager.Domain.Enums.DomainValidations;

namespace DealerManager.Application.IService.DomainValidations
{
    public interface IDomainValidatorService
    {
        [DoesNotReturn]
        void ThrowErrorMessage(Enum errorCode, DomainErrorAction? errorAction = null, string errorText = null, int? errorCount = null);
    }
}
