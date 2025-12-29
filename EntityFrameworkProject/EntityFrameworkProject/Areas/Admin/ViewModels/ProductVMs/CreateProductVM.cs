using Microsoft.Build.Framework;

namespace EntityFrameworkProject.Areas.Admin.ViewModels.ProductVMs
{
    public class CreateProductVM
    {
        [Required]
        public string Name { get; set; }
        [Required]
        public decimal Price { get; set; }
        [Required]
        public int CategoryId { get; set; }


        public IFormFile MainImage { get; set; }
        public IEnumerable<IFormFile> AdditionalImages { get; set; }
    }
}
