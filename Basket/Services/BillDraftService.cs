using Basket.Core;
using Basket.Data;
using Basket.Models;
using Microsoft.EntityFrameworkCore;

namespace Basket.Services;

public class BillDraftService(ApplicationDbContext db, ICurrentGroup currentGroup, TimeProvider timeProvider) : IBillDraftService
{
    public async Task<DraftResult<int>> CreateDraftAsync(string payerUserId, string storeName, DateOnly purchasedOn, IReadOnlyList<string> memberUserIds)
    {
        if (currentGroup.GroupId is null)
        {
            return DraftResult<int>.Invalid("No house selected.");
        }

        var groupId = currentGroup.GroupId.Value;
        var trimmedStore = (storeName ?? string.Empty).Trim();
        if (trimmedStore.Length == 0)
        {
            return DraftResult<int>.Invalid("Store name is required.");
        }

        if (trimmedStore.Length > 100)
        {
            return DraftResult<int>.Invalid("Store name is too long.");
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (purchasedOn > today.AddDays(1))
        {
            return DraftResult<int>.Invalid("Purchase date is too far in the future.");
        }

        if (purchasedOn < today.AddYears(-1))
        {
            return DraftResult<int>.Invalid("Purchase date is too old.");
        }

        var group = await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupId);
        if (group is null)
        {
            return DraftResult<int>.Invalid("House was not found.");
        }

        var requestedIds = (memberUserIds ?? Array.Empty<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (!requestedIds.Contains(payerUserId))
        {
            requestedIds.Add(payerUserId);
        }

        var users = await db.Users.AsNoTracking()
            .Where(u => u.GroupId == groupId && requestedIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync();

        if (users.Count != requestedIds.Count)
        {
            return DraftResult<int>.Invalid("One or more people are not in this house.");
        }

        var payer = users.FirstOrDefault(u => u.Id == payerUserId);
        if (payer is null)
        {
            return DraftResult<int>.Invalid("Payer is not in this house.");
        }

        var draftCount = await db.Bills.CountAsync(b => b.PayerUserId == payerUserId && b.Status == BillStatus.Draft);
        if (draftCount >= 5)
        {
            return DraftResult<int>.Invalid("You already have 5 drafts. Finish or delete one first.");
        }

        var orderedOthers = users
            .Where(u => u.Id != payerUserId)
            .OrderBy(u => NameHelper.DisplayOrEmailName(u.DisplayName, u.Email), StringComparer.Ordinal)
            .ThenBy(u => u.Id, StringComparer.Ordinal)
            .ToList();

        var bill = new Bill
        {
            GroupId = groupId,
            PayerUserId = payerUserId,
            StoreName = trimmedStore,
            PurchasedOn = purchasedOn,
            CreatedAt = timeProvider.GetUtcNow(),
            Status = BillStatus.Draft,
            HstPercent = group.HstPercent
        };
        bill.Members.Add(new BillMember { UserId = payerUserId });
        foreach (var user in orderedOthers)
        {
            bill.Members.Add(new BillMember { UserId = user.Id });
        }

        db.Bills.Add(bill);
        await db.SaveChangesAsync();
        return DraftResult<int>.Ok(bill.Id);
    }

    public async Task<DraftResult<DraftBill>> GetDraftAsync(string payerUserId, int billId)
    {
        var bill = await LoadDraftAsync(billId, payerUserId, includeItems: true, includeShares: true);
        if (bill.Result.Status != DraftStatus.Ok)
        {
            return DraftResult<DraftBill>.Invalid(bill.Result.Error ?? string.Empty) with { Status = bill.Result.Status, Value = null };
        }

        var loaded = bill.Bill!;
        var members = await LoadMembersAsync(loaded);
        var calc = BuildCalc(loaded, members.Select(m => m.UserId).ToList());
        var draft = BuildDraftBill(loaded, members, calc);
        return DraftResult<DraftBill>.Ok(draft);
    }

    public async Task<IReadOnlyList<(int BillId, string StoreName, DateOnly PurchasedOn, int ItemCount)>> ListDraftsAsync(string payerUserId)
    {
        var drafts = await db.Bills.AsNoTracking()
            .Where(b => b.PayerUserId == payerUserId && b.Status == BillStatus.Draft)
            .Select(b => new { b.Id, b.StoreName, b.PurchasedOn, b.CreatedAt, ItemCount = b.Items.Count })
            .ToListAsync();

        return drafts
            .OrderByDescending(d => d.CreatedAt)
            .ThenByDescending(d => d.Id)
            .Select(d => (d.Id, d.StoreName ?? string.Empty, d.PurchasedOn, d.ItemCount))
            .ToList();
    }

    public async Task<DraftResult<int>> AddItemAsync(string payerUserId, int billId, NewItem item)
    {
        var loaded = await LoadDraftAsync(billId, payerUserId, includeItems: true, includeShares: true);
        if (loaded.Result.Status != DraftStatus.Ok)
        {
            return DraftResult<int>.Invalid(loaded.Result.Error ?? string.Empty) with { Status = loaded.Result.Status, Value = default };
        }

        var bill = loaded.Bill!;
        if (bill.Items.Count >= 200)
        {
            return DraftResult<int>.Invalid("A bill can have at most 200 items.");
        }

        var validated = ValidateItem(item);
        if (validated.Status != DraftStatus.Ok)
        {
            return DraftResult<int>.Invalid(validated.Error ?? string.Empty) with { Status = validated.Status, Value = default };
        }

        var position = bill.Items.Count == 0 ? 1 : bill.Items.Max(i => i.Position) + 1;
        var entity = new BillItem
        {
            BillId = bill.Id,
            Position = position,
            Name = validated.Value!.Name,
            RawName = validated.Value.RawName,
            Quantity = validated.Value.Quantity,
            UnitsPerPack = validated.Value.UnitsPerPack,
            LineCents = validated.Value.LineCents,
            HasHst = validated.Value.HasHst
        };
        bill.Items.Add(entity);
        Recalculate(bill, await LoadMemberIdsAsync(bill));
        await db.SaveChangesAsync();
        return DraftResult<int>.Ok(entity.Id);
    }

    public async Task<DraftResult<bool>> UpdateItemAsync(string payerUserId, int billId, int itemId, NewItem item)
    {
        var loaded = await LoadDraftAsync(billId, payerUserId, includeItems: true, includeShares: true);
        if (loaded.Result.Status != DraftStatus.Ok)
        {
            return DraftResult<bool>.Invalid(loaded.Result.Error ?? string.Empty) with { Status = loaded.Result.Status, Value = default };
        }

        var bill = loaded.Bill!;
        var entity = bill.Items.FirstOrDefault(i => i.Id == itemId);
        if (entity is null)
        {
            return DraftResult<bool>.NotFound();
        }

        var validated = ValidateItem(item);
        if (validated.Status != DraftStatus.Ok)
        {
            return DraftResult<bool>.Invalid(validated.Error ?? string.Empty) with { Status = validated.Status, Value = default };
        }

        var totalUnitsChanged = (entity.Quantity * entity.UnitsPerPack) != (validated.Value!.Quantity * validated.Value.UnitsPerPack);
        entity.Name = validated.Value.Name;
        entity.RawName = validated.Value.RawName;
        entity.Quantity = validated.Value.Quantity;
        entity.UnitsPerPack = validated.Value.UnitsPerPack;
        entity.LineCents = validated.Value.LineCents;
        entity.HasHst = validated.Value.HasHst;

        if (totalUnitsChanged && entity.Shares.Count > 0)
        {
            db.ItemShares.RemoveRange(entity.Shares);
            entity.Shares.Clear();
        }

        Recalculate(bill, await LoadMemberIdsAsync(bill));
        await db.SaveChangesAsync();
        return DraftResult<bool>.Ok(true);
    }

    public async Task<DraftResult<bool>> DeleteItemAsync(string payerUserId, int billId, int itemId)
    {
        var loaded = await LoadDraftAsync(billId, payerUserId, includeItems: true, includeShares: true);
        if (loaded.Result.Status != DraftStatus.Ok)
        {
            return DraftResult<bool>.Invalid(loaded.Result.Error ?? string.Empty) with { Status = loaded.Result.Status, Value = default };
        }

        var bill = loaded.Bill!;
        var entity = bill.Items.FirstOrDefault(i => i.Id == itemId);
        if (entity is null)
        {
            return DraftResult<bool>.NotFound();
        }

        db.BillItems.Remove(entity);
        bill.Items.Remove(entity);
        Recalculate(bill, await LoadMemberIdsAsync(bill));
        await db.SaveChangesAsync();
        return DraftResult<bool>.Ok(true);
    }

    public async Task<DraftResult<bool>> DeleteDraftAsync(string payerUserId, int billId)
    {
        var loaded = await LoadDraftAsync(billId, payerUserId);
        if (loaded.Result.Status != DraftStatus.Ok)
        {
            return DraftResult<bool>.Invalid(loaded.Result.Error ?? string.Empty) with { Status = loaded.Result.Status, Value = default };
        }

        db.Bills.Remove(loaded.Bill!);
        await db.SaveChangesAsync();
        return DraftResult<bool>.Ok(true);
    }

    private async Task<(DraftResult<bool> Result, Bill? Bill)> LoadDraftAsync(int billId, string payerUserId, bool includeItems = false, bool includeShares = false)
    {
        IQueryable<Bill> query = db.Bills;
        if (includeItems)
        {
            query = query.Include(b => b.Items);
        }

        if (includeShares)
        {
            query = query.Include(b => b.Items).ThenInclude(i => i.Shares);
        }

        var bill = await query.FirstOrDefaultAsync(b => b.Id == billId);
        if (bill is null || bill.PayerUserId != payerUserId)
        {
            return (DraftResult<bool>.NotFound(), null);
        }

        if (bill.Status != BillStatus.Draft)
        {
            return (DraftResult<bool>.Locked(), null);
        }

        return (DraftResult<bool>.Ok(true), bill);
    }

    private async Task<List<DraftMember>> LoadMembersAsync(Bill bill)
    {
        var memberIds = await db.BillMembers.AsNoTracking()
            .Where(m => m.BillId == bill.Id)
            .Select(m => m.UserId)
            .ToListAsync();

        var users = await db.Users.AsNoTracking()
            .Where(u => memberIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync();

        return OrderMembers(bill.PayerUserId, users.Select(u => (u.Id, u.DisplayName, u.Email)).ToList());
    }

    private async Task<List<string>> LoadMemberIdsAsync(Bill bill)
    {
        var members = await LoadMembersAsync(bill);
        return members.Select(m => m.UserId).ToList();
    }

    private static List<DraftMember> OrderMembers(string payerUserId, List<(string Id, string? DisplayName, string? Email)> users)
    {
        var payer = users.First(u => u.Id == payerUserId);
        var others = users
            .Where(u => u.Id != payerUserId)
            .OrderBy(u => NameHelper.DisplayOrEmailName(u.DisplayName, u.Email), StringComparer.Ordinal)
            .ThenBy(u => u.Id, StringComparer.Ordinal)
            .ToList();

        var ordered = new List<DraftMember>(users.Count)
        {
            new(payer.Id, NameHelper.DisplayOrEmailName(payer.DisplayName, payer.Email), true)
        };
        ordered.AddRange(others.Select(u => new DraftMember(u.Id, NameHelper.DisplayOrEmailName(u.DisplayName, u.Email), false)));
        return ordered;
    }

    private static DraftResult<NewItem> ValidateItem(NewItem item)
    {
        var name = (item.Name ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            return DraftResult<NewItem>.Invalid("Item name is required.");
        }

        if (name.Length > 200)
        {
            return DraftResult<NewItem>.Invalid("Item name is too long.");
        }

        var rawName = item.RawName?.Trim();
        if (rawName is not null && rawName.Length > 200)
        {
            return DraftResult<NewItem>.Invalid("Raw name is too long.");
        }

        if (item.Quantity < 1 || item.Quantity > 999)
        {
            return DraftResult<NewItem>.Invalid("Quantity must be between 1 and 999.");
        }

        if (item.UnitsPerPack < 1 || item.UnitsPerPack > 999)
        {
            return DraftResult<NewItem>.Invalid("Units per pack must be between 1 and 999.");
        }

        if (item.Quantity * item.UnitsPerPack > 999)
        {
            return DraftResult<NewItem>.Invalid("Total units must be 999 or less.");
        }

        if (item.LineCents < 0 || item.LineCents > 99_999_999)
        {
            return DraftResult<NewItem>.Invalid("Price is not valid.");
        }

        return DraftResult<NewItem>.Ok(new NewItem(name, rawName, item.Quantity, item.UnitsPerPack, item.LineCents, item.HasHst));
    }

    private void Recalculate(Bill bill, IReadOnlyList<string> memberIds)
    {
        var orderedItems = bill.Items.OrderBy(i => i.Position).ThenBy(i => i.Id).ToList();
        var calcItems = orderedItems.Select(item =>
        {
            var units = new int[memberIds.Count];
            for (var m = 0; m < memberIds.Count; m++)
            {
                var share = item.Shares.FirstOrDefault(s => s.UserId == memberIds[m]);
                units[m] = share?.Units ?? 0;
            }

            return new CalcItem(item.Id, item.LineCents, item.HasHst, units);
        }).ToList();

        var calc = BillCalculator.Calculate(calcItems, memberIds.Count, bill.HstPercent, bill.ReceiptTaxCents);

        var existingShares = bill.Items.SelectMany(i => i.Shares).ToList();
        if (existingShares.Count > 0)
        {
            db.ItemShares.RemoveRange(existingShares);
        }

        foreach (var item in orderedItems)
        {
            item.Shares.Clear();
        }

        for (var i = 0; i < orderedItems.Count; i++)
        {
            var result = calc.Items[i];
            var entity = orderedItems[i];
            for (var m = 0; m < memberIds.Count; m++)
            {
                var units = calcItems[i].Units[m];
                if (units <= 0)
                {
                    continue;
                }

                var share = new ItemShare
                {
                    BillItemId = entity.Id,
                    UserId = memberIds[m],
                    Units = units,
                    ItemCents = result.Shares[m].ItemCents,
                    TaxCents = result.Shares[m].TaxCents
                };
                entity.Shares.Add(share);
            }
        }

    }

    private static DraftBill BuildDraftBill(Bill bill, IReadOnlyList<DraftMember> members, BillCalcResult calc)
    {
        var memberIds = members.Select(m => m.UserId).ToList();
        var items = bill.Items
            .OrderBy(i => i.Position)
            .ThenBy(i => i.Id)
            .Select((item, index) =>
            {
                var units = new int[memberIds.Count];
                for (var m = 0; m < memberIds.Count; m++)
                {
                    units[m] = item.Shares.FirstOrDefault(s => s.UserId == memberIds[m])?.Units ?? 0;
                }

                var calcItem = calc.Items[index];
                return new DraftItem(item.Id, item.Position, item.Name, item.RawName, item.Quantity, item.UnitsPerPack, item.LineCents, item.HasHst, units, calcItem.TaxCents, calcItem.IsSplit);
            })
            .ToList();

        return new DraftBill(
            bill.Id,
            bill.StoreName ?? string.Empty,
            bill.PurchasedOn,
            bill.HstPercent,
            members,
            items,
            bill.ReceiptSubtotalCents,
            bill.ReceiptTaxCents,
            bill.ReceiptTotalCents,
            calc);
    }

    private static BillCalcResult BuildCalc(Bill bill, IReadOnlyList<string> memberIds)
    {
        var orderedItems = bill.Items.OrderBy(i => i.Position).ThenBy(i => i.Id).ToList();
        var calcItems = orderedItems.Select(item =>
        {
            var units = new int[memberIds.Count];
            for (var m = 0; m < memberIds.Count; m++)
            {
                units[m] = item.Shares.FirstOrDefault(s => s.UserId == memberIds[m])?.Units ?? 0;
            }

            return new CalcItem(item.Id, item.LineCents, item.HasHst, units);
        }).ToList();

        return BillCalculator.Calculate(calcItems, memberIds.Count, bill.HstPercent, bill.ReceiptTaxCents);
    }
}
