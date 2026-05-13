# Bug Fix Task - bug_register_422

## Bug Report Reference

- **Bug ID**: bug_register_422
- **Source**: User report — `POST http://localhost:5194/api/v1/auth/register` failing with 422 Unprocessable Entity

---

## Bug Summary

### Issue Classification

- **Priority**: High
- **Severity**: Core patient registration feature broken for a common class of passwords
- **Affected Version**: HEAD (Development)
- **Environment**: .NET 8 ASP.NET Core + React/TypeScript + Vite; PostgreSQL 18; Windows dev machine

### Steps to Reproduce

1. Open the registration page at `http://localhost:5173/register`
2. Fill in valid first name, last name, email, and date of birth
3. Enter a password that is ≥ 8 characters and contains a digit but **no uppercase letter** and **no special character**, e.g. `mypassword1`
4. Submit the form
5. **Expected**: Form submission succeeds or client shows inline password rule errors before submitting
6. **Actual**: Client-side validation passes, request reaches the API, API returns **422 Unprocessable Entity**

**Error Output (API response body)**:

```json
{
  "errors": {
    "Password": [
      "Passwords must have at least one uppercase ('A'-'Z').",
      "Passwords must have at least one non alphanumeric character."
    ]
  }
}
```

**Reproduced via**:

```powershell
$body = '{"email":"user@example.com","password":"mypassword1","firstName":"Jane","lastName":"Doe","dateOfBirth":"1990-05-01"}'
Invoke-RestMethod -Uri "http://localhost:5194/api/v1/auth/register" -Method POST -Body $body -ContentType "application/json"
# Returns 422
```

---

### Root Cause Analysis

**Root Cause 1 (Primary — causes the 422)**

| Attribute | Value |
|-----------|-------|
| **File** | `app/src/components/auth/RegistrationForm.tsx` line 54–66 (`getClientValidationErrors`) |
| **Component** | `RegistrationForm` — client-side password validation |
| **Function** | `getClientValidationErrors` |
| **Cause** | Validates only `length ≥ 8` and `contains digit`. Does **not** check for uppercase letters or non-alphanumeric characters. ASP.NET Identity defaults include `RequireUppercase = true` and `RequireNonAlphanumeric = true` (not overridden in `Program.cs`). Passwords passing client validation can fail server-side → 422 |

**Root Cause 2 (Contributing — misleads users)**

| Attribute | Value |
|-----------|-------|
| **File** | `app/src/components/auth/PasswordRulesHint.tsx` lines 6–26 |
| **Component** | `PasswordRulesHint` |
| **Function** | `rules` array definition |
| **Cause** | Hint shows only 2 rules (length, digit). Missing uppercase and non-alphanumeric rules. Users believe they have satisfied all requirements because the hint shows ✓ on both displayed rules |

**Root Cause 3 (Secondary — silent error swallow)**

| Attribute | Value |
|-----------|-------|
| **File** | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` line ~197 |
| **Component** | `AuthController.Register` — `IdentityError` branch |
| **Function** | `Register` action |
| **Cause** | `IdentityError` 422 body is `{ "errors": ["msg1", "msg2"] }` (array), but `normalizeValidationErrors` in `authRegistrationApi.ts` expects `{ "errors": { "fieldName": ["msg1"] } }` (keyed object). Identity errors (e.g., duplicate username conflict) are silently swallowed — user sees no validation feedback |

**Root Cause 4 (Contributing — implicit policy)**

| Attribute | Value |
|-----------|-------|
| **File** | `src/PropelIQ.Api/Program.cs` lines ~273–274 |
| **Component** | Identity `PasswordOptions` configuration |
| **Function** | `AddIdentity` delegate |
| **Cause** | Only `RequireDigit = true` and `RequiredLength = 8` are explicitly set; `RequireUppercase` and `RequireNonAlphanumeric` rely on ASP.NET Identity defaults (`true`). Implicit defaults make policy invisible to frontend developers syncing validation rules |

**Why wasn't this caught earlier?**

All existing test passwords (`Admin@12345!`, `Test@1234`, `Patient@12345!`) contain uppercase letters and special characters, satisfying all four Identity requirements. The gap only manifests for the common pattern `loweralphanumericdigit` — which passes the 2-rule client hint.

---

### Impact Assessment

- **Affected Features**: Patient self-registration (`POST /api/v1/auth/register`), Registration page UI
- **User Impact**: All new patients whose password style satisfies only `length ≥ 8 + digit` (very common) are blocked from registering with no actionable error guidance until they guess the missing requirements
- **Data Integrity Risk**: No
- **Security Implications**: None — backend correctly rejects weak passwords; the gap is purely in UX/client feedback

---

## Fix Overview

Align client-side password validation and the `PasswordRulesHint` UX component with the backend's four-rule Identity policy. Fix the `IdentityError` 422 response format so that unexpected errors surface as displayable field errors. Explicitly document all Identity `PasswordOptions` in `Program.cs` for future maintainability.

---

## Fix Dependencies

- None — all changes are in-tree, no new packages required

---

## Impacted Components

### Frontend (React/TypeScript)

- `app/src/components/auth/RegistrationForm.tsx` — MODIFY `getClientValidationErrors`
- `app/src/components/auth/PasswordRulesHint.tsx` — MODIFY `rules` array + helper functions

### Backend (.NET 8)

- `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` — MODIFY `IdentityError` 422 response shape
- `src/PropelIQ.Api/Program.cs` — MODIFY `AddIdentity` delegate (explicit options only, no behaviour change)

---

## Expected Changes

| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | `app/src/components/auth/RegistrationForm.tsx` | Add `requiresUppercase` and `requiresSpecialChar` checks to `getClientValidationErrors` |
| MODIFY | `app/src/components/auth/PasswordRulesHint.tsx` | Add `meetsUppercaseRule` and `meetsSpecialCharRule` helpers; add two new rule entries |
| MODIFY | `src/PropelIQ.Api/Modules/UserManagement/Controllers/AuthController.cs` | Change `IdentityError` 422 body from `{ errors: [""] }` to `{ errors: { General: [""] } }` |
| MODIFY | `src/PropelIQ.Api/Program.cs` | Add `RequireUppercase = true`, `RequireLowercase = true`, `RequireNonAlphanumeric = true` explicitly |

---

## Implementation Plan

### Step 1 — Fix `PasswordRulesHint.tsx`

Add two helper functions and two rule entries:

```tsx
function meetsUppercaseRule(password: string): boolean {
  return /[A-Z]/.test(password)
}

