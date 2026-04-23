using Microsoft.AspNetCore.Mvc;
using OrderService.Data;
using OrderService.DTOs;
using OrderService.Models;
using OrderService.Services;
using System.Text.Json;
using OrderService.Events;

namespace OrderService.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrdersController : ControllerBase
    {
        private readonly RabbitMQPublisher _publisher;
        private readonly OrderDbContext _context;

        public OrdersController(OrderDbContext context)
        {
            _context = context;
            _publisher = new RabbitMQPublisher("rabbitmq", "orders-queue");
        }
        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
        {
            var order = new Order
            {
                ProductId = dto.ProductId,
                Product = dto.Product,
                Quantity = dto.Quantity,
                Price = dto.Price
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            var orderCreatedEvent = new OrderCreatedEvent
            {
                OrderId = order.Id,
                ProductId = order.ProductId,
                Product = order.Product,
                Quantity = order.Quantity,
                Price = order.Price
            };

            var message = JsonSerializer.Serialize(orderCreatedEvent);
            _publisher.Publish(message);

            var response = new OrderResponseDto
            {
                Id = order.Id,
                ProductId = order.ProductId,
                Product = order.Product,
                Quantity = order.Quantity,
                Price = order.Price
            };

            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return NotFound();

            var response = new OrderResponseDto
            {
                Id = order.Id,
                ProductId = order.ProductId,
                Product = order.Product,
                Quantity = order.Quantity,
                Price = order.Price
            };

            return Ok(response);
        }


        [HttpGet]
        public IActionResult Get()
        {
            return Ok("Order Service is Running");
        }
    }
}