-- Guardrail trigger that explicitly blocks row mutation operations.

BEGIN;

CREATE OR REPLACE FUNCTION auditlogs_reject_mutation()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION 'AuditLogs is immutable: % not permitted', TG_OP
        USING ERRCODE = '42501';
END;
$$;

DROP TRIGGER IF EXISTS tr_auditlogs_reject_update ON "AuditLogs";
CREATE TRIGGER tr_auditlogs_reject_update
BEFORE UPDATE ON "AuditLogs"
FOR EACH ROW
EXECUTE FUNCTION auditlogs_reject_mutation();

DROP TRIGGER IF EXISTS tr_auditlogs_reject_delete ON "AuditLogs";
CREATE TRIGGER tr_auditlogs_reject_delete
BEFORE DELETE ON "AuditLogs"
FOR EACH ROW
EXECUTE FUNCTION auditlogs_reject_mutation();

COMMIT;
