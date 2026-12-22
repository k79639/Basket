using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class SettleUpController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
