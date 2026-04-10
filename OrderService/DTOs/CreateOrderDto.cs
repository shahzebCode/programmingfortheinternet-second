namespace OrderService.DTOs
{
    public class CreateOrderDto
    {
        public int ProductId { get; set; }
        public string? Product { get; set; }
        public int Quantity { get; set; }
        public double Price { get; set; }
    }
}