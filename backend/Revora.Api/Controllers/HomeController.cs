using Microsoft.AspNetCore.Mvc;

namespace  Revora.Api.Controllers;

public class HomeControllers : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}

