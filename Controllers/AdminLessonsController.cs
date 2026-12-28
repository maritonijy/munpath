using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MunPath.Data;
using MunPath.Services.Recommendation;
using MunPath.Services.Roadmaps;

namespace MunPath.Controllers;

/// <summary>
/// Curriculum overview for the roadmaps. Lesson content ships with the application
/// as validated curriculum, so this page reports what exists, how students progress
/// through it, and renders each lesson exactly as a student sees it.
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class AdminLessonsController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminLessonsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("/Admin/Lessons")]
    public async Task<IActionResult> Index(string? program, CancellationToken cancellationToken)
    {
        ViewData["ActiveDashboardNav"] = "admin-lessons";
        ViewData["Title"] = "Roadmap & lesson management";

        var programs = ProgramDisplayCatalog.GetAll()
            .Select(entry => ProgramRoadmapCatalog.Get(entry.Key))
            .Where(roadmap => roadmap is not null)
            .Cast<ProgramRoadmap>()
            .OrderBy(roadmap => roadmap.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var selected = string.IsNullOrWhiteSpace(program)
            ? programs.FirstOrDefault()
            : programs.FirstOrDefault(roadmap =>
                string.Equals(roadmap.Code, program, StringComparison.OrdinalIgnoreCase));

        var progress = await _db.StudentRoadmapProgress.AsNoTracking()
            .GroupBy(item => new { item.ProgramCode, item.LessonId })
            .Select(group => new { group.Key.ProgramCode, group.Key.LessonId, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var audiences = await _db.StudentProgramMatches.AsNoTracking()
            .GroupBy(match => match.ProgramCode)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var rows = programs.Select(roadmap => new AdminProgramRoadmapRow(
            roadmap.Code,
            roadmap.Title,
            roadmap.Duration,
            roadmap.Lessons.Count,
            roadmap.Lessons.Sum(lesson => lesson.Units),
            audiences.Where(entry => string.Equals(entry.Key, roadmap.Code, StringComparison.OrdinalIgnoreCase))
                .Sum(entry => entry.Count),
            roadmap.Lessons.Select(lesson => new AdminLessonRow(
                lesson.Id,
                lesson.Title,
                lesson.Units,
                lesson.Quiz.Count,
                progress.Where(entry =>
                        string.Equals(entry.ProgramCode, roadmap.Code, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(entry.LessonId, lesson.Id, StringComparison.OrdinalIgnoreCase))
                    .Sum(entry => entry.Count),
                audiences.Where(entry => string.Equals(entry.Key, roadmap.Code, StringComparison.OrdinalIgnoreCase))
                    .Sum(entry => entry.Count)))
                .ToList())).ToList();

        return View(new AdminLessonsPageModel(rows, selected?.Code, selected,
            programs.Sum(roadmap => roadmap.Lessons.Count)));
    }

    [HttpGet("/Admin/Lessons/{programCode}/{lessonId}")]
    public IActionResult Preview(string programCode, string lessonId)
    {
        var roadmap = ProgramRoadmapCatalog.Get(programCode);
        var lesson = roadmap?.Lessons.FirstOrDefault(item =>
            string.Equals(item.Id, lessonId, StringComparison.OrdinalIgnoreCase));
        if (roadmap is null || lesson is null) return NotFound();

        ViewData["ActiveDashboardNav"] = "admin-lessons";
        ViewData["Title"] = lesson.Title;
        return View(new AdminLessonPreview(roadmap, lesson));
    }
}

public sealed record AdminLessonRow(
    string Id, string Title, int Units, int QuizQuestions, int Completions, int Audience);

public sealed record AdminProgramRoadmapRow(
    string Code,
    string Title,
    string Duration,
    int LessonCount,
    int TotalUnits,
    int StudentsUsingRoadmap,
    IReadOnlyList<AdminLessonRow> Lessons);

public sealed record AdminLessonsPageModel(
    IReadOnlyList<AdminProgramRoadmapRow> Programs,
    string? SelectedProgramCode,
    ProgramRoadmap? SelectedProgram,
    int TotalLessons);

public sealed record AdminLessonPreview(ProgramRoadmap Roadmap, RoadmapLesson Lesson);
