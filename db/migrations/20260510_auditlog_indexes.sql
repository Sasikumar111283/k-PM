-- Index set for SCR-022 filters: date range, actor role, action, and entity lookup.

BEGIN;

CREATE INDEX IF NOT EXISTS "IX_AuditLogs_Timestamp_Desc"
    ON "AuditLogs" ("Timestamp" DESC);

CREATE INDEX IF NOT EXISTS "IX_AuditLogs_ActorRole_Action_Timestamp"
    ON "AuditLogs" ("ActorRole", "Action", "Timestamp" DESC);

CREATE INDEX IF NOT EXISTS "IX_AuditLogs_EntityId_Timestamp"
    ON "AuditLogs" ("EntityId", "Timestamp" DESC);

COMMIT;
