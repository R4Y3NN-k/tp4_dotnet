using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.ViewModels
{
    // Une ligne de la liste des locations : données venant de DEUX bases différentes,
    // assemblées en mémoire (le client vient de RentalDb, le titre du film de CinemaDb).
    public record RentalRow(int Id, int MovieId, string MovieName, string CustomerName, DateTime RentedAt);

    public class RentalCreateViewModel
    {
        [Display(Name = "Film")]
        [Range(1, int.MaxValue, ErrorMessage = "Veuillez choisir un film.")]
        public int MovieId { get; set; }

        [Display(Name = "Client")]
        [Range(1, int.MaxValue, ErrorMessage = "Veuillez choisir un client.")]
        public int CustomerId { get; set; }
    }
}
