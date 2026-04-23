namespace PaymentService.DTOs
{
    public class PaymentResponseDto
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public double Amount { get; set; }
    }
}