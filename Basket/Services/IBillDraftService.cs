namespace Basket.Services;

public interface IBillDraftService
{
    Task<DraftResult<int>> CreateDraftAsync(string payerUserId, string storeName, DateOnly purchasedOn, IReadOnlyList<string> memberUserIds);
    Task<DraftResult<DraftBill>> GetDraftAsync(string payerUserId, int billId);
    Task<IReadOnlyList<(int BillId, string StoreName, DateOnly PurchasedOn, int ItemCount)>> ListDraftsAsync(string payerUserId);
    Task<DraftResult<int>> AddItemAsync(string payerUserId, int billId, NewItem item);
    Task<DraftResult<bool>> UpdateItemAsync(string payerUserId, int billId, int itemId, NewItem item);
    Task<DraftResult<bool>> DeleteItemAsync(string payerUserId, int billId, int itemId);
    Task<DraftResult<bool>> DeleteDraftAsync(string payerUserId, int billId);
    Task<DraftResult<bool>> SetEvenSplitAsync(string payerUserId, int billId, int itemId, IReadOnlyList<string> userIds);
    Task<DraftResult<bool>> SetUnitSplitAsync(string payerUserId, int billId, int itemId, IReadOnlyDictionary<string, int> unitsByUser);
    Task<DraftResult<bool>> ClearSplitAsync(string payerUserId, int billId, int itemId);
    Task<DraftResult<int>> SplitRemainingEvenlyAsync(string payerUserId, int billId);
    Task<DraftResult<bool>> SetReceiptNumbersAsync(string payerUserId, int billId, int? subtotalCents, int? taxCents, int? totalCents);
    Task<DraftResult<DraftBill>> FinalizeAsync(string payerUserId, int billId, bool acceptMismatch);
}
