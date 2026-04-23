namespace PaymentService.DTOs
{
    public class CreatePaymentDto
    {
        public int OrderId { get; set; }
        public double Amount { get; set; }
    }
}