using Corazon.Barro.Domain.Entities;
using Corazon.Barro.Domain.Interfaces;
using Corazon.Barro.Infraestructure.DataContext;
using Microsoft.EntityFrameworkCore;

namespace Corazon.Barro.Infraestructure.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly AppDbContext _db;

        public OrderRepository(AppDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<OrderHeader> CreateOrderAsync(OrderHeader orderHeader)
        {
            await _db.OrderHeaders.AddAsync(orderHeader);
            await _db.SaveChangesAsync();
            return orderHeader;
        }

        public async Task<OrderHeader?> GetOrderByIdAsync(int orderId)
        {
            return await _db.OrderHeaders
                .Include(h => h.OrderDetails)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.OrderHeaderId == orderId);
        }

        public async Task<IEnumerable<OrderHeader>> GetOrdersByUserIdAsync(string userId)
        {
            return await _db.OrderHeaders
                .Include(h => h.OrderDetails)
                .AsNoTracking()
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.OrderDate)
                .ToListAsync();
        }

        public async Task<OrderHeader?> GetOrderByIdForUpdateAsync(int orderId)
        {
            return await _db.OrderHeaders
                .Include(h => h.OrderDetails)
                .AsTracking()
                .FirstOrDefaultAsync(h => h.OrderHeaderId == orderId);
        }

        public async Task UpdateOrderAsync(OrderHeader orderHeader)
        {
            await _db.SaveChangesAsync();
        }
    }
}
