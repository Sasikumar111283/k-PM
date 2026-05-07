---
title: "Task 001 – OWASP Middleware, CSP, CSRF, and Server-Side RBAC Enforcement"
task_id: "task_001"
story_id: "us_051"
epic: "EP-010"
layer: "Backend"
status: "Not Started"
estimated_effort_hours: 8
created: "2026-05-07"
---

# Task - task_001

## Requirement Reference
- **User Story:** us_051 — OWASP Top 10 Security Controls
- **Story Location:** .propel/context/tasks/EP-010/us_051/us_051.md
- **Acceptance Criteria:**
  - AC-2: API responses with user-supplied data use safe output encoding for response context.
  - AC-4: `Content-Security-Policy` header is present globally with minimum required directives.
  - AC-5: Anti-forgery validation is enforced for state-changing requests except approved machine-to-machine calls.
  - AC-6: Unauthorized resource access is blocked by server-side authorization with HTTP 403.
- **Requirement Tags:** FR-045, NFR-011
- **Edge Cases:**
  - CSP header is applied globally so new endpoints cannot omit it.
  - Authorization decisions are always server-side and independent of client-edited claims.

## Design References (Frontend Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **UI Impact** | No |
| **Figma URL** | N/A |
| **Wireframe Status** | N/A |
| **Wireframe Type** | N/A |
| **Wireframe Path/URL** | N/A |
| **Screen Spec** | N/A |
| **UXR Requirements** | N/A |
| **Design Tokens** | N/A |

> Security middleware and policy task only; no screen-level UI implementation.

## Applicable Technology Stack
| Layer | Technology | Version |
|-------|------------|---------|
| Backend API | ASP.NET Core (Minimal API + Controllers) | .NET 8 LTS |
| Language | C# | 12 |
| Security Middleware | ASP.NET Core authorization + antiforgery + header middleware | .NET 8 |
| Authentication | JWT bearer + policy authorization | .NET 8 |
| ORM | EF Core + Npgsql | EF Core 8 |
| Database | PostgreSQL | 16.x |
| Frontend Consumer | React SPA | 18.x |
| Mobile | N/A | N/A |

> OWASP controls must be globally enforced, not endpoint-optional.

## AI References (AI Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **AI Impact** | No |
| **AIR Requirements** | N/A |
| **AI Pattern** | N/A |
| **Prompt Template Path** | N/A |
| **Guardrails Config** | N/A |
| **Model Provider** | N/A |

## Mobile References (Mobile Tasks Only)
| Reference Type | Value |
|----------------|-------|
| **Mobile Impact** | No |
| **Platform Target** | N/A |
| **Min OS Version** | N/A |
| **Mobile Framework** | N/A |

## Task Overview
Implement global backend security middleware and policies for OWASP Top 10 controls covering output encoding safety, CSP headers, anti-forgery enforcement, and strict server-side authorization. This task ensures all API routes inherit secure-by-default behavior.

This task owns middleware registration order, policy exceptions for machine-to-machine traffic, and deterministic 403 enforcement for unauthorized resource access.

## Dependent Tasks
- **EP-TECH/us_002/task_001** — Mandatory — baseline middleware pipeline and API host setup.
- **EP-TECH/us_004/task_001** — Mandatory — JWT role and policy authorization infrastructure.

## Impacted Components
| Status | Component / File | Project Layer |
|--------|-----------------|---------------|
| MODIFY | src/PropelIQ.Api/Program.cs | Register and order CSP, anti-forgery, and authorization middleware globally |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/SecurityHeadersMiddleware.cs | Emit CSP header with minimum required directives |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/AuthorizationPolicies.cs | Enforce server-side policy checks and 403 behavior |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/AntiforgeryPolicy.cs | Enforce token validation on POST/PUT/PATCH/DELETE with M2M exception handling |
| MODIFY | src/PropelIQ.Api/Modules/*/Controllers/*.cs | Ensure response serialization path avoids unsafe user-string injection |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/ResourceAccessHandler.cs | Validate ownership and role checks server-side for protected resources |

## Implementation Plan
1. Add global CSP response header middleware with minimum directives from the story.
2. Configure anti-forgery middleware to validate all state-changing requests by default.
3. Define explicit machine-to-machine bypass policy with strict allowlist criteria.
4. Harden authorization handlers for role and ownership checks and return 403 on failures.
5. Ensure API response serialization uses context-safe encoding behavior for user-supplied fields.
6. Add integration checks to verify CSP presence on representative endpoints.
7. Add integration checks for missing/invalid anti-forgery token rejections.
8. Add integration checks that tampered client claims cannot bypass server authorization.

## Current Project State
```text
PropelIQ_CK_AB/
├── .propel/
│   └── context/
│       ├── docs/
│       │   ├── spec.md
│       │   └── design.md
│       └── tasks/
│           └── EP-010/
│               └── us_051/
│                   └── us_051.md
├── src/
│   └── PropelIQ.Api/
│       ├── Program.cs
│       ├── Infrastructure/
│       │   └── Security/
│       └── Modules/
└── README.md
```

> us_051 introduces cross-cutting OWASP middleware hardening for all API endpoints.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | src/PropelIQ.Api/Program.cs | Register global CSP, anti-forgery, and authorization middleware in secure order |
| CREATE | src/PropelIQ.Api/Infrastructure/Security/SecurityHeadersMiddleware.cs | Add `Content-Security-Policy` response header enforcement |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/AuthorizationPolicies.cs | Ensure forbidden responses for role/resource violations |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/AntiforgeryPolicy.cs | Enforce anti-forgery on state-changing endpoints with bounded exceptions |
| MODIFY | src/PropelIQ.Api/Infrastructure/Security/ResourceAccessHandler.cs | Add server-side resource ownership verification |
| MODIFY | src/PropelIQ.Api/Modules/*/Controllers/*.cs | Ensure response output path remains context-safe for user data |

## External References
- https://learn.microsoft.com/aspnet/core/security/anti-request-forgery
- https://owasp.org/www-project-top-ten/
- https://developer.mozilla.org/en-US/docs/Web/HTTP/CSP

## Build Commands
```bash
cd src/PropelIQ.Api
dotnet restore
dotnet build
dotnet test
```

## Implementation Validation Strategy
- [ ] `dotnet build` succeeds for API project.
- [ ] All tested API responses include `Content-Security-Policy` header with minimum directives.
- [ ] POST/PUT/PATCH/DELETE without valid anti-forgery token return HTTP 400 or 403.
- [ ] Approved machine-to-machine calls can pass anti-forgery bypass policy only when explicitly allowed.
- [ ] Unauthorized role or resource access returns HTTP 403 from server-side authorization.
- [ ] Security integration tests confirm client-claim tampering does not bypass authorization.

## Implementation Checklist
- [ ] Add global security header middleware for CSP
- [ ] Enforce anti-forgery validation for state-changing requests
- [ ] Implement strict allowlist policy for machine-to-machine anti-forgery bypass
- [ ] Harden server-side role and resource authorization checks
- [ ] Ensure safe response encoding path for user-supplied content
- [ ] Add integration tests for CSP header presence
- [ ] Add integration tests for anti-forgery rejection and authorization 403 cases
- [ ] Verify middleware order and endpoint coverage across API modules
