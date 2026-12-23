using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using Microsoft.AspNetCore.Mvc;
using MunPath.Models;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _dbContext;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext dbContext)
    {
        _logger = logger;
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewBag.SchoolOptions = await _dbContext.Schools
            .AsNoTracking()
            .Where(school => school.IsActive)
            .OrderBy(school => school.Name == "Other School (Outside Muntinlupa City)")
            .ThenBy(school => school.Name)
            .Select(school => school.Name)
            .ToListAsync();

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet("/About")]
    public IActionResult About()
    {
        return View();
    }

    [HttpGet("/DiscoverLocalColleges")]
    public IActionResult DiscoverLocalColleges()
    {
        ViewData["ActiveCatalogPage"] = "colleges";
        return View(PublicCollegeCatalog.GetColleges());
    }

    [HttpGet("/CollegePrograms")]
    public IActionResult CollegePrograms()
    {
        ViewData["ActiveCatalogPage"] = "programs";
        return View(PublicCollegeCatalog.GetPrograms());
    }

    [HttpGet("/RecommendedPrograms")]
    public IActionResult RecommendedPrograms([FromServices] RecommendationService recommender)
    {
        ViewData["ActiveCatalogPage"] = "recommended";
        var sampleInput = new StudentInput
        {
            SHSStrand = "STEM",
            ScoreMath = 2,
            ScoreScience = 2,
            ScoreEnglish = 1,
            ScoreFilipino = 1,
            ScoreSocialSci = 1,
            ScoreHardware = 2,
            ScoreSoftware = 2,
            IntHandsOn = 3,
            IntResearch = 4,
            IntCreative = 3,
            IntHelping = 2,
            IntBusiness = 2,
            IntOrganized = 3,
            IntLaw = 1,
            IntCivic = 1,
            IntTech = 5,
            IntMind = 3,
            SkillProblemSolving = 4,
            SkillCommunication = 3,
            SkillCreativity = 3,
            SkillLeadership = 2,
            SkillNumeracy = 4,
            SkillCaring = 2,
            ScoreAccounting = 0
        };

        // RIASEC axes for the radar chart shown on the sample page (display only).
        // Each RIASEC area is carried by the sample interest that describes it.
        ViewData["SampleProfileAxes"] = new (string Label, double Value)[]
        {
            ("Realistic", sampleInput.IntHandsOn),
            ("Investigative", sampleInput.IntResearch),
            ("Artistic", sampleInput.IntCreative),
            ("Social", sampleInput.IntHelping),
            ("Enterprising", sampleInput.IntBusiness),
            ("Conventional", sampleInput.IntOrganized)
        };

        var recommendations = recommender.Recommend(sampleInput, top: 3);
        return View(PublicCollegeCatalog.GetRecommendations(recommendations));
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
