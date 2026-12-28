using System.ComponentModel.DataAnnotations;

namespace MunPath.Models.Evaluation;

public sealed class EvaluationFormViewModel
{
    public string RespondentType { get; set; } = "";

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Required, StringLength(120)]
    public string Position { get; set; } = "";

    [Required]
    [DataType(DataType.Date)]
    public DateTime? EvaluationDate { get; set; } = DateTime.Today;

    public List<int?> Ratings { get; set; } = [];

    [StringLength(3000)]
    public string? Comments { get; set; }

    [StringLength(2000)]
    public string? ActionTaken { get; set; }

    public string? OverallRecommendation { get; set; }

    public IReadOnlyList<EvaluationSection> Sections { get; set; } = [];
}

public sealed record EvaluationQuestion(int Index, string Text);

public sealed record EvaluationSection(string Name, IReadOnlyList<EvaluationQuestion> Questions);

public sealed record EvaluationInstrument(string Type, string Title, string PositionLabel, IReadOnlyList<EvaluationSection> Sections)
{
    public int QuestionCount => Sections.Sum(section => section.Questions.Count);

    public static EvaluationInstrument? Find(string? type)
    {
        if (string.Equals(type, "actual-user", StringComparison.OrdinalIgnoreCase)) return ActualUser;
        if (string.Equals(type, "it-professional", StringComparison.OrdinalIgnoreCase)) return ItProfessional;
        return null;
    }

    private static EvaluationInstrument Build(string type, string title, string positionLabel, params (string Name, string[] Questions)[] groups)
    {
        var index = 0;
        var sections = groups.Select(group => new EvaluationSection(
            group.Name,
            group.Questions.Select(question => new EvaluationQuestion(index++, question)).ToArray())).ToArray();
        return new EvaluationInstrument(type, title, positionLabel, sections);
    }

    private static readonly EvaluationInstrument ActualUser = Build(
        "actual-user", "System Evaluation Instrument — Actual Users", "Position / Designation",
        ("A. Functional Suitability", [
            "The system provides the functions needed to accomplish the tasks for which it was developed.",
            "The system produces correct and accurate results when I use its features.",
            "The available functions are appropriate for my needs and the tasks I need to perform."]),
        ("B. Performance Efficiency", [
            "The system responds within an acceptable amount of time when I perform tasks.",
            "The system performs its operations without unnecessary delays.",
            "The system works efficiently during normal use."]),
        ("C. Compatibility", [
            "The system works properly on the device or platform intended for my use.",
            "The system works alongside other applications or services I need to use, without causing problems.",
            "When applicable, the system exchanges or shares information correctly with the other systems it is intended to connect with."]),
        ("D. Interaction Capability", [
            "The system's screens, menus, and navigation are clear and easy to understand.",
            "I can learn how to use the system and complete its tasks without difficulty.",
            "The system provides clear instructions, messages, and feedback when I perform an action."]),
        ("E. Reliability", [
            "The system is available when I need to use it.",
            "The system performs consistently without frequent errors or unexpected interruptions.",
            "When an error or interruption occurs, the system handles it appropriately and allows me to continue or recover my work when possible."]),
        ("F. Security (User Perspective)", [
            "I am required to sign in or verify my identity when access to the system is restricted.",
            "I can access only the information and functions permitted for my user account or role.",
            "I feel that the system protects the personal or confidential information I provide or access."]));

    private static readonly EvaluationInstrument ItProfessional = Build(
        "it-professional", "System Evaluation Instrument — IT Professionals", "Position / Designation / Area of Expertise",
        ("A. Functional Suitability", [
            "The implemented functions cover the specified and intended user requirements.",
            "The system produces accurate results for the tested inputs, transactions, and use cases.",
            "The implemented functions facilitate the users' specified tasks and objectives."]),
        ("B. Performance Efficiency", [
            "The system's response and processing times are appropriate for its intended operating conditions.",
            "The system uses available resources (e.g., memory, processing capacity, storage, and network resources) efficiently.",
            "The system maintains acceptable performance under its expected workload and user or transaction capacity."]),
        ("C. Compatibility", [
            "The system can share its intended data with other systems or components through the required interfaces or formats.",
            "The system co-exists with other applications or systems in the target environment without adversely affecting their operation.",
            "The system interoperates correctly with the external systems, services, devices, or components identified in its requirements."]),
        ("D. Interaction Capability", [
            "The user interface presents information, controls, and navigation consistently and clearly.",
            "The system supports users in learning and completing tasks, including through appropriate instructions, feedback, and help.",
            "The system provides interaction methods and accessibility features appropriate to its intended user groups and operating context."]),
        ("E. Reliability", [
            "The system provides the required level of availability during its intended operating periods.",
            "The system continues to operate correctly and consistently under specified operating conditions.",
            "The system can recover data and resume operation appropriately after failures or interruptions, where recovery is required."]),
        ("F. Security", [
            "The system enforces authentication and authorization controls appropriate to user roles and access requirements.",
            "The system protects stored and transmitted data against unauthorized disclosure or modification.",
            "The system provides appropriate security measures, such as audit logging, session management, and protection against relevant threats."]),
        ("G. Maintainability", [
            "The system is structured into components or modules that support modification without causing unnecessary impact on other components.",
            "The system's design, code, and technical documentation support the identification and analysis of defects or causes of failure.",
            "The system can be modified, tested, and verified efficiently when corrections or enhancements are required."]),
        ("H. Flexibility", [
            "The system can be adapted to changes in its operating environment, configuration, or user requirements with reasonable effort.",
            "The system's architecture and resources can accommodate foreseeable increases in users, data volume, or transaction load.",
            "The system can be installed, configured, or transferred to its intended environments using a manageable and repeatable process."]),
        ("I. Safety", [
            "The system identifies and handles relevant hazardous or potentially harmful operating conditions within its defined scope.",
            "The system provides appropriate warnings, safeguards, or fail-safe behavior to reduce risks arising from system operation.",
            "The system's integration and operation do not introduce unacceptable risks to people, property, or the environment within its intended context."]));
}

public sealed record EvaluationSubmissionSummary(
    int Id,
    string RespondentType,
    string RespondentName,
    string Position,
    DateOnly EvaluationDate,
    DateTimeOffset SubmittedAtUtc,
    double? OverallMean,
    string Status,
    EvaluationDetailsPageViewModel? Details = null);

public sealed record EvaluationSubmissionGroups(
    IReadOnlyList<EvaluationSubmissionSummary> Items,
    string? EvaluatorGroup = null,
    string? Query = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Status = null)
{
    public IReadOnlyList<EvaluationSubmissionSummary> ActualUsers => Items.Where(item => item.RespondentType == "actual-user").ToArray();
    public IReadOnlyList<EvaluationSubmissionSummary> ItProfessionals => Items.Where(item => item.RespondentType == "it-professional").ToArray();
}

public sealed record EvaluationDetailsPageViewModel(
    int Id,
    DateTimeOffset SubmittedAtUtc,
    EvaluationInstrument Instrument,
    EvaluationFormViewModel Form);
