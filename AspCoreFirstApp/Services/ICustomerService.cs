using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Services
{
    public interface ICustomerService
    {
        // Q8 : crée le Customer lié à l'utilisateur s'il n'existe pas encore (inscription ou 1re location).
        Task<int?> EnsureCustomerForUserAsync(string userId, string? displayName = null);
        Task<int?> GetCustomerIdAsync(string userId);

        Task<List<CustomerListItem>> GetCustomerListAsync();
        Task<List<SelectListItem>> GetMembershipChoicesAsync();
        Task<bool> MembershipExistsAsync(int membershipTypeId);
        Task CreateAsync(Customer customer);
    }
}
