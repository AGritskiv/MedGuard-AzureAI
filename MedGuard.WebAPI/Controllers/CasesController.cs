using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedGuard.Application.Interfaces;
using MedGuard.Domain.Entities;

namespace MedGuard.WebAPI.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CasesController : ControllerBase
{
    private readonly IApplicationDbContext _context;
    private readonly IHealthcareAiService _aiService;

    public CasesController(IApplicationDbContext context, IHealthcareAiService aiService)
    {
        _context = context;
        _aiService = aiService;
    }

    public record AnalyzeCaseRequest(
        string PatientCode,
        string RawNotes,
        int Age,
        double SystolicBp,
        double HeartRate,
        double GlucoseLevel,
        double OxygenSaturation
    );

    [HttpPost("analyze")]
    public async Task<IActionResult> AnalyzeCase([FromBody] AnalyzeCaseRequest req, CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var email = User.FindFirstValue(ClaimTypes.Email)!;
        var role = User.FindFirstValue(ClaimTypes.Role)!;

        var aiResult = await _aiService.AnalyzeCaseAsync(
            new ClinicalAnalysisInput(req.RawNotes, req.Age, req.SystolicBp, req.HeartRate, req.GlucoseLevel, req.OxygenSaturation),
            ct);

        var clinicalCase = new ClinicalCase
        {
            PatientCode = req.PatientCode,
            RedactedNotes = aiResult.RedactedNotes,
            DetectedPiiCount = aiResult.DetectedPiiCount,
            MlRiskScore = aiResult.MlRiskScore,
            RiskLevel = aiResult.RiskLevel,
            DataDriftWarning = aiResult.DataDriftWarning,
            ClinicalSummary = aiResult.ClinicalSummary,
            CreatedByUserId = userId
        };

        _context.ClinicalCases.Add(clinicalCase);
        _context.AuditLogs.Add(new AuditLog
        {
            UserEmail = email,
            UserRole = role,
            Action = "ANALYZE_CLINICAL_CASE",
            Details = $"PatientCode={req.PatientCode}; PII_Redacted={aiResult.DetectedPiiCount}; Risk={aiResult.RiskLevel}; Drift={aiResult.DataDriftWarning}"
        });

        await _context.SaveChangesAsync(ct);
        return Ok(clinicalCase);
    }

    [HttpGet]
    public async Task<IActionResult> GetCases()
    {
        var cases = await _context.ClinicalCases
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
        return Ok(cases);
    }

    [Authorize(Roles = "Auditor")]
    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs()
    {
        var logs = await _context.AuditLogs
            .OrderByDescending(l => l.Timestamp)
            .Take(50)
            .ToListAsync();
        return Ok(logs);
    }
}
