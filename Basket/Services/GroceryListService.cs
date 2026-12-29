using System.Globalization;
using Basket.Core;
using Basket.Data;
using Basket.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Basket.Services;

public sealed class GroceryListService(
    ApplicationDbContext db,
    ICurrentGroup currentGroup,
    TimeProvider time) : IGroceryListService
{
    private const string NotInHouseMessage = "You are not in a house.";
    private const string FinishNoneTickedMessage = "Tick at least one item first.";
    private const string FinishRetryMessage = "Could not finish. Try again.";

    public async Task<ListView> GetOpenListAsync(string userId)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null || !await IsHouseUserAsync(userId, groupId.Value))
        {
            return EmptyView(null);
        }

        var openList = await db.GroceryLists.AsNoTracking()
            .FirstOrDefaultAsync(l => l.ClosedAt == null);

        if (openList is null)
        {
            return EmptyView(await LastClosedNoteAsync());
        }

        var items = await db.GroceryItems.AsNoTracking()
            .Where(i => i.ListId == openList.Id)
            .ToListAsync();

        var addedByIds = items.Select(i => i.AddedByUserId).Distinct(StringComparer.Ordinal).ToList();
        var names = await db.Users.AsNoTracking()
            .Where(u => u.GroupId == groupId.Value && addedByIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync();

        var nameMap = names.ToDictionary(
            u => u.Id,
            u => NameHelper.DisplayOrEmailName(u.DisplayName, u.Email),
            StringComparer.Ordinal);

        var entries = items
            .Select(i => new ListEntry(
                i.Id,
                i.Name,
                i.Quantity,
                i.Category,
                nameMap.TryGetValue(i.AddedByUserId, out var n) ? n : "Someone",
                i.IsChecked,
                i.AddedAt))
            .ToList();

        var layout = ListLayoutBuilder.Build(entries);
        string? note = null;
        if (items.Count == 0)
        {
            note = await LastClosedNoteAsync();
        }

        var myItemIds = items
            .Where(i => string.Equals(i.AddedByUserId, userId, StringComparison.Ordinal))
            .Select(i => i.Id)
            .ToList();

        return new ListView(openList.Id, layout, note, myItemIds);
    }

    public async Task<DraftResult<int>> AddItemAsync(string userId, string? name, string? quantity, string? category)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null)
        {
            return DraftResult<int>.Invalid(NotInHouseMessage);
        }

        if (!await IsHouseUserAsync(userId, groupId.Value))
        {
            return DraftResult<int>.Invalid(NotInHouseMessage);
        }

        if (!ListItemValidator.TryNormalize(name, quantity, category, out var item, out var errors))
        {
            return DraftResult<int>.Invalid(FirstError(errors));
        }

        var list = await GetOrCreateOpenListAsync(groupId.Value);
        if (list is null)
        {
            // retry once for race on unique open-list index
            list = await GetOrCreateOpenListAsync(groupId.Value);
            if (list is null)
            {
                return DraftResult<int>.Invalid(FinishRetryMessage);
            }
        }

        var duplicate = await FindDuplicateAsync(list.Id, item!.Name, ListItemValidator.DuplicateKey(item.Name), excludeItemId: null);
        if (duplicate is not null)
        {
            return DraftResult<int>.Invalid(await DuplicateMessageAsync(groupId.Value, duplicate.AddedByUserId));
        }

        var entity = new GroceryItem
        {
            ListId = list.Id,
            GroupId = groupId.Value,
            Name = item.Name,
            DuplicateKey = ListItemValidator.DuplicateKey(item.Name),
            Quantity = item.Quantity,
            Category = item.Category,
            AddedByUserId = userId,
            AddedAt = time.GetUtcNow(),
            IsChecked = false
        };

        db.GroceryItems.Add(entity);
        try
        {
            await db.SaveChangesAsync();
            return DraftResult<int>.Ok(entity.Id);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.ChangeTracker.Clear();

            var currentList = await db.GroceryLists.AsNoTracking().FirstOrDefaultAsync(l => l.ClosedAt == null);
            if (currentList is null)
            {
                return DraftResult<int>.Invalid(FinishRetryMessage);
            }

            var dup = await FindDuplicateAsync(currentList.Id, item.Name, ListItemValidator.DuplicateKey(item.Name), excludeItemId: null);
            if (dup is not null)
            {
                return DraftResult<int>.Invalid(await DuplicateMessageAsync(groupId.Value, dup.AddedByUserId));
            }

            return DraftResult<int>.Invalid(FinishRetryMessage);
        }
    }

    public async Task<DraftResult<bool>> UpdateItemAsync(string userId, int itemId, string? name, string? quantity, string? category)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null)
        {
            return DraftResult<bool>.Invalid(NotInHouseMessage);
        }

        if (!await IsHouseUserAsync(userId, groupId.Value))
        {
            return DraftResult<bool>.NotFound();
        }

        var entity = await db.GroceryItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.List.ClosedAt == null && i.AddedByUserId == userId);
        if (entity is null)
        {
            return DraftResult<bool>.NotFound();
        }

        if (!ListItemValidator.TryNormalize(name, quantity, category, out var item, out var errors))
        {
            return DraftResult<bool>.Invalid(FirstError(errors));
        }

        var duplicate = await FindDuplicateAsync(entity.ListId, item!.Name, ListItemValidator.DuplicateKey(item.Name), excludeItemId: entity.Id);
        if (duplicate is not null)
        {
            return DraftResult<bool>.Invalid(await DuplicateMessageAsync(groupId.Value, duplicate.AddedByUserId));
        }

        entity.Name = item.Name;
        entity.DuplicateKey = ListItemValidator.DuplicateKey(item.Name);
        entity.Quantity = item.Quantity;
        entity.Category = item.Category;

        try
        {
            await db.SaveChangesAsync();
            return DraftResult<bool>.Ok(true);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.ChangeTracker.Clear();
            var dup = await FindDuplicateAsync(entity.ListId, item.Name, ListItemValidator.DuplicateKey(item.Name), excludeItemId: entity.Id);
            if (dup is not null)
            {
                return DraftResult<bool>.Invalid(await DuplicateMessageAsync(groupId.Value, dup.AddedByUserId));
            }

            return DraftResult<bool>.Invalid(FinishRetryMessage);
        }
    }

    public async Task<DraftResult<bool>> DeleteItemAsync(string userId, int itemId)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null)
        {
            return DraftResult<bool>.Invalid(NotInHouseMessage);
        }

        if (!await IsHouseUserAsync(userId, groupId.Value))
        {
            return DraftResult<bool>.NotFound();
        }

        var entity = await db.GroceryItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.List.ClosedAt == null && i.AddedByUserId == userId);
        if (entity is null)
        {
            return DraftResult<bool>.NotFound();
        }

        db.GroceryItems.Remove(entity);
        await db.SaveChangesAsync();
        return DraftResult<bool>.Ok(true);
    }

    public async Task<DraftResult<bool>> SetCheckedAsync(string userId, int itemId, bool isChecked)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null)
        {
            return DraftResult<bool>.Invalid(NotInHouseMessage);
        }

        if (!await IsHouseUserAsync(userId, groupId.Value))
        {
            return DraftResult<bool>.NotFound();
        }

        var entity = await db.GroceryItems
            .FirstOrDefaultAsync(i => i.Id == itemId && i.List.ClosedAt == null);
        if (entity is null)
        {
            return DraftResult<bool>.NotFound();
        }

        if (entity.IsChecked == isChecked)
        {
            return DraftResult<bool>.Ok(true);
        }

        entity.IsChecked = isChecked;
        if (isChecked)
        {
            entity.CheckedByUserId = userId;
            entity.CheckedAt = time.GetUtcNow();
        }
        else
        {
            entity.CheckedByUserId = null;
            entity.CheckedAt = null;
        }

        await db.SaveChangesAsync();
        return DraftResult<bool>.Ok(true);
    }

    public async Task<DraftResult<int>> FinishShoppingAsync(string userId)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null)
        {
            return DraftResult<int>.Invalid(NotInHouseMessage);
        }

        if (!await IsHouseUserAsync(userId, groupId.Value))
        {
            return DraftResult<int>.Invalid(NotInHouseMessage);
        }

        var openList = await db.GroceryLists
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.ClosedAt == null);
        if (openList is null)
        {
            return DraftResult<int>.Invalid(FinishNoneTickedMessage);
        }

        var ticked = openList.Items.Where(i => i.IsChecked).ToList();
        if (ticked.Count == 0)
        {
            return DraftResult<int>.Invalid(FinishNoneTickedMessage);
        }

        var unticked = openList.Items.Where(i => !i.IsChecked).ToList();
        var now = time.GetUtcNow();
        openList.ClosedAt = now;
        openList.ClosedByUserId = userId;

        if (unticked.Count > 0)
        {
            var newList = new GroceryList
            {
                GroupId = groupId.Value,
                CreatedAt = now
            };
            db.GroceryLists.Add(newList);

            foreach (var item in unticked)
            {
                item.List = newList;
                item.GroupId = groupId.Value;
            }
        }

        try
        {
            await db.SaveChangesAsync();
            return DraftResult<int>.Ok(unticked.Count);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.ChangeTracker.Clear();
            return DraftResult<int>.Invalid(FinishRetryMessage);
        }
    }

    private async Task<bool> IsHouseUserAsync(string userId, int groupId)
    {
        return await db.Users.AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.GroupId == groupId);
    }

    private async Task<GroceryList?> GetOrCreateOpenListAsync(int groupId)
    {
        var existing = await db.GroceryLists.FirstOrDefaultAsync(l => l.ClosedAt == null);
        if (existing is not null)
        {
            return existing;
        }

        var list = new GroceryList
        {
            GroupId = groupId,
            CreatedAt = time.GetUtcNow()
        };
        db.GroceryLists.Add(list);
        try
        {
            await db.SaveChangesAsync();
            return list;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.ChangeTracker.Clear();
            return await db.GroceryLists.FirstOrDefaultAsync(l => l.ClosedAt == null);
        }
    }

    private async Task<GroceryItem?> FindDuplicateAsync(int listId, string name, string duplicateKey, int? excludeItemId)
    {
        var query = db.GroceryItems.AsNoTracking().Where(i => i.ListId == listId);
        if (excludeItemId.HasValue)
        {
            query = query.Where(i => i.Id != excludeItemId.Value);
        }

        var byKey = await query.FirstOrDefaultAsync(i => i.DuplicateKey == duplicateKey);
        if (byKey is not null)
        {
            return byKey;
        }

        // Defensive fallback; unique index is on DuplicateKey.
        var items = await query.Select(i => new { i.Id, i.Name, i.AddedByUserId, i.DuplicateKey }).ToListAsync();
        var match = items.FirstOrDefault(i => string.Equals(i.DuplicateKey, duplicateKey, StringComparison.Ordinal));
        if (match is null)
        {
            return null;
        }

        return await db.GroceryItems.AsNoTracking().FirstOrDefaultAsync(i => i.Id == match.Id);
    }

    private async Task<string> DuplicateMessageAsync(int groupId, string addedByUserId)
    {
        var user = await db.Users.AsNoTracking()
            .Where(u => u.GroupId == groupId && u.Id == addedByUserId)
            .Select(u => new { u.DisplayName, u.Email })
            .FirstOrDefaultAsync();
        var name = user is null ? "Someone" : NameHelper.DisplayOrEmailName(user.DisplayName, user.Email);
        return "Already on the list (added by " + name + ").";
    }

    private async Task<string?> LastClosedNoteAsync()
    {
        // Order on the client: SQLite provider used in tests cannot ORDER BY DateTimeOffset.
        var closed = (await db.GroceryLists.AsNoTracking()
                .Where(l => l.ClosedAt != null)
                .ToListAsync())
            .OrderByDescending(l => l.ClosedAt)
            .FirstOrDefault();
        if (closed is null || closed.ClosedAt is null)
        {
            return null;
        }

        string name = "Someone";
        if (!string.IsNullOrEmpty(closed.ClosedByUserId))
        {
            var user = await db.Users.AsNoTracking()
                .Where(u => u.Id == closed.ClosedByUserId)
                .Select(u => new { u.DisplayName, u.Email, u.GroupId })
                .FirstOrDefaultAsync();
            if (user is not null && user.GroupId == currentGroup.GroupId)
            {
                name = NameHelper.DisplayOrEmailName(user.DisplayName, user.Email);
            }
        }

        // Use first token of display name as "FirstName" style note; if email-like fallback, keep full display.
        var firstName = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? name;
        var date = closed.ClosedAt.Value.ToUniversalTime().ToString("MMM d", CultureInfo.InvariantCulture);
        return firstName + " finished shopping on " + date + ".";
    }

    private static string FirstError(Dictionary<string, string> errors)
    {
        foreach (var key in new[] { "name", "quantity", "category" })
        {
            if (errors.TryGetValue(key, out var message))
            {
                return message;
            }
        }

        return errors.Values.FirstOrDefault() ?? "Invalid item.";
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
    {
        if (ex.InnerException is PostgresException postgres)
        {
            return postgres.SqlState == PostgresErrorCodes.UniqueViolation;
        }

        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase);
    }

    private static ListView EmptyView(string? note)
    {
        return new ListView(null, new ListLayout([], [], 0, 0), note);
    }
}
