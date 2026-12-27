using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using MunPath.Data;
using MunPath.Models.Evaluation;

namespace MunPath.Controllers;

[Authorize]
public sealed class EvaluationController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public EvaluationController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public IActionResult Index()
    {
        ViewData["ActiveDashboardNav"] = "evaluate";
        return View();
    }

    [HttpGet]
    public IActionResult Form(string type)
    {
        var instrument = EvaluationInstrument.Find(type);
        if (instrument is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "evaluate";
        return View(new EvaluationFormViewModel
        {
            RespondentType = instrument.Type,
            Sections = instrument.Sections,
            Ratings = Enumerable.Repeat<int?>(null, instrument.QuestionCount).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(EvaluationFormViewModel form)
    {
        var instrument = EvaluationInstrument.Find(form.RespondentType);
        if (instrument is null) return BadRequest("Choose a valid evaluation form.");

        form.Name = form.Name?.Trim() ?? "";
        form.Position = form.Position?.Trim() ?? "";
        form.Sections = instrument.Sections;

        if (form.Ratings.Count != instrument.QuestionCount)
        {
            ModelState.AddModelError(nameof(form.Ratings), "Please answer every evaluation indicator.");
        }
        else
        {
            for (var i = 0; i < form.Ratings.Count; i++)
            {
                if (form.Ratings[i] is not (>= 1 and <= 4))
                {
                    ModelState.AddModelError($"Ratings[{i}]", "Choose a rating from 1 to 4 for this indicator.");
                }
            }
        }

        if (instrument.Type == "it-professional" &&
            form.OverallRecommendation is not ("Acceptable" or "Acceptable with revisions" or "Requires major improvement"))
        {
            ModelState.AddModelError(nameof(form.OverallRecommendation), "Choose an overall assessment.");
        }

        if (!ModelState.IsValid)
        {
            ViewData["ActiveDashboardNav"] = "evaluate";
            return View("Form", form);
        }

        var evaluation = new SystemEvaluationModel
        {
            RespondentType = instrument.Type,
            RespondentName = form.Name,
            Position = form.Position,
            EvaluationDate = DateOnly.FromDateTime(form.EvaluationDate!.Value),
            RatingsJson = JsonSerializer.Serialize(form.Ratings),
            Comments = string.IsNullOrWhiteSpace(form.Comments) ? null : form.Comments.Trim(),
            ActionTaken = string.IsNullOrWhiteSpace(form.ActionTaken) ? null : form.ActionTaken.Trim(),
            OverallRecommendation = form.OverallRecommendation,
            SubmittedAtUtc = DateTimeOffset.UtcNow
        };

        _dbContext.SystemEvaluations.Add(evaluation);
        await _dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Saved));
    }

    [HttpGet]
    public IActionResult Saved()
    {
        ViewData["ActiveDashboardNav"] = "evaluate";
        return View();
    }
}
