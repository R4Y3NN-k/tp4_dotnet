using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels
{
    // Regroupe plusieurs modèles pour une seule vue :
    // un film + la liste des clients qui l'ont réservé.
    public class MovieCustomerViewModel
    {
        public Movie Movie { get; set; } = new();
        public List<Customer> Customers { get; set; } = new();
    }
}
