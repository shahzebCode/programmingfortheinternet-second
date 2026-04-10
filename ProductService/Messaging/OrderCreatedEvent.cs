namespace ProductService.Messaging
{
    public class OrderCreatedEvent
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? Product { get; set; }
        public int Quantity { get; set; }
        public double Price { get; set; }
    }
}