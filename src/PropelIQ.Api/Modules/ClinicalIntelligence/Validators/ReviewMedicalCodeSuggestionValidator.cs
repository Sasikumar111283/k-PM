using PropelIQ.Api.Modules.ClinicalIntelligence.Contracts;
using PropelIQ.Api.Modules.ClinicalIntelligence.Enums;

namespace PropelIQ.Api.Modules.ClinicalIntelligence.Validators;

/// <summary>
/// Validates the review-action request payload before any DB interaction.
/// Guards against missing substitute code on Substituted actions and enforces
/// action enum membership. Phase 1: no online ICD-10/CPT format gate.
/// </summary>
public static class ReviewMedicalCodeSuggestionValidator
{
    private const int MaxRejectReasonLength = 1024;
    private const int MaxSubstituteCodeLength = 64;

    /// <summary>
    /// Validates the review request and parses the action enum.
    /// Returns false and a human-readable <paramref name="failure"/> message when invalid.
    /// </summary>
    public static bool TryValidate(
        ReviewMedicalCodeSuggestionRequest request,
        out StaffCodeAction parsedAction,
        out string? failure)
    {
        parsedAction = default;
        failure = null;

        if (string.IsNullOrWhiteSpace(request.Action))
        {
            failure = "Action is required.";
            return false;
        }

        if (!TryParseAction(request.Action, out parsedAction))
        {
            failure = $"Action '{request.Action}' is not valid. Accepted values: Accepted, Rejected, Substituted.";
            return false;
        }

        if (parsedAction == StaffCodeAction.Pending)
        {
            failure = "Action cannot be reset to Pending via the review endpoint.";
            return false;
        }

        if (parsedAction == StaffCodeAction.Substituted)
        {
            if (string.IsNullOrWhiteSpace(request.SubstituteCode))
            {
                failure = "SubstituteCode is required when Action is Substituted.";
                return false;
            }

            if (request.SubstituteCode.Length > MaxSubstituteCodeLength)
            {
                failure = $"SubstituteCode must not exceed {MaxSubstituteCodeLength} characters.";
                return false;
            }
        }

        if (parsedAction != StaffCodeAction.Rejected && !string.IsNullOrWhiteSpace(request.RejectReason))
        {
            failure = "RejectReason is only accepted when Action is Rejected.";
            return false;
        }

        if (request.RejectReason is not null && request.RejectReason.Length > MaxRejectReasonLength)
        {
            failure = $"RejectReason must not exceed {MaxRejectReasonLength} characters.";
            return false;
        }

        return true;
    }

    private static bool TryParseAction(string raw, out StaffCodeAction action)
    {
        action = raw.Trim().ToUpperInvariant() switch
        {
            "ACCEPTED"    => StaffCodeAction.Accepted,
            "REJECTED"    => StaffCodeAction.Rejected,
            "SUBSTITUTED" => StaffCodeAction.Substituted,
            _             => (StaffCodeAction)(-1)
        };

        return (int)action >= 0;
    }
}
