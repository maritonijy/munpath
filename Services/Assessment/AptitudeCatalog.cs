namespace MunPath.Services.Assessment;

/// <summary>
/// One reasoning item: a problem with a single correct answer.
/// <paramref name="Level"/> 1 is foundational, 2 is applied.
/// </summary>
public sealed record AptitudeQuestion(
    string Id,
    string DomainKey,
    string Prompt,
    string Instructions,
    IReadOnlyList<string> Options,
    int CorrectOption,
    string Explanation,
    int Level);

public sealed record AptitudeDomain(
    string Key,
    string Name,
    string Icon,
    string Description);

/// <summary>
/// MunPath's reasoning section, written in the four item types used by the
/// International Cognitive Ability Resource (ICAR): matrix reasoning, letter and
/// number series, verbal reasoning, and 3D rotation. ICAR's items are publicly
/// available for reuse; the wording here was written for MunPath and adapted to a
/// text-only form, and the items have NOT been validated on Filipino senior high
/// school students, so the scores are rough indicators only.
/// This is not an official NCAE or NSAT examination.
/// </summary>
public static class AptitudeCatalog
{
    public const string Disclaimer =
        "These sixteen problems follow the four item types used by the International Cognitive " +
        "Ability Resource (ICAR): matrix reasoning, number and letter series, verbal reasoning and " +
        "3D rotation. They have not been validated on Filipino senior high school students, so treat " +
        "the area scores as rough indicators, not as an IQ score. This is not an official NCAE or " +
        "NSAT examination.";

    public static readonly IReadOnlyList<AptitudeDomain> Domains =
    [
        new("MAT", "Matrix reasoning", "bi-grid-3x3-gap",
            "Finding the rule that completes a grid or pattern."),
        new("SER", "Number and letter series", "bi-123",
            "Continuing a sequence of numbers or letters."),
        new("VER", "Verbal reasoning", "bi-chat-square-text",
            "What a short passage says, and what it implies."),
        new("ROT", "3D rotation", "bi-box-seam",
            "Turning, folding and tracking shapes and directions.")
    ];

    public static readonly IReadOnlyList<AptitudeQuestion> Questions =
    [
        new("MAT1", "MAT",
            "In each row the same two symbols repeat in order. Row 1: ◆ ■ ◆. Row 2: ● ▲ ●. Row 3: ✚ ✖ ___",
            "Choose the symbol that completes the third row.",
            ["✚", "✖", "◆", "●"], 0,
            "Every row follows the same A-B-A order, so the third row ends with ✚.", 1),
        new("MAT2", "MAT",
            "Row 1: 1 2 3. Row 2: 3 4 5. Row 3: 5 6 ___",
            "Choose the number that completes the grid.",
            ["6", "7", "8", "9"], 1,
            "Each row counts up by one, and each new row starts where the row above ended, so the next number is 7.", 1),
        new("MAT3", "MAT",
            "In each row the third cell shows the shape that appears in both of the first two cells. Row 1: ★ ● | ★ ■ | ★. Row 2: ◆ ▲ | ● ▲ | ___",
            "Choose the shape that completes the second row.",
            ["◆", "▲", "●", "★"], 1,
            "Only ▲ appears in both of the first two cells of the second row, so ▲ is the third cell.", 2),
        new("MAT4", "MAT",
            "In each row the third number is the first number multiplied by the second, minus the first. Row 1: 2, 3 → 4. Row 2: 3, 4 → 9. Row 3: 4, 5 → ___",
            "Choose the number that completes the third row.",
            ["15", "16", "20", "25"], 1,
            "4 × 5 = 20, and 20 − 4 = 16.", 2),

        new("SER1", "SER",
            "Study this number pattern: 3, 6, 12, 24, ___",
            "Choose the number that continues the pattern.",
            ["30", "36", "48", "60"], 2,
            "Each number doubles: 3 → 6 → 12 → 24, so the next number is 48.", 1),
        new("SER2", "SER",
            "Study this number pattern: 1, 4, 9, 16, ___",
            "Choose the number that continues the pattern.",
            ["20", "24", "25", "32"], 2,
            "These are the squares of 1, 2, 3 and 4, so the next number is 5 × 5 = 25.", 1),
        new("SER3", "SER",
            "Study this letter pattern: A, C, F, J, ___",
            "Choose the letter that continues the pattern.",
            ["K", "M", "N", "O"], 3,
            "The gaps grow by one each time: A +2 = C, C +3 = F, F +4 = J, and J +5 = O.", 2),
        new("SER4", "SER",
            "Study this number pattern: 81, 27, 9, 3, ___",
            "Choose the number that continues the pattern.",
            ["0", "1", "2", "3"], 1,
            "Each number is divided by 3: 81 → 27 → 9 → 3, so the next number is 1.", 2),

        new("VER1", "VER",
            "Read: “Although the school added two new computer labs, few students used them after 5 p.m.”",
            "Which statement is best supported by the passage?",
            [
                "The extra labs did not lead to much evening use.",
                "The school decided to close the two new labs.",
                "Students were not allowed inside the labs after 5 p.m.",
                "The school now has fewer computer labs than before."
            ], 0,
            "The sentence contrasts the new labs with the small number of evening users. It does not say why, or that anything changed again.", 1),
        new("VER2", "VER",
            "Warm is to hot as cool is to ___",
            "Choose the word that completes the comparison.",
            ["cold", "mild", "damp", "dry"], 0,
            "Both pairs move one step further along the same scale: warm → hot, cool → cold.", 1),
        new("VER3", "VER",
            "Every member of the science club received a certificate. Mia received a certificate.",
            "Which conclusion must be true?",
            [
                "Mia is a member of the science club.",
                "Mia may or may not be a member of the science club.",
                "Mia is not a member of the science club.",
                "Only science club members ever receive certificates."
            ], 1,
            "The rule runs one way only: members receive a certificate, but a certificate does not prove membership, because another activity may also give one.", 2),
        new("VER4", "VER",
            "Read: “The barangay library is open on weekdays only.” A student plans to visit on a Sunday.",
            "What can be concluded from the passage?",
            [
                "The library will be open that day.",
                "The library will be closed that day.",
                "The library closes early on that day.",
                "The library is open only in the morning."
            ], 1,
            "Sunday is not a weekday, and the passage says the library opens on weekdays only, so it is closed on Sunday.", 1),

        new("ROT1", "ROT",
            "You are facing north. You turn 90° clockwise, then another 90° clockwise.",
            "Which direction are you facing now?",
            ["East", "South", "West", "North"], 1,
            "North → East after the first turn, and East → South after the second.", 1),
        new("ROT2", "ROT",
            "A square sheet of paper is folded in half twice. One hole is punched through all the layers, then the paper is unfolded.",
            "How many holes are there in the unfolded sheet?",
            ["1", "2", "3", "4"], 3,
            "Two folds make four layers, so one punch leaves four matching holes when the sheet is unfolded.", 2),
        new("ROT3", "ROT",
            "An arrow points ▲. It is rotated 90° counter-clockwise, then 180°.",
            "Which direction does the arrow point now?",
            ["▲", "▶", "▼", "◀"], 1,
            "▲ turned 90° counter-clockwise points ◀, and a further 180° turn points ▶.", 2),
        new("ROT4", "ROT",
            "A chair faces east. It is turned 90° clockwise, then 90° counter-clockwise, then 180°.",
            "Which direction does the chair face now?",
            ["North", "South", "East", "West"], 3,
            "East → South (clockwise), South → East (counter-clockwise), then East → West after the 180° turn.", 2)
    ];

