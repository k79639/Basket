using System.Security.Claims;
using Basket.Core;
using Basket.Services;
using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class SettleUpController(ISettleService settleService) : Controller
{
    [HttpGet("/SettleUp")]
    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var overview = await settleService.GetOverviewAsync(userId);
        var vm = SettlePresenter.Build(overview);
        var keys = vm.Cards.Where(c => !c.YouOwe)
            .ToDictionary(c => c.OtherUserId, _ => Guid.NewGuid().ToString("N"), StringComparer.Ordinal);

        ViewData["Keys"] = keys;
        return View(vm);
    }

    [HttpPost("/SettleUp/Receive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(string? fromUserId, string? amount, string? key)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        if (string.IsNullOrWhiteSpace(fromUserId) || string.IsNullOrWhiteSpace(key))
        {
            TempData["Error"] = "Could not record that payment.";
            return RedirectToAction(nameof(Index));
        }

        if (!MoneyParser.TryParseCents(amount, out var cents))
        {
            TempData["Error"] = "Type an amount like 12.50.";
            return RedirectToAction(nameof(Index));
        }

        var result = await settleService.RecordPaymentAsync(userId, fromUserId, cents, key);
        if (result.Status == DraftStatus.Ok)
        {
            TempData["Notice"] = "Payment recorded.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = result.Error ?? "Could not record that payment.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/SettleUp/Undo/{paymentId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Undo(int paymentId)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await settleService.UndoPaymentAsync(userId, paymentId);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Ok)
        {
            TempData["Notice"] = "Payment undone.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = result.Error ?? "Could not undo that payment.";
        return RedirectToAction(nameof(Index));
    }

    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
}
