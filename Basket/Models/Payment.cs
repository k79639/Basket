using System.ComponentModel.DataAnnotations;

namespace Basket.Models;

public class Payment
{
    public int Id { get; set; }

    public int GroupId { get; set; }

    public Group Group { get; set; } = null!;

    public required string FromUserId { get; set; }

    public ApplicationUser FromUser { get; set; } = null!;

    public required string ToUserId { get; set; }

    public ApplicationUser ToUser { get; set; } = null!;

    public int Cents { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UndoneAt { get; set; }

    [MaxLength(64)]
    public required string IdempotencyKey { get; set; }
}
