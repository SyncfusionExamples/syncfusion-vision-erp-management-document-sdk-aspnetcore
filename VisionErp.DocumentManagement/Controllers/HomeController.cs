using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VisionErp.DocumentManagement.Models;
using VisionErp.DocumentManagement.Services;

namespace VisionErp.DocumentManagement.Controllers;

public class HomeController : Controller
{
    private readonly IPurchaseOrderRepository _orders;

    public HomeController(IPurchaseOrderRepository orders) => _orders = orders;

    public IActionResult Index() => View(_orders.GetDefault());

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
