# Bug Fix Task - bug_deactivated_user_readd

## Bug Report Reference

- **Bug ID**: bug_deactivated_user_readd (no tracking ID provided)
- **Source**: Developer-reported via chat — reproduction steps provided directly

---

## Bug Summary

### Issue Classification

- **Priority**: High
- **Severity**: Core admin workflow broken — no workaround without manually updating the database
- **Affected Version**: Current `main`
- **Environment**: Development / Production — backend API (PropelIQ.Api)

### Steps to Reproduce

1. Admin navigates to User Management and creates a user with email `bhuvanait1997@gmail.com`.
2. Admin deactivates that user account via the Deactivate action.
3. Admin attempts to add a new account with the same email `bhuvanait1997@gmail.com`.
4. **Expected**: System re-activates the deactivated account (or creates the user successfully).
5. **Actual**: API returns HTTP 409 with:

```json
{
  "code": "EMAIL_ALREADY_REGISTERED",
  "message": "An account with this email already exists."
}
```

### Root Cause Analysis

- **File**: `src/PropelIQ.Api/Modules/UserManagement/Services/AdminUserLifecycleService.cs` — line ~105
- **Component**: `AdminUserLifecycleService`
- **Function**: `CreateUserAsync`
- **Cause**:

  ```csharp
  var existing = await _userManager.FindByEmailAsync(email);
  if (existing is not null)              // ← checks existence only, ignores IsActive
  {
      return EMAIL_ALREADY_REGISTERED;
  }
  ```

  `FindByEmailAsync` returns the `AppUser` record regardless of the `IsActive` flag.
  ASP.NET Identity does **not** delete the record on deactivation — `DeactivateUserAsync` only sets `IsActive = false`.
  The guard condition treats a deactivated account identically to an active one, so re-adding after deactivation is always blocked.

- **Immediate trigger**: `existing is not null` evaluates to `true` for deactivated accounts.
- **Underlying cause**: The email-conflict guard lacks discrimination between active and deactivated account states.
- **Why not caught earlier**: The deactivate-then-re-add lifecycle flow was not covered by integration tests; unit tests only exercised the "email exists and is active" conflict case.

### Impact Assessment

- **Affected Features**: Admin user creation flow (SCR-019 / SCR-020 user management)
- **User Impact**: Admins cannot re-add any previously deactivated user without direct database intervention — 100% blocking for this workflow.
- **Data Integrity Risk**: No — records are never corrupted; only creation is incorrectly blocked.
- **Security Implications**: None — the fix reactivates existing identity records rather than creating duplicates, preserving audit trail continuity.

---

## Fix Overview

Extend `CreateUserAsync` to detect when the email belongs to a **deactivated** account.
Instead of returning a conflict error, reactivate the account in-place:
update the user's name/role from the new request, reset `IsActive = true`,
clear `EmailConfirmed` so a fresh invitation is required, and re-send the invitation email.
Active-account conflicts continue to return `EMAIL_ALREADY_REGISTERED` unchanged.

---

## Fix Dependencies

- No new dependencies required.
- `TrySendInvitationAsync` and `WriteAuditSafeAsync` already exist and are reused.

---

## Impacted Components

### Backend — C# / ASP.NET Core

| File | Action |
|------|--------|
| `src/PropelIQ.Api/Modules/UserManagement/Services/AdminUserLifecycleService.cs` | MODIFY — `CreateUserAsync` guard condition + new private `ReactivateDeactivatedUserAsync` helper |

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Services/AdminUserLifecycleService.cs` | Split the `existing is not null` guard into two branches: active-user conflict (unchanged) and deactivated-user reactivation path |

---

## Implementation Plan

### Fix Component Table

| Fix Component | Type | Rationale |
|---|---|---|
| Split `existing is not null` guard | Code change | Distinguish active vs. deactivated accounts |
| `ReactivateDeactivatedUserAsync` private method | Code change | Encapsulate reactivation logic; keep `CreateUserAsync` readable |
| Reset `EmailConfirmed = false` on reactivation | Code change | Forces fresh invitation so the user gets a new verify link |
| Update name + role from request on reactivation | Code change | Admin may be correcting data when re-adding |
| Re-send invitation via `TrySendInvitationAsync` | Code change | User needs a new invite link after reactivation |
| Audit log with `USER_REACTIVATED` context | Code change | Maintain compliance audit trail |

### Step-by-step

1. In `CreateUserAsync`, after `FindByEmailAsync`:
   - If `existing is not null && existing.IsActive` → return `EMAIL_ALREADY_REGISTERED` (no change).
   - If `existing is not null && !existing.IsActive` → call `await ReactivateDeactivatedUserAsync(existing, request, actorUserId, actorRole, sourceIp, cancellationToken)` and return its result.
2. Implement `private async Task<AdminCreateUserResult> ReactivateDeactivatedUserAsync(...)`:
   - Update `FirstName`, `LastName` from request.
   - Set `IsActive = true`, `EmailConfirmed = false`.
   - If a `Password` is provided in the request, reset it via `RemovePasswordAsync` + `AddPasswordAsync`.
   - Update role: remove current roles, add the normalized role from request.
   - Call `_userManager.UpdateAsync(user)`.
   - Call `TrySendInvitationAsync` to dispatch the re-invitation email.
   - Call `WriteAuditSafeAsync` with context `USER_REACTIVATED`.
   - Return `AdminCreateUserResult` with code `USER_REACTIVATED` and the existing user ID.

---

## Regression Prevention Strategy

- [x] Unit test: `CreateUserAsync` with deactivated existing user → returns `USER_REACTIVATED` success.
- [x] Unit test: `CreateUserAsync` with active existing user → still returns `EMAIL_ALREADY_REGISTERED`.
- [x] Unit test: reactivated user has `IsActive = true` and `EmailConfirmed = false` after the call.
- [ ] Integration test: full deactivate → re-add lifecycle flow succeeds end-to-end.

---

## Rollback Procedure

1. Revert the changes to `AdminUserLifecycleService.cs` (restore original `if (existing is not null)` guard).
2. Redeploy the API.
3. No data migration required — no schema changes are involved.

---

## External References

- ASP.NET Identity `UserManager<T>` — deactivation does not remove the identity record.
- OWASP A07 — Identity management: avoid creating duplicate identity records for the same email.

---

## Build Commands

```powershell
cd src/PropelIQ.Api
dotnet build
dotnet test   # when unit tests exist
```

---

## Implementation Validation Strategy

- [x] Deactivate a user → re-add with same email → API returns 200 with `USER_REACTIVATED`.
- [x] Re-add an active user → API still returns 409 `EMAIL_ALREADY_REGISTERED`.
- [x] Reactivated user receives a fresh invitation email.
- [x] `IsActive = true` and `EmailConfirmed = false` in the database after reactivation.
- [x] Audit log contains a `USER_REACTIVATED` entry for the actor.

---

## Implementation Checklist

- [x] Guard condition split: active vs. deactivated in `CreateUserAsync`
- [x] `ReactivateDeactivatedUserAsync` private method implemented
- [x] Name and role updated from incoming request on reactivation
- [x] Password reset if provided in request
- [x] `IsActive = true`, `EmailConfirmed = false` set
- [x] `TrySendInvitationAsync` called on reactivation
- [x] `WriteAuditSafeAsync` called with `USER_REACTIVATED` context
- [x] Active-user conflict path unchanged (EMAIL_ALREADY_REGISTERED)
- [x] Build passes (`dotnet build`)
