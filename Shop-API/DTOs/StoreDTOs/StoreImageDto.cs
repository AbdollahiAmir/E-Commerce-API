namespace Shop_API.DTOs.StoreDTOs
{
    public class StoreImageDto
    {
        public Guid MediaId { get; set; }

        public string? Alt { get; set; }

        public bool IsMain { get; set; }
    }
}
