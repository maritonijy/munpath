using Microsoft.ML;

namespace MunPath.Services.Recommendation;

/// <summary>
/// Loads the trained model once and returns the best-matching programs.
/// Register as a singleton.
/// </summary>
public class RecommendationService
{
    private readonly PredictionEngine<StudentInput, ProgramPrediction> _engine;
    private readonly string[] _labels;
    private readonly object _lock = new();

    public RecommendationService(IWebHostEnvironment env)
    {
        var dir = Path.Combine(env.ContentRootPath, "MLModels");
        var modelPath = Path.Combine(dir, "model.zip");
        var labelsPath = Path.Combine(dir, "labels.txt");

        if (!File.Exists(modelPath) || !File.Exists(labelsPath))
            throw new FileNotFoundException(
                "Model files not found in MLModels/. Run:  dotnet run -- --train");

        var ml = new MLContext();
        var model = ml.Model.Load(modelPath, out _);
        _engine = ml.Model.CreatePredictionEngine<StudentInput, ProgramPrediction>(model);
        _labels = File.ReadAllLines(labelsPath);
    }

    /// <summary>
    /// Top N programs, best first. Scores are rescaled across the programs a student
    /// can actually enrol in, so each value is a share of that eligible set rather
    /// than a slice of all trained labels (two of which are never offered here).
    /// </summary>
    public IReadOnlyList<ProgramScore> Recommend(StudentInput input, int top = 3)
    {
        float[] scores;

        // PredictionEngine is not thread-safe, so one request at a time.
        lock (_lock)
        {
            scores = _engine.Predict(input).Score;
        }

        var eligible = scores
            .Select((s, i) => new ProgramScore(_labels[i], s))
            .Where(result => SchoolOfferingCatalog.Get(result.Program).Count > 0)
            .ToList();

        var total = eligible.Sum(result => result.Score);
        if (total > 0)
        {
            eligible = eligible.Select(result => result with { Score = result.Score / total }).ToList();
        }

        return eligible
            .OrderByDescending(x => x.Score)
            .Take(top)
            .ToList();
    }
}
