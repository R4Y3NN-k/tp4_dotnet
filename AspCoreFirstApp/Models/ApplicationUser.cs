using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        [Display(Name = "Ville")]
        public string? City { get; set; }

        // Customer est dans RentalDb, l'utilisateur dans IdentityDb : une clé étrangère
        // ne peut pas traverser deux bases. CustomerId est donc une référence logique.
        public int? CustomerId { get; set; }
    }
}
