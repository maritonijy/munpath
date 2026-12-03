namespace MunPath.Services.Assessment;

/// <summary>
/// One aptitude item: a problem with a single correct answer.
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
/// MunPath's own aptitude instrument. It is deliberately NOT part of the trained
/// recommendation model: the items, answer key and scoring still have to be reviewed
/// by educators, guidance counselors and assessment specialists and pilot-tested
/// before any result may influence a program recommendation.
/// This is not an official NCAE or NSAT examination.
/// </summary>
public static class AptitudeCatalog
{
    public const string Disclaimer =
        "This is a MunPath-developed aptitude section, not an official NCAE or NSAT examination. " +
        "Its items and scoring are still undergoing expert review and pilot testing, so the results " +
        "are shown for your own reflection and are not used in your program recommendations.";

    public static readonly IReadOnlyList<AptitudeDomain> Domains =
    [
        new("NUM", "Numerical reasoning", "bi-calculator",
            "Number patterns, proportions and everyday quantities."),
        new("VER", "Verbal reasoning", "bi-chat-square-text",
            "What a short passage says, and what it implies."),
        new("LOG", "Logical reasoning", "bi-diagram-3",
            "Following rules and conditions to a conclusion that must be true."),
        new("ABS", "Abstract reasoning", "bi-shapes",
            "Spotting the rule behind a sequence of figures."),
        new("SPA", "Spatial reasoning", "bi-bounding-box",
            "Folding, turning and tracking shapes and directions."),
        new("SCI", "Scientific reasoning", "bi-eyedropper",
            "Explaining everyday observations with basic science ideas.")
    ];

    public static readonly IReadOnlyList<AptitudeQuestion> Questions =
    [
        new("NUM1", "NUM",
            "Study this number pattern: 4, 8, 16, 32, ___",
            "Choose the number that continues the pattern.",
            ["40", "48", "64", "72"], 2,
            "Each number doubles: 4 → 8 → 16 → 32, so the next number is 64.", 1),
        new("NUM2", "NUM",
            "A student sets aside 2,400 pesos for four weeks. Week 1 costs 650 pesos and week 2 costs 480 pesos. The rest is split equally between weeks 3 and 4.",
            "How much is left for each of the last two weeks?",
            ["575 pesos", "600 pesos", "635 pesos", "700 pesos"], 2,
            "2,400 − 650 − 480 = 1,270 pesos left, and 1,270 ÷ 2 = 635 pesos per week.", 2),

        new("VER1", "VER",
            "Read: “Although the library extended its opening hours until 9 p.m., very few students visited after 7 p.m.”",
            "Which statement is best supported by the passage?",
            [
                "The longer hours did not lead to many late visits.",
                "The library decided to stop extending its hours.",
                "Students were not allowed inside the library after 7 p.m.",
                "The library now closes earlier than before."
            ], 0,
            "The passage contrasts the longer hours with the small number of late visitors. It does not say why, or that the hours changed again.", 1),
        new("VER2", "VER",
            "Warm is to hot as cool is to ___",
            "Choose the word that completes the comparison.",
            ["cold", "mild", "damp", "dry"], 0,
            "Both pairs move one step further along the same scale: warm → hot, cool → cold.", 2),

        new("LOG1", "LOG",
            "Every student who joined the science fair received a certificate. Mia received a certificate.",
            "Which conclusion must be true?",
            [
                "Mia joined the science fair.",
                "Mia may or may not have joined the science fair.",
                "Mia did not join the science fair.",
                "Only science fair participants ever receive certificates."
            ], 1,
            "The rule runs one way only: joining means a certificate, but a certificate does not prove joining, because another activity may also give one.", 1),
        new("LOG2", "LOG",
            "Ana, Ben and Cy finished the same quiz at different times. Ben finished before Ana, and Cy finished after Ana.",
            "Who finished last?",
            ["Ana", "Ben", "Cy", "It cannot be determined"], 2,
            "Order the three: Ben, then Ana, then Cy. Cy finished last.", 2),

        new("ABS1", "ABS",
            "A sequence of figures alternates: ● ▲ ● ▲ ● ...",
            "Which figure comes next?",
            ["●", "▲", "■", "◆"], 1,
            "The figures swap every step. After ● comes ▲.", 1),
        new("ABS2", "ABS",
            "An arrow turns a quarter turn clockwise at every step: ▲ ▶ ▼ ◀ ▲ ▶ ...",
            "Which arrow comes next?",
            ["▲", "▶", "▼", "◀"], 2,
            "Each arrow is the previous one turned 90° clockwise, so ▶ is followed by ▼.", 2),

        new("SPA1", "SPA",
            "A square sheet of paper is folded in half once. One hole is punched through both layers, then the paper is unfolded.",
            "How many holes are there in the unfolded sheet?",
            ["1", "2", "3", "4"], 1,
            "The punch goes through two layers, so unfolding gives two matching holes.", 1),
        new("SPA2", "SPA",
            "You are facing north. You turn 90° clockwise, then another 90° clockwise.",
            "Which direction are you facing now?",
            ["East", "South", "West", "North"], 1,
            "North → East after the first turn, and East → South after the second.", 2),

        new("SCI1", "SCI",
            "Two identical plants receive the same amount of water. One is kept in a dark cabinet for a week, and the other stays on a windowsill.",
            "Which result is most likely?",
            [
                "The cabinet plant grows taller because it is protected from sunlight.",
                "The cabinet plant looks pale and grows poorly because it cannot make enough food.",
                "Both plants grow in exactly the same way.",
                "The windowsill plant dries out faster because the room is dark."
            ], 1,
            "Plants need light for photosynthesis. Without it a plant cannot make enough food and its leaves lose their green colour.", 1),
        new("SCI2", "SCI",
            "Two identical balloons hold the same amount of air. One is placed in a warm room and the other in a cold room. The balloon in the warm room looks slightly larger.",
            "What is the best explanation?",
            [
                "Warm air particles move faster and push outward with more force.",
                "Warm air weighs more than cold air.",
                "The cold balloon slowly leaks air through the rubber.",
                "Heat creates new air inside the balloon."
            ], 0,
            "Heating a gas speeds up its particles, so they collide with the balloon's inner surface more often and harder, and it stretches a little more.", 2)
    ];

    /// <summary>Form field name for one item, e.g. ap_NUM1.</summary>
    public static string FieldName(string questionId) => $"ap_{questionId}";

    public static IReadOnlyList<AptitudeQuestion> ForDomain(string domainKey) =>
        Questions.Where(question => question.DomainKey == domainKey).ToArray();
}
