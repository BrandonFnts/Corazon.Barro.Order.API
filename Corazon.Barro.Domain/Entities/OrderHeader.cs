using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Corazon.Barro.Domain.Entities
{
    public class OrderHeader
    {
        [Key]
        public int OrderHeaderId { get; set; }
        [Required]
        public string UserId { get; set; }
        [Required]
        public decimal OrderTotal { get; set; }
        [Required]
        public string OrderStatus { get; set; }
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        [Required]
        public string ShippingName { get; set; }
        [Required]
        public string ShippingPhone { get; set; }
        [Required]
        public string ShippingEmail { get; set; }
        [Required]
        public string ShippingAddress { get; set; }
        [Required]
        public string ShippingCity { get; set; }
        [Required]
        public string ShippingPostalCode { get; set; }
        public string? PaymentIntentId { get; set; }
        public string? PaymentStatusMessage { get; set; }
        public ICollection<OrderDetail> OrderDetails { get; set; }
    }
}
