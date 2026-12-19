namespace AspCoreFirstApp.Models
{
    public class Rental
    {
        public int Id { get; set; }

        // Référence LOGIQUE vers Movie (autre base) : pas de navigation ni de clé étrangère.
        public int MovieId { get; set; }

        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public DateTime RentedAt { get; set; }

        // null = location en cours. On garde l'historique au lieu de supprimer la ligne.
        public DateTime? ReturnedAt { get; set; }
    }
}
