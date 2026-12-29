using Basket.Core;

namespace Basket.Services;

public sealed record ListView(int? ListId, ListLayout Layout, string? LastClosedNote, IReadOnlyCollection<int> MyItemIds = null!)
{
    public IReadOnlyCollection<int> MyItemIds { get; init; } = MyItemIds ?? [];
}
