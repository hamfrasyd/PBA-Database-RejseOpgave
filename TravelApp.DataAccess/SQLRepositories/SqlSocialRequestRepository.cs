using Microsoft.EntityFrameworkCore;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Invitations;
using TravelApp.DataAccess.SQLRepositories.EntityFramework;

namespace TravelApp.DataAccess.SQLRepositories
{
    public class SqlSocialRequestRepository(TravelAppContext context) : ISocialRequestRepository
    {
        public async Task AddAsync(SocialRequest request)
        {
            await context.Set<SocialRequest>().AddAsync(request);
        }

        public async Task<SocialRequest?> GetAsync(int id)
        {
            SocialRequest? socialRequest = await context.Set<SocialRequest>().FindAsync(id);

            return socialRequest;
        }

        public async Task<List<SocialRequest>> GetForUserAsync(int userId, int pageNumber, int pageSize)
        {
            List<SocialRequest> requests = await context.Set<SocialRequest>().AsNoTracking().Where(item => item.SenderId == userId || item.ReceiverId == userId).OrderByDescending(item => item.Id).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();

            return requests;
        }

        public async Task<bool> PendingExistsAsync(SocialRequest request)
        {
            bool pendingRequestExists = await context.Set<SocialRequest>().AnyAsync(item => item.Status == InvitationStatus.Pending && item.GroupId == request.GroupId && (request.GroupId != null ? item.ReceiverId == request.ReceiverId : (item.SenderId == request.SenderId && item.ReceiverId == request.ReceiverId) || (item.SenderId == request.ReceiverId && item.ReceiverId == request.SenderId)));

            return pendingRequestExists;
        }
        public Task UpdateAsync(SocialRequest request)
        {
            context.Set<SocialRequest>().Update(request);
            return Task.CompletedTask;
        }
    }
}
