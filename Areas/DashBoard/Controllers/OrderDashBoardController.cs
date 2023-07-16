using Microsoft.AspNetCore.Mvc;

namespace YallaBaity.Areas.DashBoard.Controllers
{
    [Area("DashBoard")]
    public class OrderDashBoardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
