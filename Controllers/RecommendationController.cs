using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MunPath.DTOs.Recommendation;
using MunPath.Services.Recommendation;

namespace MunPath.Controllers;

[Authorize]
public class RecommendationController : Controller
{
    private readonly RecommendationService _recommender;

    public RecommendationController(RecommendationService recommender)
    {
        _recommender = recommender;
    }

    [HttpGet("/Recommendation")]
    public IActionResult Index()
    {
        return View(new RecommendationRequestDto());
    }

    [HttpPost("/Recommendation")]
    [ValidateAntiForgeryToken]
    public IActionResult Index(RecommendationRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var recommendations = _recommender.Recommend(request.ToStudentInput());
        return View("Results", recommendations);
    }
}