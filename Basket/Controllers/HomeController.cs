using System.Diagnostics;
using System.Security.Claims;
using Basket.Models;
using Basket.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class HomeController(IBillService billService) : Controller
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
        var model = BillPresenter.BuildMoneyTab(bills);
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
