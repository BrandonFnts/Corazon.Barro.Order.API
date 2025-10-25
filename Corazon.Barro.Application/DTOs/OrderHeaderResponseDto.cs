
namespace Corazon.Barro.Application.DTOs
{
    public class OrderHeaderResponseDto
    {
        public int OrderHeaderId { get; set; }
        public string UserId { get; set; }
        public decimal OrderTotal { get; set; }
        public string OrderStatus { get; set; }
        public DateTime OrderDate { get; set; }
        public string ShippingName { get; set; }
        public string ShippingPhone { get; set; }
        public string ShippingEmail { get; set; }
        public string? PaymentIntentId { get; set; }
        public IEnumerable<OrderDetailResponseDto> OrderDetails { get; set; }
    }
}
