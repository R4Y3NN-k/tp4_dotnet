using AspCoreFirstApp.Data;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers
{
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class UserManagementController : Controller
    {
        private readonly IUserManagementService _users;

        public UserManagementController(IUserManagementService users) => _users = users;

        public async Task<IActionResult> Index() => View(await _users.GetUsersAsync());
    }
}
