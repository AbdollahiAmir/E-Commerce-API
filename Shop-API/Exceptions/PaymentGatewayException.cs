namespace Shop_API.Exceptions
{
    public class PaymentGatewayException : Exception
    {
        public PaymentGatewayException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}
