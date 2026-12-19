using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers
{
    public class CustomerController : Controller
    {
        private readonly RentalDbContext _db;

        public CustomerController(RentalDbContext db) => _db = db;

        // GET /Customer?mode=include   ou   /Customer?mode=select
        public async Task<IActionResult> Index(string mode = "include")
        {
            // Méthode 1 : Include -> entités complètes Customer + MembershipType.
            var includeQuery = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            // Méthode 2 : Select vers un ViewModel -> seulement les colonnes utiles.
            var selectQuery = _db.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItem
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });

            var model = new CustomerIndexViewModel
            {
                Mode = mode == "select" ? "select" : "include",
                IncludeSql = includeQuery.ToQueryString(),
                SelectSql = selectQuery.ToQueryString()
            };

            if (model.Mode == "select")
            {
                model.Customers = await selectQuery.ToListAsync();
            }
            else
            {
                var customers = await includeQuery.ToListAsync();
                model.Customers = customers.Select(c => new CustomerListItem
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType?.Name ?? "",
                    DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
                }).ToList();
            }

            // Avec AsNoTracking, le change tracker reste vide (0 entité suivie).
            model.TrackedEntities = _db.ChangeTracker.Entries().Count();
            return View(model);
        }

        // GET /Customer/Create
        public IActionResult Create()
        {
            LoadMemberships();
            return View();
        }

        // POST /Customer/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("Name,Email,MembershipTypeId")] Customer c)
        {
            if (ModelState.GetFieldValidationState(nameof(Customer.MembershipTypeId)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
                && !_db.MembershipTypes.Any(m => m.Id == c.MembershipTypeId))
            {
                ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Veuillez choisir un type d'abonnement valide.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                LoadMemberships();
                return View(c);
            }

            _db.Customers.Add(c);
            _db.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        private void LoadMemberships()
        {
            ViewBag.Memberships = _db.MembershipTypes
                .AsNoTracking()
                .OrderBy(m => m.Id)
                .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
                .ToList();
        }
    }
}
