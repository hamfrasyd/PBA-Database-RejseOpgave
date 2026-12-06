using TravelApp.BusinessLogic.Models.Invitations;
using TravelApp.BusinessLogic.Models.Trips;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;

namespace TravelApp.BusinessLogic.Handlers.Invitations
{
    public static class InvitationRules
    {
        public static DateTime GetExpiry(DateTime sent, DateTime? startDate)
        {
            DateTime deadline = sent.AddDays(14);
            DateTime expiry = startDate.HasValue && startDate.Value.Date < deadline ? startDate.Value.Date : deadline;

            return expiry;
        }

        public static InvitationStatus GetStatus(Invite invitation, DateTime now)
        {
            if (invitation.Status != InvitationStatus.Pending)
            {
                return invitation.Status;
            }

            bool invitationHasExpired = invitation.ExpiresAt <= now || invitation.Trip?.StartDate?.Date <= now || invitation.Trip?.Status is TripStatus.Started or TripStatus.Completed or TripStatus.Cancelled;
            InvitationStatus status = invitationHasExpired ? InvitationStatus.Expired : InvitationStatus.Pending;

            return status;
        }

        public static void RequirePending(Invite invitation)
        {
            if (GetStatus(invitation, DateTime.UtcNow) != InvitationStatus.Pending)
            {
                throw new TravelAppConflictException("The invitation is no longer pending.");
            }
        }
    }
}
