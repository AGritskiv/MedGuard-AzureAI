namespace MedGuard.Application.Interfaces;

public record ClinicalAnalysisInput(
    string RawNotes,
    int Age,
    double SystolicBp,
    double HeartRate,
    double GlucoseLevel,
    double OxygenSaturation
);

public record ClinicalAnalysisResult(
    string RedactedNotes,
    int DetectedPiiCount,
    double MlRiskScore,
    string RiskLevel,
    bool DataDriftWarning,
    string ClinicalSummary
);

public interface IHealthcareAiService
{
    Task<ClinicalAnalysisResult> AnalyzeCaseAsync(ClinicalAnalysisInput input, CancellationToken cancellationToken = default);
}
