namespace MunPath.Services.Assessment;

/// <summary>
/// One way a student could respond to a situation. Every option is a reasonable
/// approach, so none of them is marked correct.
/// </summary>
public sealed record SituationalOption(string Label, string Approach);

public sealed record SituationalScenario(
    string Id,
    string Title,
    string Setup,
    IReadOnlyList<SituationalOption> Options);

/// <summary>
/// Short, realistic school situations. The answers describe the approach a student
/// tends to take (analytical, collaborative, decisive or supportive). They are not
/// scored, weighted or sent to the recommendation model, and there is no best answer.
/// </summary>
public static class SituationalCatalog
{
    public static readonly IReadOnlyList<string> Approaches =
    [
        "Analytical", "Collaborative", "Decisive", "Supportive"
    ];

    public static readonly IReadOnlyList<SituationalScenario> Scenarios =
    [
        new("SIT1", "A group project is falling behind",
            "Your group has three days left. One member has not sent their part, and the deadline will not move.",
            [
                new("Message the member to ask what is blocking them, and offer to split the work with them.", "Supportive"),
                new("Move the unfinished part to whoever can finish it fastest, then tell the member what changed.", "Decisive"),
                new("List what is already complete and rank the remaining work by how much it affects the grade.", "Analytical"),
                new("Call a short meeting so the group agrees on what to finish first.", "Collaborative")
            ]),
        new("SIT2", "A classmate asks for help the night before an exam",
            "You still have two chapters to review, and a classmate asks you to explain a topic you have not finished studying.",
            [
                new("Agree to 30 minutes of review together, then continue studying on your own.", "Collaborative"),
                new("Explain that you need the night to study, and offer to help right after the exam.", "Decisive"),
                new("Ask which specific parts confuse them, and share only the notes for those parts.", "Supportive"),
                new("Compare both of your study plans to see which topics each of you still needs.", "Analytical")
            ]),
        new("SIT3", "Something looks wrong in a class record",
            "You notice that a recorded score does not match your paper, and corrections close tomorrow.",
            [
                new("Recompute the total from your own papers so you can show exactly where the difference is.", "Analytical"),
                new("Tell the class representative so everyone can check their own records before the deadline.", "Collaborative"),
                new("Go to the teacher before the deadline and explain the discrepancy clearly.", "Decisive"),
                new("Ask a classmate first whether they noticed the same problem, then decide what to do.", "Supportive")
            ])
    ];

    /// <summary>Form field name for one scenario, e.g. si_SIT1.</summary>
    public static string FieldName(string scenarioId) => $"si_{scenarioId}";

    public static SituationalScenario? Find(string scenarioId) =>
        Scenarios.FirstOrDefault(scenario =>
            string.Equals(scenario.Id, scenarioId, StringComparison.OrdinalIgnoreCase));
}
