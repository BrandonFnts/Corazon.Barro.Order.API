using Corazon.Barro.Application.DTOs;
using Corazon.Barro.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Corazon.Barro.Order.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost("create")]
        public async Task<ActionResult<ResponseDto>> Create([FromBody] OrderCreateRequestDto request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new ResponseDto { IsSuccess = false, Message = "Usuario no autenticado." });

            var response = await _orderService.CreateOrderAsync(request, userId);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        [HttpGet("{orderId}")]
        public async Task<ActionResult<ResponseDto>> GetById(int orderId)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new ResponseDto { IsSuccess = false, Message = "Usuario no autenticado." });

            var response = await _orderService.GetOrderByIdAsync(orderId, userId);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        [HttpGet("my-orders")]
        public async Task<ActionResult<ResponseDto>> GetMyOrders()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new ResponseDto { IsSuccess = false, Message = "Usuario no autenticado." });

            var response = await _orderService.GetOrdersByUserIdAsync(userId);
            return response.IsSuccess ? Ok(response) : BadRequest(response);
        }

        private string? GetUserIdFromClaims()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        }
    }
}
