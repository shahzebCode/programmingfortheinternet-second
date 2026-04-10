using Microsoft.AspNetCore.Mvc;
using OrderService.Models;
using OrderService.Services;
using System.Text.Json;

namespace OrderService.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class OrdersController : ControllerBase
    {
        private readonly RabbitMQPublisher _publisher;

        public OrdersController()
        {
            // Use hostname and queue name
            _publisher = new RabbitMQPublisher("localhost", "orders-queue");
        }

        [HttpPost]
        public IActionResult CreateOrder([FromBody] Order order)
        {
            // Serialize the order object to JSON
            var message = JsonSerializer.Serialize(order);

            // Use the class-level publisher and the correct method
            _publisher.Publish(message);

            return Ok("Order created and event published.");
        }

        [HttpGet]
        public IActionResult Get()
        {
            return Ok("Order Service is Running");
        }
    }
}