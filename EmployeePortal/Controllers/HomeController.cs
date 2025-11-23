using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace EmployeePortal.Controllers
{
    public class HomeController : Controller
    {
        // Public landing page - no authorization required
        public IActionResult Index()
        {
            return View();
        }

        // Protected dashboard - requires authentication
        [Authorize]
        public IActionResult Dashboard()
        {
            // Determine user role for conditional UI rendering
            ViewData["UserRole"] = User.IsInRole("Admin") ? "Admin" :
                                   User.IsInRole("HR") ? "HR" : "Employee";
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // Error handling action
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}
