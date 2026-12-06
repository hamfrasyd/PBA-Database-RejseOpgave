using TravelApp.BusinessLogic.Models.Invitations;

namespace TravelApp.BusinessLogic.Interfaces
{
    public interface ISocialRequestRepository
    {
        Task AddAsync(SocialRequest request);
        Task<SocialRequest?> GetAsync(int id);
        Task<List<SocialRequest>> GetForUserAsync(int userId, int pageNumber, int pageSize);
        Task<bool> PendingExistsAsync(SocialRequest request);
        Task UpdateAsync(SocialRequest request);
    }
}
