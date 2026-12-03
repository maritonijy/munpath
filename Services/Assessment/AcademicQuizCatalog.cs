namespace MunPath.Services.Assessment;

/// <summary>
/// One subject-knowledge item. The questions, options and correct answers are
/// unchanged from the original questionnaire; they live here so the server can
/// count the correct answers itself instead of trusting values posted by the browser.
/// </summary>
public sealed record AcademicQuizQuestion(
    string Id,
    string SubjectKey,
    string SubjectLabel,
    string Prompt,
    IReadOnlyList<string> Options,
    int CorrectOption);

/// <summary>
/// The eight academic scores the recommendation model expects. Each is the number
/// of correct answers out of two, which is exactly how the original form scored it.
/// </summary>
public static class AcademicQuizCatalog
{
    public const int MaxScorePerSubject = 2;

    public static readonly IReadOnlyList<(string Key, string Label)> Subjects =
    [
        ("Math", "Mathematics"),
        ("Science", "Science"),
        ("English", "English"),
        ("Filipino", "Filipino"),
        ("SocialSci", "Social Science"),
        ("Hardware", "Hardware and electronics"),
        ("Software", "Software and programming"),
        ("Accounting", "Accounting and business math")
    ];

    public static readonly IReadOnlyList<AcademicQuizQuestion> Questions =
    [
        new("AccountingQ1", "Accounting", "Accounting and business math",
            "A business has assets of 80,000 pesos and liabilities of 30,000 pesos. What is its owner's equity?",
            ["30,000 pesos", "50,000 pesos", "80,000 pesos", "110,000 pesos"], 1),
        new("AccountingQ2", "Accounting", "Accounting and business math",
            "A business earns 12,000 pesos in revenue and has 8,500 pesos in expenses. What is its net income?",
            ["3,500 pesos", "8,500 pesos", "12,000 pesos", "20,500 pesos"], 0),

        new("MathQ1", "Math", "Mathematics",
            "Solve for x: 2x + 5 = 17.",
            ["x = 5", "x = 6", "x = 7", "x = 11"], 1),
        new("MathQ2", "Math", "Mathematics",
            "A school bag costs 1,200 pesos and is discounted by 25%. What is the sale price?",
            ["900 pesos", "925 pesos", "1,000 pesos", "1,175 pesos"], 0),

        new("ScienceQ1", "Science", "Science",
            "Which cell structure carries out most photosynthesis in a plant cell?",
            ["Nucleus", "Chloroplast", "Cell membrane", "Mitochondrion"], 1),
        new("ScienceQ2", "Science", "Science",
            "A 2 kg object accelerates at 3 m/s². What is the net force on it?",
            ["1.5 N", "5 N", "6 N", "9 N"], 2),

        new("EnglishQ1", "English", "English",
            "Choose the grammatically correct sentence.",
            [
                "The students was ready for the presentation.",
                "The students were ready for the presentation.",
                "The students is ready for the presentation.",
                "The students be ready for the presentation."
            ], 1),
        new("EnglishQ2", "English", "English",
            "Read: “Mara reviewed her notes each evening and asked questions in class. Her test scores improved.” What most likely helped Mara improve?",
            [
                "She stopped attending class.",
                "She studied regularly and participated.",
                "The tests became shorter.",
                "She changed subjects."
            ], 1),

        new("FilipinoQ1", "Filipino", "Filipino",
            "Ano ang pangunahing layunin ng tekstong impormatibo?",
            [
                "Magpatawa ng mambabasa",
                "Magbigay ng malinaw na impormasyon",
                "Maglahad ng kathang-isip na tauhan",
                "Manghikayat bumili ng produkto"
            ], 1),
        new("FilipinoQ2", "Filipino", "Filipino",
            "Alin ang pinakamalapit na kahulugan ng salitang “masigasig”?",
            ["Masipag at pursigido", "Tahimik at mahiyain", "Mabilis magalit", "Madalas malito"], 0),

        new("SocialSciQ1", "SocialSci", "Social Science",
            "In the Philippine government, which branch interprets laws?",
            ["Executive", "Legislative", "Judicial", "Local government"], 2),
        new("SocialSciQ2", "SocialSci", "Social Science",
            "When prices rise faster than income, what usually happens to a consumer's purchasing power?",
            [
                "The same income can buy more goods.",
                "The same income can buy fewer goods.",
                "The value of money does not change.",
                "More goods are available in every store."
            ], 1),

        new("HardwareQ1", "Hardware", "Hardware and electronics",
            "Which computer component primarily executes program instructions?",
            ["CPU", "Keyboard", "Monitor", "Power cable"], 0),
        new("HardwareQ2", "Hardware", "Hardware and electronics",
            "What is the main purpose of RAM while a computer is running?",
            [
                "To permanently store files without power",
                "To temporarily hold data currently in use",
                "To display images on the monitor",
                "To connect the computer to the internet"
            ], 1),

        new("SoftwareQ1", "Software", "Software and programming",
            "In programming, when is an if/else statement commonly used?",
            ["To choose an action based on a condition", "To add physical memory to a computer", "To charge a computer", "To replace a keyboard"], 0),
        new("SoftwareQ2", "Software", "Software and programming",
            "What does this code display: x = 4; if x > 2, print('Yes'), otherwise print('No')?",
            ["No", "Yes", "4", "Nothing"], 1)
    ];

    /// <summary>Form field name for one item, e.g. aq_MathQ1.</summary>
    public static string FieldName(string questionId) => $"aq_{questionId}";

    /// <summary>
    /// Counts correct answers per subject from posted option indexes.
    /// Missing or unreadable answers count as zero, the same as an unanswered item.
    /// </summary>
    public static IReadOnlyDictionary<string, int> ScoreAll(IReadOnlyDictionary<string, string> posted)
    {
        var scores = Subjects.ToDictionary(subject => subject.Key, _ => 0, StringComparer.Ordinal);
        foreach (var question in Questions)
        {
            // posted is keyed by form field name (aq_<id>), not by the bare question id.
            if (!posted.TryGetValue(FieldName(question.Id), out var raw)) continue;
            if (!int.TryParse(raw, out var chosen)) continue;
            if (chosen != question.CorrectOption) continue;
            scores[question.SubjectKey] += 1;
        }

        return scores;
    }
}
