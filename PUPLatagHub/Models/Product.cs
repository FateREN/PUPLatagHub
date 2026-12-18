using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PUPLatagHub.Models
{
    // Stores items showcased by student sellers, including live stock & pre-sale status
    public class Product
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")] // Exact 2-decimal currency precision in SQL
        [Range(1, 100000)]
        public decimal Price { get; set; }

        [Required]
        [Range(0, 10000)]
        public int StockQuantity { get; set; } // Automatically decreases when pre-ordered

        // True = Available for Pre-Order/Pre-Sale; False = On-hand item
        public bool IsPreSale { get; set; }

        // Filter fields for hero tabs and dropdown search
        [Required, StringLength(30)]
        public string ListingType { get; set; } = "Marketplace"; // Marketplace, Dorm & Condo, Services

        [Required, StringLength(50)]
        public string Category { get; set; } = "Other"; // Books, Uniform, Gadgets, Food, Accessories, etc.

        [Required, StringLength(60)]
        public string Campus { get; set; } = "Sta. Mesa Campus";

        [Required, StringLength(30)]
        public string Condition { get; set; } = "Brand New"; // Brand New, Like New, Lightly Used, Well Used, N/A

        public string? ImageUrl { get; set; } // Cover photo path (synced to first uploaded image)

        // Foreign Key linking to the logged-in PUP student seller
        public string SellerId { get; set; } = string.Empty;
        public ApplicationUser? Seller { get; set; }

        // Optional Foreign Key linking this product to a specific CampusEvent
        public int? CampusEventId { get; set; }
        public CampusEvent? CampusEvent { get; set; }

        // Navigation properties for linked images, pre-orders, and student reviews
        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
        public ICollection<PreOrder> PreOrders { get; set; } = new List<PreOrder>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}