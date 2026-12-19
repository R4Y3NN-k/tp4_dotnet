using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services
{
    public class UserManagementService : IUserManagementService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserManagementService(UserManager<ApplicationUser> userManager) => _userManager = userManager;

        public async Task<List<UserListItemVm>> GetUsersAsync()
        {
            var users = await _userManager.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();

            var result = new List<UserListItemVm>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                result.Add(new UserListItemVm(user.Id, user.Email ?? user.UserName ?? "", user.City, user.CustomerId, string.Join(", ", roles)));
            }
            return result;
        }
    }
}
