using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Models.Trips;

namespace TravelApp.BusinessLogic.Handlers.Trips
{
    public static class TripRules
    {
        public static void Validate(string title, DateTime? startDate, DateTime? endDate, TripStatus status)
        {
            bool titleIsMissingOrTooLong = string.IsNullOrWhiteSpace(title) || title.Length > 128;
            if (titleIsMissingOrTooLong)
            {
                throw new TravelAppValidationException("A trip title must contain 1–128 characters.");
            }

            bool statusOrDateRangeIsInvalid = Enum.IsDefined(status) is false || startDate > endDate;
            if (statusOrDateRangeIsInvalid)
            {
                throw new TravelAppValidationException("Invalid trip status or date range.");
            }

            bool startedOrCompletedTripIsMissingDates = status is TripStatus.Started or TripStatus.Completed && (startDate is null || endDate is null);
            if (startedOrCompletedTripIsMissingDates)
            {
                throw new TravelAppValidationException("Started and completed trips require both dates.");
            }

            bool startedTripBeginsInTheFuture = status == TripStatus.Started && startDate?.Date > DateTime.UtcNow.Date;
            if (startedTripBeginsInTheFuture)
            {
                throw new TravelAppValidationException("A started trip cannot start in the future.");
            }

            bool completedTripEndsInTheFuture = status == TripStatus.Completed && endDate?.Date > DateTime.UtcNow.Date;
            if (completedTripEndsInTheFuture)
            {
                throw new TravelAppValidationException("A completed trip cannot end in the future.");
            }
        }

        public static void ValidateTransition(TripStatus previous, TripStatus next)
        {
            if (previous == next)
            {
                return;
            }

            bool plannedTripMovesToAnAllowedStatus = previous == TripStatus.Planned && next is TripStatus.Started or TripStatus.Completed or TripStatus.Cancelled;
            if (plannedTripMovesToAnAllowedStatus)
            {
                return;
            }

            bool startedTripMovesToAnAllowedStatus = previous == TripStatus.Started && next is TripStatus.Completed or TripStatus.Cancelled;
            if (startedTripMovesToAnAllowedStatus)
            {
                return;
            }

            throw new TravelAppConflictException("Invalid trip status transition.");
        }
    }
}
