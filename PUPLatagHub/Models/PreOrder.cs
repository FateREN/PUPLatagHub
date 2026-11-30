using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace PUPLatagHub.Models
{
    // Records student pre-orders, total cost, campus pickup spot, and order status
public class PreOrder
    {
        public int Id { get; set; }
        [Required]
        public int ProductId { get; set; } // Links to the ordered Product
        public Product? Product { get; set; }
        [Required]
        public string BuyerId { get; set; } = string.Empty; // Links to the student Buyer
public ApplicationUser? Buyer { get; set; }
        [Required]
        [Range(1, 100)]
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; } // Calculated as Product.Price * Quantity
        [Required, StringLength(100)]
public string PickupLocation { get; set; } = string.Empty; // e.g., "PUP Main Gate"
public DateTime OrderDate { get; set; } = DateTime.Now;
        // Allowed values: "Pending", "Confirmed", "Completed", "Cancelled"
        [StringLength(30)]
        public string Status { get; set; } = "Pending";
    }
}