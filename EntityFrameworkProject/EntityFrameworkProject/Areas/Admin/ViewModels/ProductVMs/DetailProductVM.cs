namespace EntityFrameworkProject.Areas.Admin.ViewModels.ProductVMs
{
    public class DetailProductVM
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int CategoryId { get; set; }
        public string Photo { get; set; }
        public string CategoryName { get; set; }    
        public IEnumerable<string> AdditionalPhotos { get; set; }

    }
}
