using System.ComponentModel.DataAnnotations;

namespace PUPLatagHub.Models
{
    public class OrderMessage
    {
        public int Id { get; set; }

        public int PreOrderId { get; set; }
        public PreOrder? PreOrder { get; set; }

        public string SenderId { get; set; } = string.Empty;
        public ApplicationUser? Sender { get; set; }

        [Required, StringLength(500)]
        public string Content { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }
}