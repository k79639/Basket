namespace Basket.Services;

public interface IGroceryListService
{
    Task<ListView> GetOpenListAsync(string userId);
    Task<DraftResult<int>> AddItemAsync(string userId, string? name, string? quantity, string? category);
    Task<DraftResult<bool>> UpdateItemAsync(string userId, int itemId, string? name, string? quantity, string? category);
    Task<DraftResult<bool>> DeleteItemAsync(string userId, int itemId);
    Task<DraftResult<bool>> SetCheckedAsync(string userId, int itemId, bool isChecked);
    Task<DraftResult<int>> FinishShoppingAsync(string userId);
}
