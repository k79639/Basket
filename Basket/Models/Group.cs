namespace Basket.Models;

public class Group
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public decimal HstPercent { get; set; } = 13m;
}
