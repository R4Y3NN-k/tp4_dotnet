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

    public class CustomerIndexViewModel
    {
        public string Mode { get; set; } = "include";
        public List<CustomerListItem> Customers { get; set; } = new();
        public string IncludeSql { get; set; } = "";
        public string SelectSql { get; set; } = "";
        public int TrackedEntities { get; set; }
    }
}
