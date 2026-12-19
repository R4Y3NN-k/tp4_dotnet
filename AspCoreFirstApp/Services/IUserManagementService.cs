using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services
{
    public interface IUserManagementService
    {
        Task<List<UserListItemVm>> GetUsersAsync();
    }
}
