using System.Diagnostics;
using System.Security.Claims;
using Basket.Models;
using Basket.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class HomeController(IBillService billService, IBillDraftService billDraftService, ICurrentGroup currentGroup) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var since = DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(-3);
        var bills = await billService.GetMemberBillsAsync(userId, since);
        var drafts = await billDraftService.ListDraftsAsync(userId);
        var model = new MoneyTabPageVm(
            currentGroup.GroupId.HasValue,
            drafts.Select(d => DraftPresenter.BuildCard(d.BillId, d.StoreName, d.PurchasedOn, d.ItemCount)).ToList(),
            BillPresenter.BuildMoneyTab(bills));
        return View(model);
    }

    public IActionResult List()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
