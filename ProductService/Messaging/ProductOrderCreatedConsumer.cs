using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ProductService.Data;

namespace ProductService.Messaging
{
    public class ProductOrderCreatedConsumer : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private IConnection? _connection;
        private IModel? _channel;

        public ProductOrderCreatedConsumer(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
            InitializeRabbitMq();
        }

        private void InitializeRabbitMq()
        {
            var factory = new ConnectionFactory()
            {
                HostName = "localhost"
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            _channel.QueueDeclare(
                queue: "orders-queue",
                durable: false,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new EventingBasicConsumer(_channel);

            consumer.Received += async (sender, eventArgs) =>
            {
                try
                {
                    var body = eventArgs.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);

                    var orderEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(json);

                    if (orderEvent == null)
                        return;

                    using var scope = _scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<ProductDbContext>();

                    var product = await dbContext.Products
                        .FirstOrDefaultAsync(p => p.Id == orderEvent.ProductId, stoppingToken);

                    if (product != null)
                    {
                        product.Stock -= orderEvent.Quantity;

                        if (product.Stock < 0)
                            product.Stock = 0;

                        await dbContext.SaveChangesAsync(stoppingToken);

                        Console.WriteLine($"Stock updated for ProductId {orderEvent.ProductId}. New stock: {product.Stock}");
                    }
                    else
                    {
                        Console.WriteLine($"Product with Id {orderEvent.ProductId} not found.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in ProductService consumer: {ex.Message}");
                }
            };

            _channel!.BasicConsume(
                queue: "orders-queue",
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