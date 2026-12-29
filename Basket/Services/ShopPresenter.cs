using System.Globalization;
using Basket.Core;

namespace Basket.Services;

public sealed record ShopRowVm(int ItemId, string Text, string SubText, bool IsChecked, string AriaLabel);

public sealed record ShopGroupVm(string Title, IReadOnlyList<ShopRowVm> Rows);

public sealed record ShopPageVm(
    string ProgressText,
    IReadOnlyList<ShopGroupVm> ToPickUp,
    IReadOnlyList<ShopRowVm> InBasket,
    bool IsEmpty,
    bool AllPicked,
    bool CanFinish,
    string FinishText);

public static class ShopPresenter
{
    public static ShopPageVm Build(ListView view, string currentUserId)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(currentUserId);

        var myIds = view.MyItemIds ?? [];
        var toPickUp = view.Layout.ToPickUp
            .Select(g => new ShopGroupVm(
                g.Title,
                g.Items.Select(i => BuildRow(i, myIds, inBasket: false)).ToList()))
            .ToList();

        var inBasket = view.Layout.InBasket
            .Select(i => BuildRow(i, myIds, inBasket: true))
            .ToList();

        var total = view.Layout.TotalCount;
        var checkedCount = view.Layout.CheckedCount;
        var progress = total == 0
            ? "Nothing on the list"
            : checkedCount.ToString(CultureInfo.InvariantCulture) + " of " + total.ToString(CultureInfo.InvariantCulture) + " in basket";

        var isEmpty = total == 0;
        var allPicked = total > 0 && checkedCount == total;
        var canFinish = checkedCount > 0;
        var finishText = string.Empty;
        if (checkedCount > 0)
        {
            var remaining = total - checkedCount;
            var n = checkedCount.ToString(CultureInfo.InvariantCulture);
            finishText = remaining > 0
                ? n + " picked up. " + remaining.ToString(CultureInfo.InvariantCulture) + " not picked up will move to the next list."
                : n + " picked up. Nothing is left to move.";
        }

        return new ShopPageVm(progress, toPickUp, inBasket, isEmpty, allPicked, canFinish, finishText);
    }

    private static ShopRowVm BuildRow(ListEntry entry, IReadOnlyCollection<int> myIds, bool inBasket)
    {
        var text = string.IsNullOrWhiteSpace(entry.Quantity)
            ? entry.Name
            : entry.Name + " · " + entry.Quantity;
        var addedBy = myIds.Contains(entry.Id) ? "Added by you" : "Added by " + entry.AddedByName;
        var subText = inBasket
            ? ListCategories.DisplayName(entry.Category) + " · " + addedBy
            : addedBy;
        var ariaLabel = entry.IsChecked
            ? "Put " + entry.Name + " back on the list"
            : "Mark " + entry.Name + " as picked up";
        return new ShopRowVm(entry.Id, text, subText, entry.IsChecked, ariaLabel);
    }
}
