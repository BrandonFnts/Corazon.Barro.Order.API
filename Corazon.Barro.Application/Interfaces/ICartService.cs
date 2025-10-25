using Corazon.Barro.Application.DTOs;

namespace Corazon.Barro.Application.Interfaces
{
    public interface ICartService
    {
        Task<CartDto?> GetCartAsync(string userId);
        Task<bool> ClearCartAsync(string userId);
    }
}
