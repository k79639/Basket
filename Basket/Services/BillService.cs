using Basket.Core;
using Basket.Data;
using Basket.Models;
using Microsoft.EntityFrameworkCore;

namespace Basket.Services;

public class BillService(ApplicationDbContext db) : IBillService
{
    public async Task<IReadOnlyList<BillListItem>> GetMemberBillsAsync(string userId, DateOnly since)
    {
        var bills = await db.Bills
            .AsNoTracking()
            .Where(b => b.Status == BillStatus.Finalized
                && b.PurchasedOn >= since
                && b.Members.Any(m => m.UserId == userId))
            .Select(b => new
            {
                b.Id,
                b.StoreName,
                b.PurchasedOn,
                b.PayerUserId,
                b.ReceiptTotalCents,
                ItemSubtotal = b.Items.Sum(i => (int?)i.LineCents) ?? 0,
                ShareTaxTotal = b.Items.SelectMany(i => i.Shares).Sum(s => (int?)s.TaxCents) ?? 0,
                MyShareCents = b.Items.SelectMany(i => i.Shares)
                    .Where(s => s.UserId == userId)
                    .Sum(s => (int?)(s.ItemCents + s.TaxCents)) ?? 0
            })
            .OrderByDescending(b => b.PurchasedOn)
            .ThenByDescending(b => b.Id)
            .ToListAsync();

        var payerIds = bills.Select(b => b.PayerUserId).Distinct().ToList();
        var users = await db.Users
            .AsNoTracking()
            .Where(u => payerIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync();
        var names = users.ToDictionary(u => u.Id, u => NameHelper.DisplayOrEmailName(u.DisplayName, u.Email));

        return bills.Select(b => new BillListItem(
            b.Id,
            b.StoreName ?? string.Empty,
            b.PurchasedOn,
            names.GetValueOrDefault(b.PayerUserId, "Someone"),
            b.PayerUserId == userId,
            b.ReceiptTotalCents ?? (b.ItemSubtotal + b.ShareTaxTotal),
            b.MyShareCents)).ToList();
    }

    public async Task<BillDetail?> GetMemberBillAsync(int billId, string userId)
    {
        var bill = await db.Bills
            .AsNoTracking()
            .Where(b => b.Id == billId
                && b.Status == BillStatus.Finalized
                && b.Members.Any(m => m.UserId == userId))
            .Select(b => new
            {
                b.Id,
                b.StoreName,
                b.PurchasedOn,
                b.PayerUserId,
                b.ReceiptTotalCents,
                b.ReceiptTaxCents,
                b.ReceiptSubtotalCents,
                MemberCount = b.Members.Count,
                MemberIds = b.Members.Select(m => m.UserId).ToList(),
                Items = b.Items
                    .OrderBy(i => i.Position)
                    .Select(i => new
                    {
                        i.Id,
                        i.Position,
                        i.Name,
                        i.HasHst,
                        i.Quantity,
                        i.UnitsPerPack,
                        i.LineCents,
                        Shares = i.Shares.Select(s => new
                        {
                            s.UserId,
                            s.Units,
                            s.ItemCents,
                            s.TaxCents
                        }).ToList()
                    }).ToList()
            })
            .FirstOrDefaultAsync();

        if (bill == null)
        {
            return null;
        }

        var userIds = bill.MemberIds.Concat([bill.PayerUserId]).Distinct().ToList();
        var users = await db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync();
        var names = users.ToDictionary(u => u.Id, u => NameHelper.DisplayOrEmailName(u.DisplayName, u.Email));

        var items = bill.Items.Select(i => new ItemInput(
            i.Id,
            i.Position,
            i.Name,
            i.HasHst,
            i.Quantity,
            i.UnitsPerPack,
            i.LineCents,
            i.Shares.Select(s => new ShareInput(s.UserId, s.Units, s.ItemCents, s.TaxCents)).ToList())).ToList();

        var result = MemberBillBuilder.Build(items, userId, bill.MemberCount);

        var receiptTotal = bill.ReceiptTotalCents
            ?? (bill.Items.Sum(i => i.LineCents) + bill.Items.SelectMany(i => i.Shares).Sum(s => s.TaxCents));

        return new BillDetail(
            bill.Id,
            bill.StoreName ?? string.Empty,
            bill.PurchasedOn,
            names.GetValueOrDefault(bill.PayerUserId, "Someone"),
            bill.PayerUserId == userId,
            receiptTotal,
            bill.MemberCount,
            result,
            names.Where(kv => bill.MemberIds.Contains(kv.Key) || kv.Key == bill.PayerUserId)
                .ToDictionary(kv => kv.Key, kv => kv.Value));
    }
}
