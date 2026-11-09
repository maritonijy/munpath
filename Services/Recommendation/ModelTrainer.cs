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

        var data = ml.Data.LoadFromTextFile<StudentInput>(
            csvPath, hasHeader: true, separatorChar: ',');

        // Label order: alphabetical, so Score[i] lines up with labels[i].
        var labels = data.GetColumn<string>(nameof(StudentInput.Program))
            .Distinct()
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        // Every float property is a numeric feature. SHSStrand is one-hot encoded.
        var numericColumns = typeof(StudentInput).GetProperties()
            .Where(p => p.PropertyType == typeof(float))
            .Select(p => p.Name)
            .ToArray();

        var featureColumns = numericColumns.Append("StrandEncoded").ToArray();

        var trainingPipeline = ml.Transforms.Conversion
            .MapValueToKey("Label", nameof(StudentInput.Program),
                keyOrdinality: Microsoft.ML.Transforms.ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
            .Append(ml.Transforms.Categorical.OneHotEncoding("StrandEncoded", nameof(StudentInput.SHSStrand)))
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
        }

        if (mismatches > 0)
            throw new InvalidOperationException(
                $"Label order check failed on {mismatches} rows. Score columns do not match labels.txt order.");

        Console.WriteLine($"Held-out test ({rows.Count} rows): top-1 {top1 / (double)rows.Count:P1}, top-3 {top3 / (double)rows.Count:P1}");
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