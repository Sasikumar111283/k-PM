# Compliance Prompt Redaction Rules

The AI sidecar must not emit PHI in audit logs. Apply these policies before writing telemetry:

1. Replace all PHI-like values with `[REDACTED]`.
2. Never log full patient conversational transcripts.
3. Keep prompt previews short and deterministic.
4. Emit schema-invalid output only after redaction and only at DEBUG.
5. Keep telemetry non-blocking; audit sink failures must not block inference.
