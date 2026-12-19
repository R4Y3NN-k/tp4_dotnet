using System.ComponentModel.DataAnnotations;
using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.ViewModels
{
    // Page Détails d'un film : le film vient de SQL Server, les avis et la moyenne de MongoDB.
    public class MovieDetailsViewModel
    {
        public Movie Movie { get; set; } = new();
        public List<MovieReview> Reviews { get; set; } = new();
        public double? AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public ReviewInput NewReview { get; set; } = new();

        // Clients proposés dans le formulaire « Louer ».
        public List<SelectListItem> Customers { get; set; } = new();

        // Renseigné si MongoDB est injoignable (serveur non démarré...).
        public string? MongoError { get; set; }
    }

    // Formulaire d'ajout d'un avis (on ne lie jamais directement le document MongoDB).
    public class ReviewInput
    {
        public int MovieId { get; set; }

        [Required(ErrorMessage = "Votre nom est obligatoire.")]
        [StringLength(50)]
        [Display(Name = "Auteur")]
        public string Author { get; set; } = string.Empty;

        [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
        [Display(Name = "Note (1 à 5)")]
        public int Rating { get; set; } = 5;

        [StringLength(1000)]
        [Display(Name = "Commentaire")]
        public string? Comment { get; set; }

        [StringLength(200)]
        [Display(Name = "Étiquettes (séparées par des virgules)")]
        public string? Tags { get; set; }
    }
}
