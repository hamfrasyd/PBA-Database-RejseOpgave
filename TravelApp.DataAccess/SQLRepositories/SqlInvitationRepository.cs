using TravelApp.BusinessLogic.Models.Trips;
using Microsoft.EntityFrameworkCore;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Invitations;
using TravelApp.DataAccess.SQLRepositories.EntityFramework;

namespace TravelApp.DataAccess.SQLRepositories
{
    /// <summary>Implements the repository for managing invitations using SQL.</summary>
    public class SqlInvitationRepository : IInvitationRepository
    {
        private readonly TravelAppContext _context;

        /// <summary>Initializes a new SqlInvitationRepository instance.</summary>
        public SqlInvitationRepository(TravelAppContext context)
        {
            _context = context;
        }

        #region Create
        /// <summary>Adds a new invitation to the repository.</summary>
        public async Task SendInviteAsync(Invite invite, int tripId, int senderId, int receiverId)
        {
            DateTime now = DateTime.UtcNow;
            await _context.InviteEntities.Where(item => EF.Property<int>(item, "TripId") == tripId && EF.Property<int>(item, "ReceiverId") == receiverId && item.Status == InvitationStatus.Pending && (item.ExpiresAt <= now || item.Trip!.StartDate <= now || item.Trip.Status != TripStatus.Planned)).ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Status, InvitationStatus.Expired));
            await _context.InviteEntities.AddAsync(invite);

            _context.Entry(invite).Property("TripId").CurrentValue = tripId;
            _context.Entry(invite).Property("SenderId").CurrentValue = senderId;
            _context.Entry(invite).Property("ReceiverId").CurrentValue = receiverId;
        }
        #endregion

        #region Read by id
        /// <summary>Retrieves an invitation by its identifier.</summary>
        public async Task<Invite?> GetInviteByIdAsync(int invitationId)
        {
            Invite? invitation = await _context.InviteEntities.Include(invite => invite.Trip).Include(invite => invite.Sender).Include(invite => invite.Receiver).FirstOrDefaultAsync(invite => invite.Id == invitationId);

            return invitation;
        }
        #endregion

        #region Read by receiver
        /// <summary>Retrieves invitations for a receiver, excluding expired pending invitations.</summary>
        public async Task<List<Invite>> GetInvitesByReceiverAsync(int receiverId, DateTime todayUtc)
        {
            List<Invite> invitations = await _context.InviteEntities.AsNoTracking().Include(invite => invite.Trip).Include(invite => invite.Sender).Where(invite => EF.Property<int>(invite, "ReceiverId") == receiverId).OrderByDescending(invite => invite.SendDate).ToListAsync();

            return invitations;
        }
        #endregion

        #region Update
        /// <summary>Updates an existing invitation in the repository.</summary>
        public Task UpdateInviteAsync(Invite invite)
        {
            _context.InviteEntities.Update(invite);
            return Task.CompletedTask;
        }
        #endregion

        #region Delete
        /// <summary>Deletes an existing invitation from the repository.</summary>
        public Task DeleteInviteAsync(Invite invite)
        {
            _context.InviteEntities.Remove(invite);
            return Task.CompletedTask;
        }
        #endregion

        #region DeleteExpired
        /// <summary>Deletes expired pending invitations from the repository.</summary>
        //Denne går uden om unit of work, da den ikke skal bruge transaction. Den skal bare slette alle udløbne invitationer.
        public async Task<int> DeleteExpiredPendingInvitesAsync(DateTime todayUtc)
        {
            int expiredInvitationCount = await _context.InviteEntities.Where(invite => invite.Status == InvitationStatus.Pending && (invite.ExpiresAt <= todayUtc || (invite.Trip!.StartDate != null && invite.Trip.StartDate <= todayUtc))).ExecuteUpdateAsync(setters => setters.SetProperty(invite => invite.Status, InvitationStatus.Expired));

            return expiredInvitationCount;
        }
        #endregion

        #region Checks
        /// <summary>Checks if a user is a participant in a specific trip.</summary>
        public async Task<bool> IsParticipantAsync(int tripId, int userId)
        {
            bool userIsParticipant = await _context.TripParticipantEntities.AsNoTracking().AnyAsync(participant => participant.Trip!.Id == tripId && participant.User!.Id == userId);

            return userIsParticipant;
        }

        /// <summary>Checks if a pending invitation exists for a specific trip and receiver.</summary>
        public async Task<bool> PendingInviteExistsForTripAsync(int tripId, int receiverId)
        {
            bool pendingInvitationExists = await _context.InviteEntities.AsNoTracking().AnyAsync(invite => EF.Property<int>(invite, "TripId") == tripId && EF.Property<int>(invite, "ReceiverId") == receiverId && invite.Status == InvitationStatus.Pending && invite.ExpiresAt > DateTime.UtcNow && (invite.Trip!.StartDate == null || invite.Trip.StartDate > DateTime.UtcNow) && invite.Trip.Status == TripStatus.Planned);

            return pendingInvitationExists;
        }
        #endregion
    }
}
