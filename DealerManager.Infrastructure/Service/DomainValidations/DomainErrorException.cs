using DealerManager.Application.Dtos.DomainValidations;

namespace DealerManager.Infrastructure.Service.DomainValidations
{
    public class DomainErrorException : Exception
    {
        public DomainErrorMessage ErrorMessage { get; set; }

        public DomainErrorException(DomainErrorMessage errorMessage)
        {
            ErrorMessage = errorMessage;
        }
    }
}
