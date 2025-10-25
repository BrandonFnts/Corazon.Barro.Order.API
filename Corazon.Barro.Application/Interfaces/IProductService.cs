using Corazon.Barro.Application.DTOs;

namespace Corazon.Barro.Application.Interfaces
{
    public interface IProductService
    {
        Task<IEnumerable<ProductDto>> GetShoppingCartProductsAsync(IEnumerable<int> productIds);
        Task<bool> DecreaseStockAsync(List<StockUpdateDto> items);
    }
}
