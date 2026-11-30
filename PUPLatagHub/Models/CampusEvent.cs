using System.ComponentModel.DataAnnotations;
namespace PUPLatagHub.Models
{
// Represents scheduled campus bazaars or pop-up events (e.g., PUP Lagoon, Dome)
public class CampusEvent
    {
        public int Id { get; set; } // Primary Key in SQL Server
        [Required, StringLength(100)]
        public string Title { get; set; } = string.Empty;
        [Required, StringLength(150)]
        public string Venue { get; set; } = string.Empty;
        [Required]
        public DateTime EventDate { get; set; }
        [StringLength(500)]
        public string? Description { get; set; }
        // Navigation property: One campus event can feature multiple products
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}