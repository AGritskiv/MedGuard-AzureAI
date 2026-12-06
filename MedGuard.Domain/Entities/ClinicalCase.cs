namespace MedGuard.Domain.Entities;

public class ClinicalCase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PatientCode { get; set; } = string.Empty;
    public string RedactedNotes { get; set; } = string.Empty;
    public int DetectedPiiCount { get; set; }
    public double MlRiskScore { get; set; }
    public string RiskLevel { get; set; } = "Low";
    public bool DataDriftWarning { get; set; }
    public string ClinicalSummary { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
