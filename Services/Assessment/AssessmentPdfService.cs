namespace MunPath.Services.Assessment;

/// <summary>Renders a saved assessment into a printable PDF report.</summary>
public sealed class AssessmentPdfService
{
    public byte[] Generate(AssessmentReportData data) => AssessmentReportBuilder.Build(data);
}
