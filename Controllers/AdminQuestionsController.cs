using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Models.Admin;
using MunPath.Services.Admin;

namespace MunPath.Controllers;

/// <summary>
/// The assessment question bank. Saving a change to an active question creates a
/// new version and retires the previous one, so the question context behind every
/// saved assessment stays intact. Weights and answer values are model inputs and are
/// displayed read-only.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class AdminQuestionsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AdminActivityLogger _log;

    public AdminQuestionsController(ApplicationDbContext db, AdminActivityLogger log)
    {
        _db = db;
        _log = log;
    }

    [HttpGet("/Admin/Questions")]
    public async Task<IActionResult> Index(string? section, string? q, bool archived = false, CancellationToken cancellationToken = default)
    {
        ViewData["ActiveDashboardNav"] = "admin-questions";
        ViewData["Title"] = "Assessment questions";

        var query = _db.AssessmentQuestions.AsNoTracking().Include(question => question.Options).AsQueryable();
        query = archived
            ? query.Where(question => question.IsArchived)
            : query.Where(question => !question.IsArchived);
        if (!string.IsNullOrWhiteSpace(section)) query = query.Where(question => question.Section == section);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(question => question.Prompt.Contains(term) || question.Category.Contains(term));
        }

        var questions = await query
            .OrderBy(question => question.Section)
            .ThenBy(question => question.Category)
            .ThenBy(question => question.OrderIndex)
            .ThenByDescending(question => question.Version)
            .ToListAsync(cancellationToken);

        var groups = questions
            .GroupBy(question => question.Section)
            .Select(group => new AdminQuestionGroup(group.Key, group.Take(10).ToList()))
            .ToList();

        return View(new AdminQuestionsPageModel(groups, section, q, archived, questions.Count));
    }

    [HttpGet("/Admin/Questions/Create")]
    public IActionResult Create(string? section)
    {
        ViewData["ActiveDashboardNav"] = "admin-questions";
        ViewData["Title"] = "Add assessment question";
        return View("Form", new AdminQuestionForm
        {
            Section = AssessmentQuestionModel.Sections.Contains(section ?? string.Empty)
                ? section!
                : AssessmentQuestionModel.Academic,
            Options =
            [
                new AdminQuestionOptionForm { Label = string.Empty },
                new AdminQuestionOptionForm { Label = string.Empty }
            ]
        });
    }

    [HttpPost("/Admin/Questions/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminQuestionForm form, CancellationToken cancellationToken)
    {
        ViewData["ActiveDashboardNav"] = "admin-questions";
        ViewData["Title"] = "Add assessment question";
        Validate(form);

        if (!ModelState.IsValid) return View("Form", form);

        var key = "Q-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        var question = new AssessmentQuestionModel
        {
            QuestionKey = key,
            Version = 1,
            Section = form.Section,
            Category = form.Category.Trim(),
            Prompt = form.Prompt.Trim(),
            Instructions = string.IsNullOrWhiteSpace(form.Instructions) ? null : form.Instructions.Trim(),
            OrderIndex = form.OrderIndex,
            Weight = 1,
            MaxScore = form.MaxScore,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedByUserId = CurrentUserId()
        };
        ApplyOptions(question, form);
        _db.AssessmentQuestions.Add(question);
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Question, "Question created",
            $"{form.Section} question \"{Truncate(question.Prompt, 120)}\" was added (version 1).",
            "AssessmentQuestion", question.Id.ToString(), cancellationToken: cancellationToken);

        TempData["AdminQuestionSuccess"] = "The question was saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Admin/Questions/{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var question = await _db.AssessmentQuestions.AsNoTracking()
            .Include(item => item.Options)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (question is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-questions";
        ViewData["Title"] = "Edit assessment question";
        return View("Form", new AdminQuestionForm
        {
            Id = question.Id,
            QuestionKey = question.QuestionKey,
            Version = question.Version,
            Section = question.Section,
            Category = question.Category,
            Prompt = question.Prompt,
            Instructions = question.Instructions,
            OrderIndex = question.OrderIndex,
            MaxScore = question.MaxScore,
            Options = question.Options
                .OrderBy(option => option.OrderIndex)
                .Select(option => new AdminQuestionOptionForm
                {
                    Label = option.Label,
                    Value = option.Value,
                    IsCorrect = option.IsCorrect
                }).ToList()
        });
    }

    [HttpPost("/Admin/Questions/{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminQuestionForm form, CancellationToken cancellationToken)
    {
        ViewData["ActiveDashboardNav"] = "admin-questions";
        ViewData["Title"] = "Edit assessment question";
        Validate(form);

        var current = await _db.AssessmentQuestions
            .Include(item => item.Options)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (current is null) return NotFound();
        if (!ModelState.IsValid) return View("Form", form);

        var nextVersion = 1 + await _db.AssessmentQuestions
            .Where(item => item.QuestionKey == current.QuestionKey)
            .MaxAsync(item => item.Version, cancellationToken);

        var replacement = new AssessmentQuestionModel
        {
            QuestionKey = current.QuestionKey,
            Version = nextVersion,
            Section = form.Section,
            Category = form.Category.Trim(),
            Prompt = form.Prompt.Trim(),
            Instructions = string.IsNullOrWhiteSpace(form.Instructions) ? null : form.Instructions.Trim(),
            OrderIndex = form.OrderIndex,
            Weight = current.Weight,
            MaxScore = form.MaxScore,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            UpdatedByUserId = CurrentUserId()
        };
        ApplyOptions(replacement, form);

        current.IsActive = false;
        current.SupersededAtUtc = DateTime.UtcNow;
        _db.AssessmentQuestions.Add(replacement);
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Question, "Question version created",
            $"{form.Section} question \"{Truncate(replacement.Prompt, 120)}\" saved as version {nextVersion}; version {current.Version} was retired.",
            "AssessmentQuestion", replacement.Id.ToString(), cancellationToken: cancellationToken);

        TempData["AdminQuestionSuccess"] = $"Saved as version {nextVersion}. Earlier versions remain available.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Admin/Questions/{id:int}/Preview")]
    public async Task<IActionResult> Preview(int id, CancellationToken cancellationToken)
    {
        var question = await _db.AssessmentQuestions.AsNoTracking()
            .Include(item => item.Options)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (question is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-questions";
        ViewData["Title"] = "Question preview";
        return View(question);
    }

    [HttpPost("/Admin/Questions/{id:int}/Archive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        var question = await _db.AssessmentQuestions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (question is null) return NotFound();

        question.IsArchived = true;
        question.IsActive = false;
        question.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Question, "Question archived",
            $"{question.Section} question \"{Truncate(question.Prompt, 120)}\" (version {question.Version}) was archived.",
            "AssessmentQuestion", question.Id.ToString(), cancellationToken: cancellationToken);

        TempData["AdminQuestionSuccess"] = "The question was archived. Saved assessment records are unchanged.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Admin/Questions/{id:int}/Restore")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
    {
        var question = await _db.AssessmentQuestions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (question is null) return NotFound();

        question.IsArchived = false;
        await _db.SaveChangesAsync(cancellationToken);

        await _log.LogAsync(AdminActivityLogModel.Question, "Question restored",
            $"{question.Section} question \"{Truncate(question.Prompt, 120)}\" was restored from the archive.",
            "AssessmentQuestion", question.Id.ToString(), cancellationToken: cancellationToken);

        TempData["AdminQuestionSuccess"] = "The question was restored.";
        return RedirectToAction(nameof(Index), new { archived = true });
    }

    private void Validate(AdminQuestionForm form)
    {
        form.Prompt = form.Prompt?.Trim() ?? string.Empty;
        form.Category = form.Category?.Trim() ?? string.Empty;
        form.Options ??= [];

        if (!AssessmentQuestionModel.Sections.Contains(form.Section))
        {
            ModelState.AddModelError(nameof(form.Section), "Choose a supported assessment section.");
        }

        if (form.MaxScore is < 0 or > 2)
        {
            ModelState.AddModelError(nameof(form.MaxScore), "The maximum score must stay between 0 and 2 to match the model input.");
        }

        var usable = form.Options.Where(option => !string.IsNullOrWhiteSpace(option.Label)).ToList();
        if (usable.Count < 2)
        {
            ModelState.AddModelError(nameof(form.Options), "Add at least two answer choices.");
        }

        var requiresCorrectAnswer = form.Section is AssessmentQuestionModel.Academic or AssessmentQuestionModel.Situational;
        if (requiresCorrectAnswer && usable.Count(option => option.IsCorrect) != 1)
        {
            ModelState.AddModelError(nameof(form.Options), "Mark exactly one correct answer for this section.");
        }

        for (var index = 0; index < usable.Count; index++)
        {
            if (index > 0 && usable[index].Value < usable[index - 1].Value)
            {
                // Values are scoring inputs; they must not be reordered silently.
                ModelState.AddModelError(nameof(form.Options), "Answer values must not decrease down the list.");
                break;
            }
        }
    }

    private void ApplyOptions(AssessmentQuestionModel question, AdminQuestionForm form)
    {
        var usable = form.Options.Where(option => !string.IsNullOrWhiteSpace(option.Label)).ToList();
        question.Options = usable.Select((option, index) => new AssessmentQuestionOptionModel
        {
            Label = option.Label.Trim(),
            Value = option.Value,
            IsCorrect = option.IsCorrect && form.Section is AssessmentQuestionModel.Academic or AssessmentQuestionModel.Situational,
            OrderIndex = index
        }).ToList();
    }

    private int? CurrentUserId() =>
        int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    private static string Truncate(string value, int length) =>
        value.Length <= length ? value : value[..length] + "…";
}

public sealed class AdminQuestionOptionForm
{
    [StringLength(300)]
    public string Label { get; set; } = string.Empty;

    public int Value { get; set; }

    public bool IsCorrect { get; set; }
}

public sealed class AdminQuestionForm
{
    public int Id { get; set; }
    public string QuestionKey { get; set; } = string.Empty;
    public int Version { get; set; }

    [Required(ErrorMessage = "Choose an assessment section.")]
    public string Section { get; set; } = AssessmentQuestionModel.Academic;

    [Required(ErrorMessage = "Enter a category.")]
    [StringLength(80)]
    public string Category { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the question text.")]
    [StringLength(600)]
    public string Prompt { get; set; } = string.Empty;

    [StringLength(600)]
    public string? Instructions { get; set; }

    [Range(0, 1000, ErrorMessage = "Enter an order between 0 and 1000.")]
    public int OrderIndex { get; set; }

    [Range(0, 2, ErrorMessage = "The model accepts a maximum score of 0 to 2.")]
    public int MaxScore { get; set; } = 2;

    public List<AdminQuestionOptionForm> Options { get; set; } = [];
}

public sealed record AdminQuestionGroup(string Section, IReadOnlyList<AssessmentQuestionModel> Questions);

public sealed record AdminQuestionsPageModel(
    IReadOnlyList<AdminQuestionGroup> Groups, string? Section, string? Query, bool Archived, int Total);
