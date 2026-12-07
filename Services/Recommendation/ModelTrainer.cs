using Microsoft.ML;
using Microsoft.ML.Data;

namespace MunPath.Services.Recommendation;

/// <summary>
/// Run once from the command line:  dotnet run -- --train
/// Reads MLModels/munpath_synthetic_training.csv, prints evaluation numbers,
/// then writes MLModels/model.zip and MLModels/labels.txt.
/// </summary>
public static class ModelTrainer
{
    private class EvalRow
    {
        public string Program { get; set; } = "";
        public string PredictedLabel { get; set; } = "";
        public float[] Score { get; set; } = Array.Empty<float>();
    }

    public static void Run(string contentRoot)
    {
        var dir = Path.Combine(contentRoot, "MLModels");
        var csvPath = Path.Combine(dir, "munpath_synthetic_training.csv");
        var modelPath = Path.Combine(dir, "model.zip");
        var labelsPath = Path.Combine(dir, "labels.txt");

        if (!File.Exists(csvPath))
            throw new FileNotFoundException($"Training file not found: {csvPath}");

        var ml = new MLContext(seed: 1);

        var loaded = ml.Data.LoadFromTextFile<StudentInput>(
            csvPath, hasHeader: true, separatorChar: ',');

        // The engineering degree codes are collapsed into the single Engineering label
        // before training. Every label is capped at the same number of rows, so the
        // umbrella does not dominate the model just because nine degree codes feed it,
        // while the evenly spaced sample keeps the variety of those degrees.
        const int RowsPerLabel = 100;
        var trainingRows = new List<StudentInput>();

        var sourceRows = ml.Data
            .CreateEnumerable<StudentInput>(loaded, reuseRowObject: false)
            .ToList();

        foreach (var group in sourceRows.GroupBy(
                     row => ProgramDisplayCatalog.Normalize(row.Program),
                     StringComparer.Ordinal))
        {
            var ordered = group
                .OrderBy(row => row.Program, StringComparer.Ordinal)
                .ThenBy(row => row.ScoreMath)
                .ThenBy(row => row.ScoreScience)
                .ToList();
            var stride = Math.Max(1, (int)Math.Ceiling(ordered.Count / (double)RowsPerLabel));

            foreach (var row in ordered.Where((_, index) => index % stride == 0).Take(RowsPerLabel))
            {
                row.Program = ProgramDisplayCatalog.Normalize(row.Program);
                trainingRows.Add(row);
            }
        }

        var data = ml.Data.LoadFromEnumerable(trainingRows);
        Console.WriteLine(
            $"Training rows: {trainingRows.Count} across " +
            $"{trainingRows.Select(row => row.Program).Distinct(StringComparer.Ordinal).Count()} programs.");

        // Label order: alphabetical, so Score[i] lines up with labels[i].
        var labels = data.GetColumn<string>(nameof(StudentInput.Program))
            .Distinct()
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        // Every float property is a numeric feature. The strand is deliberately not a
        // feature: it would let the model echo a student's senior-high track instead of
        // their measured profile, and would make programs outside that track's usual
        // cluster hard to reach. It stays a profile field on the results page.
        var featureColumns = typeof(StudentInput).GetProperties()
            .Where(p => p.PropertyType == typeof(float))
            .Select(p => p.Name)
            .ToArray();

        var trainingPipeline = ml.Transforms.Conversion
            .MapValueToKey("Label", nameof(StudentInput.Program),
                keyOrdinality: Microsoft.ML.Transforms.ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
            .Append(ml.Transforms.Concatenate("Features", featureColumns))
            .Append(ml.Transforms.NormalizeMinMax("Features"))
            .Append(ml.MulticlassClassification.Trainers.SdcaMaximumEntropy("Label", "Features"));

        var fullPipeline = trainingPipeline
            .Append(ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

        // 1) Cross-validation (honest overall numbers)
        Console.WriteLine("Running 5-fold cross-validation...");
        var cv = ml.MulticlassClassification.CrossValidate(
            data, trainingPipeline, numberOfFolds: 5, labelColumnName: "Label");
        Console.WriteLine($"  Accuracy (micro): {cv.Average(r => r.Metrics.MicroAccuracy):P1}");
        Console.WriteLine($"  Accuracy (macro): {cv.Average(r => r.Metrics.MacroAccuracy):P1}");
        Console.WriteLine($"  Log loss:         {cv.Average(r => r.Metrics.LogLoss):F3}");

        // 2) Top-3 accuracy on a held-out 20% split, plus a label-order sanity check
        var split = ml.Data.TrainTestSplit(data, testFraction: 0.2, seed: 1);
        var evalModel = fullPipeline.Fit(split.TrainSet);
        var scored = evalModel.Transform(split.TestSet);
        var rows = ml.Data.CreateEnumerable<EvalRow>(scored, reuseRowObject: false).ToList();

        int top1 = 0, top3 = 0, mismatches = 0;
        var predicted = new Dictionary<string, int>(StringComparer.Ordinal);
        var observed = new Dictionary<string, int>(StringComparer.Ordinal);
        var correctByProgram = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var r in rows)
        {
            var ranked = r.Score
                .Select((s, i) => (Score: s, Label: labels[i]))
                .OrderByDescending(x => x.Score)
                .Select(x => x.Label)
                .ToList();

            if (ranked[0] != r.PredictedLabel) mismatches++;
            if (ranked[0] == r.Program) top1++;
            if (ranked.Take(3).Contains(r.Program)) top3++;

            if (ranked[0] == r.Program)
                correctByProgram[r.Program] = correctByProgram.GetValueOrDefault(r.Program) + 1;
            predicted[ranked[0]] = predicted.GetValueOrDefault(ranked[0]) + 1;
            observed[r.Program] = observed.GetValueOrDefault(r.Program) + 1;
        }

        if (mismatches > 0)
            throw new InvalidOperationException(
                $"Label order check failed on {mismatches} rows. Score columns do not match labels.txt order.");

        Console.WriteLine($"Held-out test ({rows.Count} rows): top-1 {top1 / (double)rows.Count:P1}, top-3 {top3 / (double)rows.Count:P1}");

        // Reachability check: a program that is never predicted for any held-out
        // student cannot be recommended to anyone, no matter what they answer.
        Console.WriteLine("Held-out top-1 by program (correct/observed, and how often it was the pick):");
        foreach (var label in labels)
        {
            var seen = observed.GetValueOrDefault(label);
            var right = correctByProgram.GetValueOrDefault(label);
            var recall = seen == 0 ? "  n/a" : $"{right * 100.0 / seen,5:F1}%";
            Console.WriteLine($"  {label,-6} {right,3}/{seen,-3} {recall}  picked {predicted.GetValueOrDefault(label),3}");
        }

        var unreachable = labels.Where(label => predicted.GetValueOrDefault(label) == 0).ToArray();
        Console.WriteLine(unreachable.Length == 0
            ? "Reachability: every program is predicted for at least one held-out student."
            : $"Reachability warning: never predicted - {string.Join(", ", unreachable)}");

        Console.WriteLine("Note: the training data is synthetic, so these numbers are optimistic.");

        // 3) Train on all rows and save
        var finalModel = fullPipeline.Fit(data);
        Directory.CreateDirectory(dir);
        ml.Model.Save(finalModel, data.Schema, modelPath);
        File.WriteAllLines(labelsPath, labels);

        Console.WriteLine($"Saved: {modelPath}");
        Console.WriteLine($"Saved: {labelsPath}");
    }
}