namespace TravelApp.BusinessLogic.Exceptions.BaseCustomException
{
    /// <summary>Base type for application-specific exceptions.</summary>
    public abstract class TravelAppException : Exception
    {
        /// <summary>Initializes a new instance with the specified message.</summary>
        /// <param name="message">The error message.</param>
        protected TravelAppException(string message) : base(message)
        {
        }

        /// <summary>Initializes a new instance and preserves the original exception.</summary>
        /// <param name="message">The error message.</param>
        /// <param name="innerException">The original exception.</param>
        protected TravelAppException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}