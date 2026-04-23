namespace ApiGateway.Models
{
    public class AggregatedOrderDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? Product { get; set; }
        public int Quantity { get; set; }
        public double Price { get; set; }
    }

    public class AggregatedProductDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public double Price { get; set; }
        public int Stock { get; set; }
    }
}