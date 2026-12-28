using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using Basket.Core;
using Basket.Services;
using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class DraftsController(
    IBillDraftService draftService,
    IHouseMemberService houseMemberService,
    ICurrentGroup currentGroup,
    TimeProvider timeProvider) : Controller
{
    [HttpGet("/Drafts/New")]
    public async Task<IActionResult> New()
    {
        if (currentGroup.GroupId is null)
        {
            return NotFound();
        }

        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var members = await houseMemberService.GetMembersAsync();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var model = new NewDraftVm
        {
            StoreName = string.Empty,
            PurchasedOn = today,
            MaxDate = today.AddDays(1),
            Members = members.Select(m => new NewDraftMemberVm
            {
                UserId = m.UserId,
                Name = m.Name,
                Initials = m.Initials,
                IsCurrentUser = m.UserId == userId,
                IsSelected = true
            }).ToList()
        };
        return View(model);
    }

    [HttpPost("/Drafts/New")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(NewDraftInput input)
    {
        if (currentGroup.GroupId is null)
        {
            return NotFound();
        }

        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var members = await houseMemberService.GetMembersAsync();
        var selected = (input.SelectedMemberIds ?? new List<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var result = await draftService.CreateDraftAsync(userId, input.StoreName ?? string.Empty, input.PurchasedOn, selected);
        if (result.Status == DraftStatus.Ok)
        {
            return RedirectToAction(nameof(Details), new { id = result.Value });
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var model = new NewDraftVm
        {
            StoreName = input.StoreName ?? string.Empty,
            PurchasedOn = input.PurchasedOn == default ? today : input.PurchasedOn,
            MaxDate = today.AddDays(1),
            ErrorMessage = result.Status == DraftStatus.Invalid ? result.Error : "Could not start the bill.",
            Members = members.Select(m => new NewDraftMemberVm
            {
                UserId = m.UserId,
                Name = m.Name,
                Initials = m.Initials,
                IsCurrentUser = m.UserId == userId,
                IsSelected = m.UserId == userId || selected.Contains(m.UserId)
            }).ToList()
        };
        return View(model);
    }

    [HttpGet("/Drafts/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.GetDraftAsync(userId, id);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status != DraftStatus.Ok || result.Value is null)
        {
            return NotFound();
        }

        return View(DraftPresenter.Build(result.Value));
    }

    [HttpPost("/Drafts/{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.DeleteDraftAsync(userId, id);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet("/Drafts/{id:int}/Items/New")]
    public async Task<IActionResult> NewItem(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        return View("ItemForm", new ItemFormVm
        {
            BillId = id,
            IsEdit = false,
            Quantity = "1",
            UnitsPerPack = "1",
            Notice = TempData["ItemNotice"] as string
        });
    }

    [HttpPost("/Drafts/{id:int}/Items/New")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewItem(int id, ItemFormInput input, string? submitAction)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        if (!ItemFormParser.TryParse(input.Name, input.Quantity, input.UnitsPerPack, input.Price, input.HasHst, out var item, out var errors))
        {
            return View("ItemForm", BuildItemFormVm(id, false, null, input, errors, null, isSplit: false));
        }

        var result = await draftService.AddItemAsync(userId, id, item!);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status == DraftStatus.Invalid)
        {
            return View("ItemForm", BuildItemFormVm(id, false, null, input, new Dictionary<string, string>(), result.Error, isSplit: false));
        }

        if (string.Equals(submitAction, "another", StringComparison.Ordinal))
        {
            TempData["ItemNotice"] = "Added " + item!.Name;
            return RedirectToAction(nameof(NewItem), new { id });
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("/Drafts/{id:int}/Items/{itemId:int}")]
    public async Task<IActionResult> EditItem(int id, int itemId)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        var existing = draft.Value.Items.FirstOrDefault(i => i.ItemId == itemId);
        if (existing is null)
        {
            return NotFound();
        }

        return View("ItemForm", new ItemFormVm
        {
            BillId = id,
            ItemId = itemId,
            IsEdit = true,
            Name = existing.Name,
            Quantity = existing.Quantity.ToString(CultureInfo.InvariantCulture),
            UnitsPerPack = existing.UnitsPerPack.ToString(CultureInfo.InvariantCulture),
            Price = MoneyFormat.Plain(existing.LineCents),
            HasHst = existing.HasHst,
            IsSplit = existing.IsSplit
        });
    }

    [HttpPost("/Drafts/{id:int}/Items/{itemId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditItem(int id, int itemId, ItemFormInput input)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        var existing = draft.Value.Items.FirstOrDefault(i => i.ItemId == itemId);
        if (existing is null)
        {
            return NotFound();
        }

        if (!ItemFormParser.TryParse(input.Name, input.Quantity, input.UnitsPerPack, input.Price, input.HasHst, out var item, out var errors))
        {
            return View("ItemForm", BuildItemFormVm(id, true, itemId, input, errors, null, existing.IsSplit));
        }

        var result = await draftService.UpdateItemAsync(userId, id, itemId, item!);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status == DraftStatus.Invalid)
        {
            return View("ItemForm", BuildItemFormVm(id, true, itemId, input, new Dictionary<string, string>(), result.Error, existing.IsSplit));
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("/Drafts/{id:int}/Items/{itemId:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteItem(int id, int itemId)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.DeleteItemAsync(userId, id, itemId);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("/Drafts/{id:int}/Split")]
    public async Task<IActionResult> Split(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        if (draft.Value.Items.Count == 0)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        var next = draft.Value.Items.FirstOrDefault(i => !i.IsSplit) ?? draft.Value.Items[0];
        return RedirectToAction(nameof(SplitItem), new { id, itemId = next.ItemId });
    }

    [HttpGet("/Drafts/{id:int}/Split/{itemId:int}")]
    public async Task<IActionResult> SplitItem(int id, int itemId, string? mode = null, string? style = null, string? error = null)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        var vm = SplitPresenter.Build(draft.Value, itemId, userId, mode, style, error);
        if (vm is null)
        {
            return NotFound();
        }

        return View("Split", vm);
    }

    [HttpPost("/Drafts/{id:int}/Split/{itemId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SplitItem(int id, int itemId, SplitFormInput input)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        var current = draft.Value.Items.FirstOrDefault(i => i.ItemId == itemId);
        if (current is null)
        {
            return NotFound();
        }

        DraftResult<bool> result;
        var mode = input.Mode ?? string.Empty;
        if (string.Equals(mode, "everyone", StringComparison.Ordinal))
        {
            result = await draftService.SetEvenSplitAsync(userId, id, itemId, draft.Value.Members.Select(m => m.UserId).ToList());
        }
        else if (string.Equals(mode, "one", StringComparison.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(input.SelectedUserId))
            {
                return SplitInvalid(draft.Value, itemId, userId, "one", "equal", "Pick who this item is for.");
            }

            result = await draftService.SetEvenSplitAsync(userId, id, itemId, new[] { input.SelectedUserId });
        }
        else if (string.Equals(mode, "some", StringComparison.Ordinal))
        {
            var totalUnits = current.Quantity * current.UnitsPerPack;
            var shareStyle = (input.ShareStyle ?? string.Empty).Trim().ToLowerInvariant();
            if (totalUnits == 1 || string.IsNullOrEmpty(shareStyle))
            {
                shareStyle = totalUnits == 1 ? "equal" : "units";
            }

            if (shareStyle == "equal")
            {
                var selected = (input.SelectedIds ?? new List<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToList();
                if (selected.Count == 0)
                {
                    return SplitInvalid(draft.Value, itemId, userId, "some", "equal", "Pick at least one person.");
                }

                result = await draftService.SetEvenSplitAsync(userId, id, itemId, selected);
            }
            else if (shareStyle == "units")
            {
                if (totalUnits <= 1)
                {
                    var selected = (input.SelectedIds ?? new List<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToList();
                    if (selected.Count == 0)
                    {
                        return SplitInvalid(draft.Value, itemId, userId, "some", "equal", "Pick at least one person.");
                    }

                    result = await draftService.SetEvenSplitAsync(userId, id, itemId, selected);
                }
                else
                {
                    var units = new Dictionary<string, int>(StringComparer.Ordinal);
                    foreach (var member in draft.Value.Members)
                    {
                        var value = 0;
                        if (input.Units is not null && input.Units.TryGetValue(member.UserId, out var raw))
                        {
                            value = raw;
                        }

                        units[member.UserId] = value;
                    }

                    result = await draftService.SetUnitSplitAsync(userId, id, itemId, units);
                }
            }
            else
            {
                return SplitInvalid(draft.Value, itemId, userId, "some", "equal", "Pick how to split this item.");
            }
        }
        else
        {
            return SplitInvalid(draft.Value, itemId, userId, mode, "equal", "Pick how to split this item.");
        }

        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status == DraftStatus.Invalid)
        {
            var style = string.Equals(mode, "some", StringComparison.Ordinal) ? (input.ShareStyle ?? "equal") : "equal";
            return SplitInvalid(draft.Value, itemId, userId, mode, style, result.Error ?? "Could not save the split.");
        }

        var next = draft.Value.Items.OrderBy(i => i.Position).FirstOrDefault(i => i.ItemId > itemId);
        if (next is not null)
        {
            return RedirectToAction(nameof(SplitItem), new { id, itemId = next.ItemId });
        }

        return RedirectToAction("Summary", new { id });
    }

    [HttpPost("/Drafts/{id:int}/Split/{itemId:int}/Preview")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SplitPreview(int id, int itemId, [FromBody] SplitPreviewRequest? request)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (request is null || request.Units is null)
        {
            return BadRequest();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return NotFound();
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        var preview = SplitPresenter.Preview(draft.Value, itemId, request, userId);
        if (preview is null)
        {
            return NotFound();
        }

        return Json(preview);
    }

    [HttpPost("/Drafts/{id:int}/SplitRest")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SplitRest(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.SplitRemainingEvenlyAsync(userId, id);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status == DraftStatus.Invalid)
        {
            TempData["SplitNotice"] = result.Error ?? "Could not split the rest.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var count = result.Value;
        TempData["SplitNotice"] = count == 0
            ? "No items were left to split"
            : count == 1 ? "1 item split evenly" : count.ToString(CultureInfo.InvariantCulture) + " items split evenly";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("/Drafts/{id:int}/Summary")]
    public async Task<IActionResult> Summary(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.GetDraftAsync(userId, id);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status != DraftStatus.Ok || result.Value is null)
        {
            return NotFound();
        }

        return SummaryView(result.Value);
    }

    [HttpPost("/Drafts/{id:int}/Summary/Receipt")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateReceipt(int id, string? subtotal, string? tax, string? total)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var draft = await draftService.GetDraftAsync(userId, id);
        if (draft.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (draft.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (draft.Status != DraftStatus.Ok || draft.Value is null)
        {
            return NotFound();
        }

        if (!ReceiptFormParser.TryParse(subtotal, tax, total, out var subtotalCents, out var taxCents, out var totalCents, out var errors))
        {
            ViewData["ReceiptErrors"] = errors;
            return SummaryView(draft.Value, subtotal, tax, total);
        }

        var result = await draftService.SetReceiptNumbersAsync(userId, id, subtotalCents, taxCents, totalCents);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status == DraftStatus.Invalid)
        {
            ViewData["SummaryError"] = result.Error ?? "Could not save the receipt numbers.";
            return SummaryView(draft.Value, subtotal, tax, total);
        }

        TempData["Notice"] = "Receipt numbers saved.";
        return RedirectToAction(nameof(Summary), new { id });
    }

    [HttpPost("/Drafts/{id:int}/Finalize")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finalize(int id, bool acceptMismatch = false)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.FinalizeAsync(userId, id, acceptMismatch);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status == DraftStatus.Invalid)
        {
            var draft = await draftService.GetDraftAsync(userId, id);
            if (draft.Status == DraftStatus.NotFound)
            {
                return NotFound();
            }

            if (draft.Status == DraftStatus.Locked)
            {
                return RedirectToAction("Details", "Bills", new { id });
            }

            if (draft.Status != DraftStatus.Ok || draft.Value is null)
            {
                return NotFound();
            }

            ViewData["SummaryError"] = result.Error ?? "Could not finalize the bill.";
            ViewData["AcceptMismatch"] = acceptMismatch;
            return SummaryView(draft.Value);
        }

        TempData["Notice"] = "Bill finalized. Everyone on it can see it now.";
        return RedirectToAction("Details", "Bills", new { id });
    }

    private IActionResult SummaryView(DraftBill bill, string? subtotalInput = null, string? taxInput = null, string? totalInput = null)
    {
        ViewData["HstPercentText"] = bill.HstPercent.ToString("0.##", CultureInfo.InvariantCulture);
        return View("Summary", SummaryPresenter.Build(bill, subtotalInput, taxInput, totalInput));
    }

    private IActionResult SplitInvalid(DraftBill bill, int itemId, string userId, string mode, string shareStyle, string error)
    {
        var vm = SplitPresenter.Build(bill, itemId, userId, mode, shareStyle, error);
        if (vm is null)
        {
            return NotFound();
        }

        Response.StatusCode = StatusCodes.Status200OK;
        return View("Split", vm);
    }

    private static ItemFormVm BuildItemFormVm(int billId, bool isEdit, int? itemId, ItemFormInput input, Dictionary<string, string> errors, string? topError, bool isSplit)
    {
        return new ItemFormVm
        {
            BillId = billId,
            ItemId = itemId,
            IsEdit = isEdit,
            Name = input.Name ?? string.Empty,
            Quantity = input.Quantity ?? string.Empty,
            UnitsPerPack = input.UnitsPerPack ?? string.Empty,
            Price = input.Price ?? string.Empty,
            HasHst = input.HasHst,
            IsSplit = isSplit,
            TopError = topError,
            Errors = errors
        };
    }

    private string? CurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}

public sealed class NewDraftVm
{
    public string StoreName { get; set; } = string.Empty;
    public DateOnly PurchasedOn { get; set; }
    public DateOnly MaxDate { get; set; }
    public string? ErrorMessage { get; set; }
    public IReadOnlyList<NewDraftMemberVm> Members { get; set; } = Array.Empty<NewDraftMemberVm>();
}

public sealed class NewDraftMemberVm
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public bool IsCurrentUser { get; set; }
    public bool IsSelected { get; set; }
}

public sealed class NewDraftInput
{
    [Required]
    [MaxLength(100)]
    public string? StoreName { get; set; }

    public DateOnly PurchasedOn { get; set; }

    public List<string>? SelectedMemberIds { get; set; }
}

public sealed class ItemFormInput
{
    public string? Name { get; set; }
    public string? Quantity { get; set; }
    public string? UnitsPerPack { get; set; }
    public string? Price { get; set; }
    public bool HasHst { get; set; }
}

public sealed class ItemFormVm
{
    public int BillId { get; set; }
    public int? ItemId { get; set; }
    public bool IsEdit { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Quantity { get; set; } = string.Empty;
    public string UnitsPerPack { get; set; } = string.Empty;
    public string Price { get; set; } = string.Empty;
    public bool HasHst { get; set; }
    public bool IsSplit { get; set; }
    public string? TopError { get; set; }
    public string? Notice { get; set; }
    public Dictionary<string, string> Errors { get; set; } = new();

    public string Title => IsEdit ? "Edit item" : "Add item";
    public string FormAction => IsEdit ? "EditItem" : "NewItem";
}

public sealed class SplitFormInput
{
    public string? Mode { get; set; }
    public string? ShareStyle { get; set; }
    public string? SelectedUserId { get; set; }
    public List<string>? SelectedIds { get; set; }
    public Dictionary<string, int>? Units { get; set; }
}
