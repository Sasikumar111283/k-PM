using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Validators;

/// <summary>
/// Backend schema guard for incoming ICD-10/CPT suggestion payloads.
/// Validates all items in the batch before any DB write is attempted.
/// Schema-invalid items are collected and discarded; the valid remainder proceeds to persistence.
/// </summary>
public static class MedicalCodeSuggestionPayloadValidator
{
    private const decimal MinimumConfidenceFloor = 0.0m;
    private const decimal MaximumConfidenceScore = 1.0m;

    /// <summary>Validate an individual suggestion item and collect failure reasons.</summary>
    public static bool TryValidate(
        MedicalCodeSuggestionItem item,
        out IReadOnlyList<string> failures)
    {
        var errors = new List<string>(4);

        if (!TryParseCodeType(item.CodeType, out _))
        {
            errors.Add($"CodeType '{item.CodeType}' is not a recognized value (ICD10, CPT).");
        }

        if (string.IsNullOrWhiteSpace(item.CodeValue))
        {
            errors.Add("CodeValue is required and cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(item.CodeDescription))
        {
            errors.Add("CodeDescription is required and cannot be empty.");
        }

        if (item.ConfidenceScore < MinimumConfidenceFloor || item.ConfidenceScore > MaximumConfidenceScore)
        {
            errors.Add($"ConfidenceScore {item.ConfidenceScore} is outside the valid range [0.0, 1.0].");
        }

        if (string.IsNullOrWhiteSpace(item.ExtractedTextSnippet))
        {
            errors.Add("ExtractedTextSnippet is required and cannot be empty.");
        }

        failures = errors;
        return errors.Count == 0;
    }

    /// <summary>
    /// Validate the full request container: at least one suggestion, valid document ID.
    /// Returns false with a reason string if the container itself is invalid.
    /// </summary>
    public static bool TryValidateRequest(
        UpsertMedicalCodeSuggestionRequest request,
        Guid patientIdRoute,
        out string? containerFailure)
    {
        if (request.SourceDocumentId == Guid.Empty)
        {
            containerFailure = "SourceDocumentId must be a non-empty GUID.";
            return false;
        }

        if (request.Suggestions is null || request.Suggestions.Count == 0)
        {
            containerFailure = "Request must contain at least one suggestion item.";
            return false;
        }

        if (patientIdRoute == Guid.Empty || string.IsNullOrWhiteSpace(patientIdRoute.ToString()))
        {
            containerFailure = "PatientId route parameter is invalid.";
            return false;
        }

        containerFailure = null;
        return true;
    }

    /// <summary>Parse a code type string from the sidecar payload into the domain enum.</summary>
    public static bool TryParseCodeType(string raw, out MedicalCodeType codeType)
    {
        codeType = MedicalCodeType.ICD10;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        return raw.Trim().ToUpperInvariant() switch
        {
            "ICD10" or "ICD-10" => AssignAndReturn(MedicalCodeType.ICD10, out codeType),
            "CPT" => AssignAndReturn(MedicalCodeType.CPT, out codeType),
            _ => false,
        };
    }

    private static bool AssignAndReturn(MedicalCodeType value, out MedicalCodeType target)
    {
        target = value;
        return true;
    }
}
