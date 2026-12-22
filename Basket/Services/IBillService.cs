namespace Basket.Services;

public interface IBillService
{
    Task<IReadOnlyList<BillListItem>> GetMemberBillsAsync(string userId, DateOnly since);

    Task<BillDetail?> GetMemberBillAsync(int billId, string userId);
}
