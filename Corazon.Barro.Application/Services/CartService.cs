using Corazon.Barro.Application.DTOs;
using Corazon.Barro.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using System.Text.Json;

namespace Corazon.Barro.Application.Services
{
    public class CartService : ICartService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CartService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CartService(IHttpClientFactory httpClientFactory, ILogger<CartService> logger, IHttpContextAccessor httpContextAccessor)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor; 
        }

        public async Task<CartDto?> GetCartAsync(string userId)
        {
            var client = _httpClientFactory.CreateClient("CartApi_User");
            HttpResponseMessage response;
            try
            {
                response = await client.GetAsync($"/api/Cart/getcart");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error llamando a Cart API (GetCartAsync)");
                return null;
            }

            if (!response.IsSuccessStatusCode) return null;

            var apiContent = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(apiContent)) return null;

            try
            {
                var j = JObject.Parse(apiContent);
                var isSuccess = j.Value<bool?>("isSuccess") ?? false;
                if (!isSuccess) return null;

                var resultToken = j["result"];
                if (resultToken == null || resultToken.Type == JTokenType.Null) return null;

                return resultToken.ToObject<CartDto>();
            }
            catch (JsonException jex)
            {
                _logger.LogError(jex, "Error deserializando Cart API response (GetCartAsync)");
                return null;
            }
        }

        public async Task<bool> ClearCartAsync(string userId)
        {
            var isUserContext = _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

            var clientName = isUserContext ? "CartApi_User" : "CartApi_S2S";

            _logger.LogInformation("ClearCartAsync usando el cliente: {ClientName}", clientName);

            var client = _httpClientFactory.CreateClient(clientName);

            HttpResponseMessage response;
            try
            {
                var path = isUserContext
                    ? "/api/Cart/clear-cart" // El endpoint de usuario
                    : $"/api/Cart/clear-cart/{userId}";

                response = await client.DeleteAsync(path);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error llamando a Cart API (ClearCartAsync) con cliente {ClientName}", clientName);
                return false;
            }

            return response.IsSuccessStatusCode;
        }
    }
}
