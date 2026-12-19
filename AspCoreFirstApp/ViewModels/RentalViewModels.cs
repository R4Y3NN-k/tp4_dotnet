namespace AspCoreFirstApp.ViewModels
{
    // Ligne assemblée à partir de DEUX bases (client : RentalDb, titre du film : CatalogDb).
    public record RentalRow(int Id, int MovieId, string MovieName, string CustomerName, DateTime RentedAt, DateTime? ReturnedAt);

    // I.6 : historique d'un client (titre du film + date).
    public record RentalHistoryItemVm(int RentalId, int MovieId, string MovieTitle, DateTime RentedAt, DateTime? ReturnedAt);

    public record UserListItemVm(string Id, string Email, string? City, int? CustomerId, string Roles);
}
