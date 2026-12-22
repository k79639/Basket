namespace Basket.Models;

public class BillMember
{
    public int BillId { get; set; }

    public Bill Bill { get; set; } = null!;

    public required string UserId { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
