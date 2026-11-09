using Microsoft.ML.Data;

namespace MunPath.Services.Recommendation;

/// <summary>Raw model output. Score[i] belongs to the i-th label in labels.txt.</summary>
public class ProgramPrediction
{
    [ColumnName("PredictedLabel")]
    public string PredictedProgram { get; set; } = "";

    public float[] Score { get; set; } = Array.Empty<float>();
}

/// <summary>What the website shows: one program and how strong the match is (0 to 1).</summary>
public record ProgramScore(string Program, float Score);