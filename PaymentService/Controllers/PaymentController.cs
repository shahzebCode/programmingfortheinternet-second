using Microsoft.AspNetCore.Mvc;
using PaymentService.Data;
using PaymentService.DTOs;
using PaymentService.Events;
using PaymentService.Models;
using PaymentService.Services;
using System.Text.Json;

namespace PaymentService.Controllers
{
    [ApiController]
    [Route("api/payments")]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentDbContext _context;
        private readonly RabbitMQPublisher _publisher;

        public PaymentsController(PaymentDbContext context)
        {
            _context = context;
            _publisher = new RabbitMQPublisher("rabbitmq", "payments-queue");
        }

        [HttpPost]
        public async Task<IActionResult> CreatePayment([FromBody] CreatePaymentDto dto)
        {
            var payment = new Payment
            {
                OrderId = dto.OrderId,
                Amount = dto.Amount
            };

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            var paymentCompletedEvent = new PaymentCompletedEvent
            {
                PaymentId = payment.Id,
                OrderId = payment.OrderId,
                Amount = payment.Amount
            };

            var message = JsonSerializer.Serialize(paymentCompletedEvent);
            _publisher.Publish(message);

            var response = new PaymentResponseDto
            {
                Id = payment.Id,
                OrderId = payment.OrderId,
                Amount = payment.Amount
            };

            return Ok(response);
        }
    }
}