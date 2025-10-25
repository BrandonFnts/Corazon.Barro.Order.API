using Corazon.Barro.Application.DTOs;
using Corazon.Barro.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;

namespace Corazon.Barro.Application.Services
{
    public class ProductService : IProductService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ProductService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ProductService(IHttpClientFactory httpClientFactory, ILogger<ProductService> logger, IHttpContextAccessor httpContextAccessor)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<IEnumerable<ProductDto>> GetShoppingCartProductsAsync(IEnumerable<int> productIds)
        {
            var client = _httpClientFactory.CreateClient("ProductApi_User");

            var content = new StringContent(JsonConvert.SerializeObject(productIds), Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsync("/api/Product/shopping-cart", content);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error llamando a Product API (GetShoppingCartProductsAsync)");
                return Enumerable.Empty<ProductDto>();
            }

            if (!response.IsSuccessStatusCode) return Enumerable.Empty<ProductDto>();

            var apiContent = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(apiContent)) return Enumerable.Empty<ProductDto>();

            try
            {
                var j = JObject.Parse(apiContent);
                var isSuccess = j.Value<bool?>("isSuccess") ?? false;
                if (!isSuccess) return Enumerable.Empty<ProductDto>();

                var resultToken = j["result"];
                if (resultToken == null || resultToken.Type == JTokenType.Null) return Enumerable.Empty<ProductDto>();

                return resultToken.ToObject<List<ProductDto>>() ?? Enumerable.Empty<ProductDto>();
            }
            catch (JsonException jex)
            {
                _logger.LogError(jex, "Error deserializando Product API response (GetShoppingCartProductsAsync)");
                return Enumerable.Empty<ProductDto>();
            }
        }

        public async Task<bool> DecreaseStockAsync(List<StockUpdateDto> items)
        {
            var isUserContext = _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

            var clientName = isUserContext ? "ProductApi_User" : "ProductApi_S2S";

            _logger.LogInformation("DecreaseStockAsync usando el cliente: {ClientName}", clientName);

            var client = _httpClientFactory.CreateClient(clientName);

            var content = new StringContent(JsonConvert.SerializeObject(items), Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsync("/api/Product/decrease-stock", content);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error llamando a Product API (DecreaseStockAsync) con cliente {ClientName}", clientName);
                return false;
            }

            return response.IsSuccessStatusCode;
        }
    }
}
