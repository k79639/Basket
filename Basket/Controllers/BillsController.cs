using System.Security.Claims;
using Basket.Services;
using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class BillsController(IBillService billService) : Controller
{
    [HttpGet("/Bills/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var bill = await billService.GetMemberBillAsync(id, userId);
        if (bill is null)
        {
            return NotFound();
        }

        var model = BillPresenter.BuildDetail(bill);
        return View(model);
    }
}
