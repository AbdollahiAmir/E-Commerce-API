namespace Shop_API.DTOs.DiscountDTOs
{
    public class CustomerLookupDto
    {
        public int Id { get; set; }

        public string FullName { get; set; } = null!;

        public string? PhoneNumber { get; set; }
    }
}
