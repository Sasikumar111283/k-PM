-- Enforce append-only access model for AuditLogs.
-- Runtime role: audit_writer can only INSERT + SELECT; UPDATE/DELETE are denied.

BEGIN;

REVOKE ALL ON TABLE "AuditLogs" FROM PUBLIC;

GRANT SELECT, INSERT ON TABLE "AuditLogs" TO audit_writer;

REVOKE UPDATE, DELETE, TRUNCATE ON TABLE "AuditLogs" FROM audit_writer;

COMMIT;
