using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Data
{
    // II.3 : rôles Admin / Customer et compte administrateur créés au démarrage s'ils sont absents.
    public static class IdentitySeeder
    {
        public const string AdminRole = "Admin";
        public const string CustomerRole = "Customer";

        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            var config = sp.GetRequiredService<IConfiguration>();
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

            foreach (var role in new[] { AdminRole, CustomerRole })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            var email = config["Admin:Email"] ?? "admin@movierental.local";
            if (await userManager.FindByEmailAsync(email) is not null)
                return;

            // Jamais dans le code ni dans appsettings.json : User Secrets en développement
            // (dotnet user-secrets set "Admin:Password" "...") ou variable d'environnement Admin__Password.
            var password = config["Admin:Password"];
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Admin:Password absent (User Secrets ou variable Admin__Password) : compte admin non créé.");
                return;
            }

            var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, City = "Tunis" };
            var result = await userManager.CreateAsync(admin, password);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, AdminRole);
            else
                logger.LogError("Création du compte admin impossible : {Errors}",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
