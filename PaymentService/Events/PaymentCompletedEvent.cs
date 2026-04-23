namespace PaymentService.Events
{
    public class PaymentCompletedEvent
    {
        public int PaymentId { get; set; }
        public int OrderId { get; set; }
        public double Amount { get; set; }
    }
}