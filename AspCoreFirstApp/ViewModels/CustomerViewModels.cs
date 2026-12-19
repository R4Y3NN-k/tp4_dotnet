namespace AspCoreFirstApp.ViewModels
{
    // Projection (Select) : uniquement les colonnes affichées.
    public class CustomerListItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Email { get; set; }
        public string MembershipName { get; set; } = "";
        public int DiscountPercent { get; set; }
    }
}
