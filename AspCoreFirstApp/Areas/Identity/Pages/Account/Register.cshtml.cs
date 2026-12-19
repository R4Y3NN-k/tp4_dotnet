using System.ComponentModel.DataAnnotations;
using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AspCoreFirstApp.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ICustomerService _customers;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(UserManager<ApplicationUser> userManager,
                             SignInManager<ApplicationUser> signInManager,
                             ICustomerService customers,
                             ILogger<RegisterModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _customers = customers;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "L'e-mail est obligatoire.")]
            [EmailAddress(ErrorMessage = "E-mail invalide.")]
            [Display(Name = "E-mail")]
            public string Email { get; set; } = "";

            [StringLength(100)]
            [Display(Name = "Nom (facultatif)")]
            public string? Name { get; set; }

            [Required(ErrorMessage = "La ville est obligatoire.")]
            [StringLength(100)]
            [Display(Name = "Ville")]
            public string City { get; set; } = "";

            [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
            [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins {2} caractères.")]
            [DataType(DataType.Password)]
            [Display(Name = "Mot de passe")]
            public string Password { get; set; } = "";

            [DataType(DataType.Password)]
            [Display(Name = "Confirmer le mot de passe")]
            [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
            public string ConfirmPassword { get; set; } = "";
        }

        public void OnGet(string? returnUrl = null) => ReturnUrl = returnUrl;

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ReturnUrl = returnUrl;
            if (!ModelState.IsValid)
                return Page();

            var user = new ApplicationUser { UserName = Input.Email, Email = Input.Email, City = Input.City.Trim() };
            var result = await _userManager.CreateAsync(user, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            await _userManager.AddToRoleAsync(user, IdentitySeeder.CustomerRole);

            try
            {
                // II.2 : création du Customer dans RentalDb + CustomerId dans IdentityDb.
                await _customers.EnsureCustomerForUserAsync(user.Id, Input.Name);
            }
            catch (Exception ex)
            {
                // Q8 : on n'annule pas l'inscription ; le client sera créé à la première location.
                _logger.LogWarning(ex, "Customer non créé à l'inscription de {Email} : création différée", user.Email);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return LocalRedirect(returnUrl);
        }
    }
}
