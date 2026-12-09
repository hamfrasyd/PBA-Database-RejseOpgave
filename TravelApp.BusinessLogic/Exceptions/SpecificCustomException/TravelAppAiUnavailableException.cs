using TravelApp.BusinessLogic.Exceptions.BaseCustomException;

namespace TravelApp.BusinessLogic.Exceptions.SpecificCustomException
{
    /// <summary>Indicates that the AI service could not complete the request.</summary>
    public class TravelAppAiUnavailableException : TravelAppException
    {
        /// <summary>Initializes a new instance with the original exception.</summary>
        /// <param name="message">The error message.</param>
        /// <param name="innerException">The original exception.</param>
        public TravelAppAiUnavailableException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}