using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services
{
    public class CustomerService : ICustomerService
    {
        private const int DefaultMembershipTypeId = 1;   // Standard (seed TP3)

        private readonly UserManager<ApplicationUser> _users;
        private readonly IGenericRepository<Customer> _customers;
        private readonly IGenericRepository<MembershipType> _memberships;

        public CustomerService(UserManager<ApplicationUser> users,
                               IGenericRepository<Customer> customers,
                               IGenericRepository<MembershipType> memberships)
        {
            _users = users;
            _customers = customers;
            _memberships = memberships;
        }

        public async Task<int?> EnsureCustomerForUserAsync(string userId, string? displayName = null)
        {
            var user = await _users.FindByIdAsync(userId);
            if (user is null)
                return null;

            if (user.CustomerId is int existing && await _customers.Query().AnyAsync(c => c.Id == existing))
                return existing;

            var name = string.IsNullOrWhiteSpace(displayName) ? (user.Email ?? user.UserName ?? "Client") : displayName.Trim();
            var customer = new Customer
            {
                Name = name.Length > 100 ? name[..100] : name,
                Email = user.Email,
                MembershipTypeId = DefaultMembershipTypeId
            };

            await _customers.AddAsync(customer);
            await _customers.SaveChangesAsync();               // écriture n°1 : RentalDb

            user.CustomerId = customer.Id;
            var result = await _users.UpdateAsync(user);       // écriture n°2 : IdentityDb
            if (!result.Succeeded)
            {
                // Compensation : on ne laisse pas un client orphelin dans RentalDb.
                _customers.Remove(customer);
                await _customers.SaveChangesAsync();
                throw new InvalidOperationException("Liaison utilisateur / client impossible : "
                    + string.Join(" ", result.Errors.Select(e => e.Description)));
            }

            return customer.Id;
        }

        public async Task<int?> GetCustomerIdAsync(string userId) =>
            (await _users.FindByIdAsync(userId))?.CustomerId;

        public Task<List<CustomerListItem>> GetCustomerListAsync() =>
            _customers.Query().AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItem
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                })
                .ToListAsync();

        public Task<List<SelectListItem>> GetMembershipChoicesAsync() =>
            _memberships.Query().AsNoTracking()
                .OrderBy(m => m.Id)
                .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
                .ToListAsync();

        public Task<bool> MembershipExistsAsync(int membershipTypeId) =>
            _memberships.Query().AnyAsync(m => m.Id == membershipTypeId);

        public async Task CreateAsync(Customer customer)
        {
            await _customers.AddAsync(customer);
            await _customers.SaveChangesAsync();
        }
    }
}
