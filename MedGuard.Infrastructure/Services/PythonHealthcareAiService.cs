using System.Net.Http.Json;
using MedGuard.Application.Interfaces;

namespace MedGuard.Infrastructure.Services;

public class PythonHealthcareAiService : IHealthcareAiService
{
    private readonly HttpClient _httpClient;

    public PythonHealthcareAiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ClinicalAnalysisResult> AnalyzeCaseAsync(ClinicalAnalysisInput input, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            raw_notes = input.RawNotes,
            age = input.Age,
            systolic_bp = input.SystolicBp,
            heart_rate = input.HeartRate,
            glucose_level = input.GlucoseLevel,
            oxygen_saturation = input.OxygenSaturation
        };

        var response = await _httpClient.PostAsJsonAsync("/analyze-clinical", payload, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ClinicalAnalysisResult>(cancellationToken: cancellationToken);
        return result ?? throw new InvalidOperationException("Empty response from Healthcare AI service.");
    }
}
