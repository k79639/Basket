using System.Security.Claims;
using Basket.Core;
using Basket.Services;
using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class ListController(IGroceryListService groceryListService, ICurrentGroup currentGroup) : Controller
{
    [HttpGet("/List")]
    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var view = await groceryListService.GetOpenListAsync(userId);
        var notice = TempData["ListNotice"] as string;
        var vm = ListPresenter.Build(view, currentGroup.GroupId.HasValue, notice);
        return View(vm);
    }

    [HttpGet("/List/New")]
    public IActionResult New()
    {
        if (CurrentUserId() is null)
        {
            return Challenge();
        }

        if (currentGroup.GroupId is null)
        {
            return NotFound();
        }

        var notice = TempData["ListNotice"] as string;
        return View("ItemForm", ListPresenter.NewForm(string.Empty, string.Empty, string.Empty, notice: notice));
    }

    [HttpPost("/List/New")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(string? name, string? quantity, string? category, string? submitAction)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (currentGroup.GroupId is null)
        {
            return NotFound();
        }

        if (!ListItemValidator.TryNormalize(name, quantity, category, out var item, out var errors))
        {
            return View("ItemForm", ListPresenter.NewForm(name ?? string.Empty, quantity ?? string.Empty, category ?? string.Empty, errors));
        }

        var result = await groceryListService.AddItemAsync(userId, name, quantity, category);
        if (result.Status == DraftStatus.Invalid)
        {
            return View("ItemForm", ListPresenter.NewForm(name ?? string.Empty, quantity ?? string.Empty, category ?? string.Empty, topError: result.Error));
        }

        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        TempData["ListNotice"] = "Added " + item!.Name;
        if (string.Equals(submitAction, "another", StringComparison.Ordinal))
        {
            return RedirectToAction(nameof(New));
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/List/Items/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var view = await groceryListService.GetOpenListAsync(userId);
        var form = ListPresenter.EditForm(view, id);
        if (form is null)
        {
            return NotFound();
        }

        return View("ItemForm", form);
    }

    [HttpPost("/List/Items/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string? name, string? quantity, string? category)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (!ListItemValidator.TryNormalize(name, quantity, category, out _, out var errors))
        {
            return View("ItemForm", new ListFormVm(id, true, name ?? string.Empty, quantity ?? string.Empty, category ?? string.Empty, ListPresenter.CategoryOptions(), errors, null, null));
        }

        var result = await groceryListService.UpdateItemAsync(userId, id, name, quantity, category);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Invalid)
        {
            return View("ItemForm", new ListFormVm(id, true, name ?? string.Empty, quantity ?? string.Empty, category ?? string.Empty, ListPresenter.CategoryOptions(), new Dictionary<string, string>(StringComparer.Ordinal), result.Error, null));
        }

        TempData["ListNotice"] = "Saved";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/List/Items/{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await groceryListService.DeleteItemAsync(userId, id);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Invalid)
        {
            TempData["ListNotice"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        TempData["ListNotice"] = "Item removed";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/List/Shop")]
    public async Task<IActionResult> Shop()
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (currentGroup.GroupId is null)
        {
            return NotFound();
        }

        var view = await groceryListService.GetOpenListAsync(userId);
        var vm = ShopPresenter.Build(view, userId);
        ViewData["ShopError"] = TempData["ShopError"] as string;
        return View(vm);
    }

    [HttpPost("/List/Items/{id:int}/Check")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Check(int id, bool isChecked)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await groceryListService.SetCheckedAsync(userId, id, isChecked);
        var fetch = string.Equals(Request.Headers["X-Requested-With"], "fetch", StringComparison.Ordinal);

        if (result.Status == DraftStatus.Ok)
        {
            return fetch ? NoContent() : RedirectToAction(nameof(Shop));
        }

        if (result.Status == DraftStatus.NotFound)
        {
            if (fetch)
            {
                return NotFound();
            }

            TempData["ShopError"] = "The list changed. Please check it again.";
            return RedirectToAction(nameof(Shop));
        }

        if (fetch)
        {
            return BadRequest();
        }

        TempData["ShopError"] = result.Error;
        return RedirectToAction(nameof(Shop));
    }

    [HttpPost("/List/Finish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish()
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await groceryListService.FinishShoppingAsync(userId);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Invalid)
        {
            TempData["ShopError"] = result.Error;
            return RedirectToAction(nameof(Shop));
        }

        var moved = result.Value;
        TempData["ListNotice"] = moved switch
        {
            0 => "Shopping finished.",
            1 => "Shopping finished. 1 item moved to the next list.",
            _ => "Shopping finished. " + moved.ToString(System.Globalization.CultureInfo.InvariantCulture) + " items moved to the next list."
        };
        return RedirectToAction(nameof(Index));
    }

    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
