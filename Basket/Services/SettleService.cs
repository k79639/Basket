using Basket.Core;
using Basket.Data;
using Microsoft.EntityFrameworkCore;
using BillStatus = Basket.Models.BillStatus;
using CorePayment = Basket.Core.Payment;
using Payment = Basket.Models.Payment;

namespace Basket.Services;

public interface ISettleService
{
    Task<SettleOverview> GetOverviewAsync(string userId);
    Task<DraftResult<int>> RecordPaymentAsync(string receiverUserId, string fromUserId, int cents, string idempotencyKey);
    Task<DraftResult<bool>> UndoPaymentAsync(string receiverUserId, int paymentId);
}

public sealed class SettleService(
    ApplicationDbContext db,
    ICurrentGroup currentGroup,
    TimeProvider time) : ISettleService
{
    private static readonly TimeSpan UndoWindow = TimeSpan.FromHours(24);
    private const int MaxPaymentCents = 99_999_999;

    public async Task<SettleOverview> GetOverviewAsync(string userId)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null)
        {
            return new SettleOverview([], 0, 0, []);
        }

        var (pairs, billDebts) = await LoadBalancesAsync();
        var balance = BalanceCalculator.ForUser(userId, pairs);

        // Order on the client: SQLite cannot ORDER BY DateTimeOffset.
        var recent = (await db.Payments.AsNoTracking()
                .Where(p => p.FromUserId == userId || p.ToUserId == userId)
                .ToListAsync())
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(20)
            .ToList();

        var nameIds = balance.YouOwe.Concat(balance.OwedToYou)
            .Select(p => p.DebtorId == userId ? p.CreditorId : p.DebtorId)
            .Concat(recent.SelectMany(p => new[] { p.FromUserId, p.ToUserId }))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var names = await db.Users.AsNoTracking()
            .Where(u => u.GroupId == groupId && nameIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => NameHelper.DisplayOrEmailName(u.DisplayName, u.Email));

        var cards = balance.YouOwe.Select(p => BuildCard(p, true, userId, names, billDebts))
            .Concat(balance.OwedToYou.Select(p => BuildCard(p, false, userId, names, billDebts)))
            .OrderByDescending(c => c.Cents)
            .ThenBy(c => c.OtherName, StringComparer.Ordinal)
            .ThenBy(c => c.OtherUserId, StringComparer.Ordinal)
            .ToList();

        var now = time.GetUtcNow();
        var recentRows = recent.Select(p => new PaymentRow(
            p.Id,
            NameOrSomeone(names, p.FromUserId),
            NameOrSomeone(names, p.ToUserId),
            p.ToUserId == userId,
            p.Cents,
            p.CreatedAt,
            p.UndoneAt is not null,
            p.ToUserId == userId && p.UndoneAt is null && now < p.CreatedAt + UndoWindow))
            .ToList();

        return new SettleOverview(cards, balance.TotalYouOwe, balance.TotalOwedToYou, recentRows);
    }

    public async Task<DraftResult<int>> RecordPaymentAsync(string receiverUserId, string fromUserId, int cents, string idempotencyKey)
    {
        var groupId = currentGroup.GroupId;
        if (groupId is null)
        {
            return DraftResult<int>.Invalid("You do not have a house.");
        }

        if (!IsValidKey(idempotencyKey))
        {
            return DraftResult<int>.Invalid("Use 8 to 64 letters, digits or dashes for the payment key.");
        }

        var existing = await db.Payments.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ToUserId == receiverUserId && p.IdempotencyKey == idempotencyKey);
        if (existing is not null)
        {
            return DraftResult<int>.Ok(existing.Id);
        }

        if (string.IsNullOrWhiteSpace(receiverUserId) || string.IsNullOrWhiteSpace(fromUserId) ||
            StringComparer.Ordinal.Equals(receiverUserId, fromUserId))
        {
            return DraftResult<int>.Invalid("Pick a different person.");
        }

        var groupUserIds = await db.Users.AsNoTracking()
            .Where(u => u.GroupId == groupId && (u.Id == receiverUserId || u.Id == fromUserId))
            .Select(u => u.Id)
            .ToListAsync();
        if (!groupUserIds.Contains(receiverUserId, StringComparer.Ordinal) ||
            !groupUserIds.Contains(fromUserId, StringComparer.Ordinal))
        {
            return DraftResult<int>.Invalid("Those people are not in your house.");
        }

        if (cents < 1 || cents > MaxPaymentCents)
        {
            return DraftResult<int>.Invalid("Enter an amount from $0.01 to $999,999.99.");
        }

        var (pairs, _) = await LoadBalancesAsync();
        var balance = BalanceCalculator.ForUser(fromUserId, pairs);
        var owed = balance.YouOwe.FirstOrDefault(p => p.CreditorId == receiverUserId);
        if (owed is null)
        {
            return DraftResult<int>.Invalid("They do not owe you anything.");
        }

        if (cents > owed.Cents)
        {
            return DraftResult<int>.Invalid("That is more than they owe you.");
        }

        var payment = new Payment
        {
            GroupId = groupId.Value,
            FromUserId = fromUserId,
            ToUserId = receiverUserId,
            Cents = cents,
            CreatedAt = time.GetUtcNow(),
            UndoneAt = null,
            IdempotencyKey = idempotencyKey
        };
        db.Payments.Add(payment);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            db.Entry(payment).State = EntityState.Detached;
            var concurrent = await db.Payments.AsNoTracking()
                .FirstOrDefaultAsync(p => p.ToUserId == receiverUserId && p.IdempotencyKey == idempotencyKey);
            if (concurrent is not null)
            {
                return DraftResult<int>.Ok(concurrent.Id);
            }

            throw;
        }

        return DraftResult<int>.Ok(payment.Id);
    }

    public async Task<DraftResult<bool>> UndoPaymentAsync(string receiverUserId, int paymentId)
    {
        var payment = await db.Payments
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.ToUserId == receiverUserId);
        if (payment is null)
        {
            return DraftResult<bool>.NotFound();
        }

        if (payment.UndoneAt is not null)
        {
            return DraftResult<bool>.Invalid("This payment was already undone.");
        }

        var now = time.GetUtcNow();
        if (now >= payment.CreatedAt + UndoWindow)
        {
            return DraftResult<bool>.Invalid("You can only undo a payment for 24 hours.");
        }

        payment.UndoneAt = now;
        await db.SaveChangesAsync();
        return DraftResult<bool>.Ok(true);
    }

    private async Task<(IReadOnlyList<PairBalance> Pairs, IReadOnlyList<(Debt Debt, int BillId)> BillDebts)> LoadBalancesAsync()
    {
        var rows = await db.ItemShares.AsNoTracking()
            .Where(s => s.BillItem.Bill.Status == BillStatus.Finalized)
            .Select(s => new
            {
                s.BillItem.BillId,
                s.BillItem.Bill.PayerUserId,
                s.UserId,
                s.ItemCents,
                s.TaxCents
            })
            .GroupBy(x => new { x.BillId, x.PayerUserId, x.UserId })
            .Select(g => new
            {
                g.Key.BillId,
                g.Key.PayerUserId,
                g.Key.UserId,
                Cents = g.Sum(x => x.ItemCents + x.TaxCents)
            })
            .Where(x => x.Cents > 0)
            .ToListAsync();

        var billDebts = new List<(Debt Debt, int BillId)>();
        foreach (var row in rows)
        {
            if (StringComparer.Ordinal.Equals(row.PayerUserId, row.UserId))
            {
                continue;
            }

            billDebts.Add((new Debt(row.PayerUserId, row.UserId, row.Cents), row.BillId));
        }

        var payments = await db.Payments.AsNoTracking()
            .Where(p => p.UndoneAt == null)
            .Select(p => new CorePayment(p.FromUserId, p.ToUserId, p.Cents))
            .ToListAsync();

        return (BalanceCalculator.Pairs(billDebts.Select(x => x.Debt).ToList(), payments), billDebts);
    }

    private static SettleCard BuildCard(
        PairBalance pair,
        bool youOwe,
        string userId,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyList<(Debt Debt, int BillId)> billDebts)
    {
        var otherId = youOwe ? pair.CreditorId : pair.DebtorId;
        var otherName = NameOrSomeone(names, otherId);
        var billCount = CountBills(billDebts, userId, otherId);
        return new SettleCard(otherId, otherName, NameHelper.Initials(otherName), youOwe, pair.Cents, billCount);
    }

    private static int CountBills(IReadOnlyList<(Debt Debt, int BillId)> billDebts, string userId, string otherId)
    {
        var billIds = new HashSet<int>();
        foreach (var (debt, billId) in billDebts)
        {
            var involvesPair =
                (StringComparer.Ordinal.Equals(debt.CreditorId, userId) && StringComparer.Ordinal.Equals(debt.DebtorId, otherId)) ||
                (StringComparer.Ordinal.Equals(debt.CreditorId, otherId) && StringComparer.Ordinal.Equals(debt.DebtorId, userId));
            if (involvesPair)
            {
                billIds.Add(billId);
            }
        }

        return billIds.Count;
    }

    private static string NameOrSomeone(IReadOnlyDictionary<string, string> names, string userId)
        => names.TryGetValue(userId, out var name) ? name : "Someone";

    private static bool IsValidKey(string? key)
    {
        if (string.IsNullOrEmpty(key) || key.Length < 8 || key.Length > 64)
        {
            return false;
        }

        foreach (var ch in key)
        {
            if (!char.IsAsciiLetterOrDigit(ch) && ch != '-')
            {
                return false;
            }
        }

        return true;
    }
}
