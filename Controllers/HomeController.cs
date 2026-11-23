using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MunPath.Models;

namespace MunPath.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet("/DiscoverLocalColleges")]
    public IActionResult DiscoverLocalColleges()
    {
        return View();
    }

    [HttpGet("/CollegePrograms")]
    public IActionResult CollegePrograms()
    {
        return View();
    }

    [HttpGet("/RecommendedPrograms")]
    public IActionResult RecommendedPrograms()
    {
        return View();
    }

    [HttpGet("/Home/StatusCode")]
    public IActionResult StatusPage(int statusCode)
    {
        ViewData["StatusCode"] = statusCode;
        (ViewData["StatusTitle"], ViewData["StatusMessage"]) = statusCode switch
        {
            400 => ("That request didn't look right", "Check the information and try again."),
            401 => ("Please sign in", "You need to sign in before you can view this page."),
            403 => ("This page is off your path", "You don't have permission to access this page."),
            404 => ("We couldn't find that page", "The page may have moved, or the address may be incorrect."),
            405 => ("That action isn't available", "This page does not accept that type of request."),
            408 => ("That took too long", "The request timed out. Please try again."),
            413 => ("That request is too large", "Please reduce the amount of information and try again."),
            429 => ("Let's take a short pause", "Too many requests came in at once. Please wait a moment and try again."),
            >= 500 => ("We hit a bump in the road", "MunPath couldn't complete that request. Please try again in a moment."),
            _ => ("We couldn't complete that request", "Please check the address and try again.")
        };

        return View("StatusCode");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["StatusCode"] = StatusCodes.Status500InternalServerError;
        ViewData["StatusTitle"] = "We hit a bump in the road";
        ViewData["StatusMessage"] = "MunPath couldn't complete that request. Please try again in a moment.";
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View("StatusCode");
    }
}