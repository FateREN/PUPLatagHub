using System.ComponentModel.DataAnnotations;

namespace PUPLatagHub.Models
{
    public class ProductImage
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        [Required]
        [StringLength(260)]
        public string ImageUrl { get; set; } = string.Empty;

        public int DisplayOrder { get; set; }

        public Product? Product { get; set; }
    }
}