using Microsoft.AspNetCore.Mvc;
using PigMessenger.Models;
using System.Diagnostics;

namespace PigMessenger.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        [HttpGet]
        public IActionResult Index()
        {
            return View("InsertUserName");
        }

        
    }
}
