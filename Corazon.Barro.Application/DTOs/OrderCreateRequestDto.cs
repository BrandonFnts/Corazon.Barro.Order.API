using System.ComponentModel.DataAnnotations;

namespace Corazon.Barro.Application.DTOs
{
    public class OrderCreateRequestDto
    {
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
    }
}
