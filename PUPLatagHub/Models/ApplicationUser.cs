using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace PUPLatagHub.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty; // Student's Full Name

        [Required, StringLength(30)]
        public string CourseYearBlock { get; set; } = string.Empty; // e.g., "BSCS 2-5"

        [Required, StringLength(25)]
        public string StudentNumber { get; set; } = string.Empty; // e.g., "2025-00123-MN-0"

        // Stores the temporary 6-digit OTP sent to the student's PUP Webmail
        [StringLength(6)]
        public string? VerificationCode { get; set; }  // Tracks when the 6-digit code expires (1 minute before expiring)
        public DateTime? CodeExpiry { get; set; }
        public bool IsTrustedSeller { get; set; } = false; // To track the seller eligibility for trusted badge

        public ICollection<Product> Products { get; set; } = new List<Product>();
        public ICollection<PreOrder> PreOrders { get; set; } = new List<PreOrder>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}