using Corazon.Barro.Domain.Entities;

namespace Corazon.Barro.Domain.Interfaces
{
    public interface IOrderRepository
    {
        Task<OrderHeader> CreateOrderAsync(OrderHeader orderHeader);
        Task<OrderHeader?> GetOrderByIdAsync(int orderId);
        Task<IEnumerable<OrderHeader>> GetOrdersByUserIdAsync(string userId);
        Task UpdateOrderAsync(OrderHeader orderHeader);
        Task<OrderHeader?> GetOrderByIdForUpdateAsync(int orderId);
    }
}
