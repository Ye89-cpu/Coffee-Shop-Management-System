namespace Coffee_Shop_Management_System.Models.Purchasing
{
    public class RawItemType
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty; // Dairy, Coffee Beans, Syrup

        public string? Description { get; set; }

        public ICollection<RawItem> RawItems { get; set; } = new List<RawItem>();
    }
}