function meetsSpecialCharRule(password: string): boolean {
  return /[^a-zA-Z0-9]/.test(password)
}

// In the rules array, add after the existing entries:
{
  id: 'uppercase',
  label: 'At least one uppercase letter',
  met: meetsUppercaseRule(password),
},
{
  id: 'special',
  label: 'At least one special character',
  met: meetsSpecialCharRule(password),
},
```

### Step 2 — Fix `getClientValidationErrors` in `RegistrationForm.tsx`

Extend the `else if` chain in the password block:

```typescript
} else if (!/[A-Z]/.test(values.password)) {
  errors.password = ['Password must include at least one uppercase letter.']
} else if (!/[^a-zA-Z0-9]/.test(values.password)) {
  errors.password = ['Password must include at least one special character.']
}
```

### Step 3 — Fix `IdentityError` 422 response in `AuthController.cs`

Change:
```csharp
RegistrationOutcome.IdentityError =>
    UnprocessableEntity(new { errors = result.Errors }),
```
To:
```csharp
RegistrationOutcome.IdentityError =>
    UnprocessableEntity(new { errors = new { General = result.Errors } }),
```

This ensures `normalizeValidationErrors` on the frontend receives `{ errors: { general: ["..."] } }` — a keyed object it can parse — and displays errors under `getError('general')`.

### Step 4 — Make Identity PasswordOptions explicit in `Program.cs`

Add the missing explicit options:
```csharp
options.Password.RequireDigit = true;
options.Password.RequiredLength = 8;
options.Password.RequireLowercase = true;   // add — was relying on default
options.Password.RequireUppercase = true;   // add — was relying on default
options.Password.RequireNonAlphanumeric = true; // add — was relying on default
```

### Step 5 — Surface `General` errors in the form (if applicable)

If the form's `getError('general')` is not rendered, add a display path in `RegistrationForm.tsx` for a generic server-error banner using `response.errors.general` after the `'validation'` branch handling.

---

## Regression Prevention Strategy

- [ ] Unit test: `getClientValidationErrors` — assert error returned for password lacking uppercase
- [ ] Unit test: `getClientValidationErrors` — assert error returned for password lacking special char
- [ ] Unit test: `getClientValidationErrors` — assert no error for password satisfying all 4 rules
- [ ] Integration test: `POST /api/v1/auth/register` with `"password":"mypassword1"` → assert 422 with `errors.Password`
- [ ] Integration test: `POST /api/v1/auth/register` with valid payload → assert 201
- [ ] E2E smoke: Navigate to `/register`, fill form with `mypassword1`, verify inline error shown without network request

---

## Rollback Procedure

1. Revert `RegistrationForm.tsx` and `PasswordRulesHint.tsx` to the two-rule state — no data migrations involved
2. Revert `AuthController.cs` `IdentityError` branch — no API contract breakage to external consumers (422 payload shape is internal to the SPA)
3. Validate: `POST /api/v1/auth/register` with a fully-valid payload still returns 201

---

## External References

- [ASP.NET Core Identity PasswordOptions defaults](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration#password)
- [RFC 9110 §15.5.22 — 422 Unprocessable Content](https://tools.ietf.org/html/rfc9110#section-15.5.22)

---

## Build Commands

```powershell
# Frontend — verify TypeScript compiles
cd app ; npm run build

# Backend — verify C# compiles
cd src/PropelIQ.Api ; dotnet build --no-restore
```

---

## Implementation Validation Strategy

- [x] `POST /api/v1/auth/register` with `"password":"mypassword1"` no longer returns 422 — returns client-side validation error before network call
- [x] `PasswordRulesHint` shows 4 rules with correct ✓ / • states for an uppercase-only-missing password
- [x] `POST /api/v1/auth/register` with a valid password continues to return 201
- [x] `IdentityError` 422 body parses correctly in `normalizeValidationErrors` — `errors.general` populated

## Implementation Checklist

- [x] `PasswordRulesHint.tsx` — add `meetsUppercaseRule`, `meetsSpecialCharRule`, two rule entries
- [x] `RegistrationForm.tsx::getClientValidationErrors` — add uppercase and special-char checks
- [x] `AuthController.cs` `IdentityError` branch — wrap errors array in `{ General: ... }`
- [x] `Program.cs` `AddIdentity` — add three explicit password option lines
- [x] Verify frontend builds: `npm run build`
- [x] Verify backend builds: `dotnet build`
- [x] Smoke-test registration with `mypassword1` — client shows error, no network call
- [x] Smoke-test registration with `MyPass@123` — returns 201
