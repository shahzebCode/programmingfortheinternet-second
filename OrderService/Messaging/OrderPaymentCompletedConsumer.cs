using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderService.Messaging
{
    public class OrderPaymentCompletedConsumer : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private IConnection? _connection;
        private IModel? _channel;

        public OrderPaymentCompletedConsumer(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
            InitializeRabbitMq();
        }

        private void InitializeRabbitMq()
        {
            var factory = new ConnectionFactory()
            {
                HostName = "rabbitmq"
            };

            while (_connection == null || _channel == null)
            {
                try
                {
                    _connection = factory.CreateConnection();
                    _channel = _connection.CreateModel();

                    _channel.QueueDeclare(
                        queue: "payments-queue",
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        arguments: null
                    );

                    Console.WriteLine("Connected to RabbitMQ from OrderService.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"RabbitMQ not ready yet in OrderService: {ex.Message}");
                    Thread.Sleep(5000);
                }
            }
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_channel == null)
            {
                Console.WriteLine("RabbitMQ channel is not initialized in OrderService.");
                return Task.CompletedTask;
            }

            var consumer = new EventingBasicConsumer(_channel);

            consumer.Received += async (sender, eventArgs) =>
            {
                try
                {
                    var body = eventArgs.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);

                    var paymentEvent = JsonSerializer.Deserialize<PaymentCompletedEvent>(json);

                    if (paymentEvent == null)
                        return;

                    using var scope = _scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

                    var order = await dbContext.Orders
                        .FirstOrDefaultAsync(o => o.Id == paymentEvent.OrderId, stoppingToken);

                    if (order != null)
                    {
                        Console.WriteLine($"Payment received for OrderId {paymentEvent.OrderId}, Amount: {paymentEvent.Amount}");
                    }
                    else
                    {
                        Console.WriteLine($"Order with Id {paymentEvent.OrderId} not found.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in OrderService payment consumer: {ex.Message}");
                }
            };

            _channel.BasicConsume(
                queue: "payments-queue",
                autoAck: true,
                consumer: consumer
            );

            return Task.CompletedTask;
        }
        public override void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
            base.Dispose();
        }
    }
}