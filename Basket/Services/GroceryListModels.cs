using Basket.Core;

namespace Basket.Services;

public sealed record ListView(int? ListId, ListLayout Layout, string? LastClosedNote);
