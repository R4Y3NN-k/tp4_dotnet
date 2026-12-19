using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers
{
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class CustomerController : Controller
    {
        private readonly ICustomerService _customers;

        public CustomerController(ICustomerService customers) => _customers = customers;

        public async Task<IActionResult> Index() => View(await _customers.GetCustomerListAsync());

        public async Task<IActionResult> Create()
        {
            ViewBag.Memberships = await _customers.GetMembershipChoicesAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
        {
            if (ModelState.GetFieldValidationState(nameof(Customer.MembershipTypeId)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
                && !await _customers.MembershipExistsAsync(c.MembershipTypeId))
            {
                ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Veuillez choisir un type d'abonnement valide.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                ViewBag.Memberships = await _customers.GetMembershipChoicesAsync();
                return View(c);
            }

            await _customers.CreateAsync(c);
            return RedirectToAction(nameof(Index));
        }
    }
}
