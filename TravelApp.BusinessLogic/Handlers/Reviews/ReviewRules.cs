using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;

namespace TravelApp.BusinessLogic.Handlers.Reviews
{
    public static class ReviewRules
    {
        public static void Validate(byte? stars, string? content)
        {
            bool starsAreOutsideAllowedRange = stars.HasValue && stars.Value is < 1 or > 6;
            if (starsAreOutsideAllowedRange)
            {
                throw new TravelAppValidationException("Stars must be between 1 and 6.");
            }

            bool contentIsPresentButInvalid = content is not null && (string.IsNullOrWhiteSpace(content) || content.Length > 1024);
            if (contentIsPresentButInvalid)
            {
                throw new TravelAppValidationException("Review content must contain 1–1024 characters.");
            }
        }
    }
}
