using System.Globalization;
using Basket.Core;

namespace Basket.Services;

public sealed record ListRowVm(int ItemId, string Name, string AddedByText, string? QuantityText, bool CanEdit);

public sealed record ListGroupVm(string Title, string CountText, IReadOnlyList<ListRowVm> Rows);

public sealed record ListPageVm(
    bool HasHouse,
    IReadOnlyList<ListGroupVm> Groups,
    string? BasketNote,
    string? ClosedNote,
    bool IsEmpty,
    string? Notice);

public sealed record CategoryOptionVm(string Value, string Text);

public sealed record ListFormVm(
    int? ItemId,
    bool IsEdit,
    string Name,
    string Quantity,
    string Category,
    IReadOnlyList<CategoryOptionVm> Categories,
    Dictionary<string, string> Errors,
    string? TopError,
    string? Notice)
{
    public string Title => IsEdit ? "Edit item" : "Add item";
}

public static class ListPresenter
{
    public static ListPageVm Build(ListView view, bool hasHouse, string? notice)
    {
        ArgumentNullException.ThrowIfNull(view);

        var myIds = view.MyItemIds ?? [];
        var groups = view.Layout.ToPickUp
            .Select(g => new ListGroupVm(
                g.Title,
                CountText(g.Items.Count),
                g.Items.Select(i => new ListRowVm(
                    i.Id,
                    i.Name,
                    myIds.Contains(i.Id) ? "Added by you" : "Added by " + i.AddedByName,
                    i.Quantity,
                    myIds.Contains(i.Id))).ToList()))
            .ToList();

        string? basketNote = view.Layout.CheckedCount > 0
            ? view.Layout.CheckedCount == 1
                ? "1 item is already in the basket"
                : view.Layout.CheckedCount.ToString(CultureInfo.InvariantCulture) + " items are already in the basket"
            : null;

        string? closedNote = string.IsNullOrWhiteSpace(view.LastClosedNote)
            ? null
            : view.LastClosedNote + " New items go on the next list.";

        var isEmpty = groups.Count == 0 && view.Layout.CheckedCount == 0;

        return new ListPageVm(hasHouse, groups, basketNote, closedNote, isEmpty, notice);
    }

    public static IReadOnlyList<CategoryOptionVm> CategoryOptions()
    {
        return ListCategories.All
            .Select(c => new CategoryOptionVm(c.ToString(), ListCategories.DisplayName(c)))
            .ToList();
    }

    public static ListFormVm NewForm(string name, string quantity, string category, Dictionary<string, string>? errors = null, string? topError = null, string? notice = null)
    {
        return new ListFormVm(
            null,
            false,
            name ?? string.Empty,
            quantity ?? string.Empty,
            category ?? string.Empty,
            CategoryOptions(),
            errors ?? new Dictionary<string, string>(StringComparer.Ordinal),
            topError,
            notice);
    }

    public static ListFormVm? EditForm(ListView view, int itemId)
    {
        ArgumentNullException.ThrowIfNull(view);

        var myIds = view.MyItemIds ?? [];
        if (!myIds.Contains(itemId))
        {
            return null;
        }

        var entry = view.Layout.ToPickUp.SelectMany(g => g.Items).FirstOrDefault(i => i.Id == itemId);
        if (entry is null)
        {
            return null;
        }

        return new ListFormVm(
            entry.Id,
            true,
            entry.Name,
            entry.Quantity ?? string.Empty,
            entry.Category.ToString(),
            CategoryOptions(),
            new Dictionary<string, string>(StringComparer.Ordinal),
            null,
            null);
    }

    private static string CountText(int count)
    {
        return count == 1
            ? "1 item"
            : count.ToString(CultureInfo.InvariantCulture) + " items";
    }
}