    /// <summary>Form field name for one item, e.g. ap_MAT1.</summary>
    public static string FieldName(string questionId) => $"ap_{questionId}";

    public static IReadOnlyList<AptitudeQuestion> ForDomain(string domainKey) =>
        Questions.Where(question => question.DomainKey == domainKey).ToArray();

    /// <summary>
    /// The eight academic inputs the trained model expects, each on its original 0-2
    /// scale. The 32-item form asks reasoning problems instead of subject-knowledge
    /// items, so every subject is blended from the reasoning areas it leans on rather
    /// than copied from one area. Blending keeps the eight inputs distinct: a student
    /// who is strong only in verbal reasoning used to score full marks in English,
    /// Filipino and Social Science at once, which pulled the whole professional and
    /// education block toward them. The weights are heuristic and reviewable.
    /// </summary>
    public static IReadOnlyDictionary<string, int> AcademicInputs(
        IReadOnlyDictionary<string, int> correct,
        IReadOnlyDictionary<string, int> totals)
    {
        double Ratio(string domainKey)
        {
            var total = totals.GetValueOrDefault(domainKey);
            return total <= 0 ? 0 : correct.GetValueOrDefault(domainKey) / (double)total;
        }

        var ser = Ratio("SER");
        var mat = Ratio("MAT");
        var ver = Ratio("VER");
        var rot = Ratio("ROT");

        // A blended share (0-1) rescaled to the model's 0-2 subject scale.
        static int Score(double share) =>
            (int)Math.Round(share * 2.0, MidpointRounding.AwayFromZero);

        return new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Math"] = Score(0.60 * ser + 0.25 * mat + 0.15 * rot),
            ["Accounting"] = Score(0.50 * ser + 0.30 * ver + 0.20 * mat),
            ["Science"] = Score(0.55 * mat + 0.25 * ser + 0.20 * rot),
            ["Software"] = Score(0.55 * mat + 0.30 * rot + 0.15 * ser),
            ["English"] = Score(0.70 * ver + 0.20 * mat + 0.10 * ser),
            ["Filipino"] = Score(0.70 * ver + 0.20 * ser + 0.10 * rot),
            ["SocialSci"] = Score(0.60 * ver + 0.25 * ser + 0.15 * mat),
            ["Hardware"] = Score(0.60 * rot + 0.25 * mat + 0.15 * ser)
        };
    }
}
