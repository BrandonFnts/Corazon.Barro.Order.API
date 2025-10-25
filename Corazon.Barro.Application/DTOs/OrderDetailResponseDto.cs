
namespace Corazon.Barro.Application.DTOs
{
    public class OrderDetailResponseDto
    {
        public int OrderDetailId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public int Count { get; set; }
        public string? ProductImageUrl { get; set; }
    }
}
