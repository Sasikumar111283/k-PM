---
title: "Information Architecture – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/figma_spec.md"
template: "wireframe-reference-template"
---

# Information Architecture – UPACI Platform

## 1. Overview

This document defines the information architecture, site map, and screen hierarchy for the Unified Patient Access & Clinical Intelligence (UPACI) Platform. All screens derive from the 12 use cases (UC-001–UC-012) in [spec.md](.propel/context/docs/spec.md) via [figma_spec.md](.propel/context/docs/figma_spec.md).

**Total Screens:** 23 (SCR-001–SCR-023)
**Total Flows:** 7 (FL-001–FL-007)
**Fidelity:** High
**Breakpoints:** 320px · 768px · 1024px+

---

## 2. Site Map

```text
UPACI – Unified Patient Access & Clinical Intelligence Platform
│
├── [PUBLIC — Unauthenticated]
│   ├── SCR-001  Registration                 UC-001  Patient
│   ├── SCR-002  Email Verification Pending   UC-001  Patient
│   └── SCR-003  Login                        UC-001  All Roles
│
├── [PATIENT PORTAL — Role: Patient]
│   ├── SCR-004  Patient Dashboard             UC-002 UC-003 UC-006
│   ├── SCR-005  Appointment Slot Search       UC-002 UC-007
│   ├── SCR-006  Booking Confirmation          UC-002
│   ├── SCR-007  My Appointments               UC-002 UC-006
│   ├── SCR-008  Intake – AI Chat              UC-004
│   ├── SCR-009  Intake – Manual Form          UC-004
│   ├── SCR-010  Clinical Document Upload      UC-010
│   ├── SCR-011  My Profile                    FR-007
│   └── SCR-012  Waitlist Status               FR-015
│
├── [STAFF PORTAL — Role: Staff]
│   ├── SCR-013  Staff Dashboard               UC-005 UC-008 UC-009
│   ├── SCR-014  Walk-In Booking Form          UC-008
│   ├── SCR-015  Same-Day Queue View           UC-008 UC-009
│   ├── SCR-016  Appointment Detail            UC-009
│   ├── SCR-017  Patient 360° View             UC-011
│   └── SCR-018  Medical Code Verification     UC-012
│
└── [ADMIN PORTAL — Role: Admin]
    ├── SCR-019  Admin Dashboard / Users       FR-002
    ├── SCR-020  User Account Create/Edit      FR-002
    ├── SCR-021  Reminder Configuration        FR-025
    ├── SCR-022  Audit Log Viewer              FR-043 FR-044
    └── SCR-023  AI Agreement Rate Report      FR-042
```

---

## 3. Navigation Structure

### Primary Navigation

| Role | Desktop Pattern | Mobile Pattern | Nav Items |
|------|----------------|---------------|-----------|
| Patient | Left sidebar (240px) | Bottom nav bar | Dashboard · My Appointments · Intake · Documents · Profile |
| Staff | Left sidebar (240px) | Sidebar (hamburger) | Dashboard · Queue · Walk-In · Patient Lookup |
| Admin | Left sidebar (240px) | Sidebar (hamburger) | Users · Reminders · Audit Log · Reports |

### Secondary Navigation

| Pattern | Scope | Screens |
|---------|-------|---------|
| Breadcrumb | Multi-step flows | SCR-005, SCR-008, SCR-009 |
| Step indicator | Booking + Intake | SCR-005 (1/5 … 5/5), SCR-008/009 |
| Tabs | Patient 360° sections | SCR-017 (Vitals / Meds / Diagnoses / Allergies) |
| Tabs | Code verification | SCR-018 (ICD-10 / CPT) |

### Utility Navigation (Header – All authenticated screens)

- User avatar + name
- Role badge (Patient / Staff / Admin)
- Logout action
- Session countdown indicator (appears at 13-min mark)

---

## 4. Screen–Flow Mapping

| Screen | FL-001 | FL-002 | FL-003 | FL-004 | FL-005 | FL-006 | FL-007 |
|--------|--------|--------|--------|--------|--------|--------|--------|
| SCR-001 | Entry | — | — | — | — | — | — |
| SCR-002 | Step | — | — | — | — | — | — |
| SCR-003 | Exit/Entry | — | — | — | — | — | — |
| SCR-004 | — | Entry | Entry | Entry | — | — | — |
| SCR-005 | — | Step | — | — | — | — | — |
| SCR-006 | — | Exit | — | — | — | — | — |
| SCR-007 | — | — | — | — | — | — | — |
| SCR-008 | — | — | Step | — | — | — | — |
| SCR-009 | — | — | Step/Exit | — | — | — | — |
| SCR-010 | — | — | — | Step | — | — | — |
| SCR-012 | — | — | — | — | — | — | — |
| SCR-013 | — | — | — | — | Entry | Entry | — |
| SCR-014 | — | — | — | — | Step | — | — |
| SCR-015 | — | — | — | — | Step | — | — |
| SCR-016 | — | — | — | — | Exit | — | — |
| SCR-017 | — | — | — | Exit | — | Step | — |
| SCR-018 | — | — | — | — | — | Exit | — |
| SCR-019 | — | — | — | — | — | — | Entry/Exit |
| SCR-020 | — | — | — | — | — | — | Step |

---

## 5. Wireframe File Index

| Screen ID | Screen Name | Wireframe File | Priority | Status |
|-----------|-------------|----------------|----------|--------|
| SCR-001 | Registration | `Hi-Fi/wireframe-SCR-001-registration.html` | P0 | Generated |
| SCR-002 | Email Verification Pending | `Hi-Fi/wireframe-SCR-002-email-verification.html` | P0 | Generated |
| SCR-003 | Login | `Hi-Fi/wireframe-SCR-003-login.html` | P0 | Generated |
| SCR-004 | Patient Dashboard | `Hi-Fi/wireframe-SCR-004-patient-dashboard.html` | P0 | Generated |
| SCR-005 | Appointment Slot Search | `Hi-Fi/wireframe-SCR-005-slot-search.html` | P0 | Generated |
| SCR-006 | Booking Confirmation | `Hi-Fi/wireframe-SCR-006-booking-confirmation.html` | P0 | Generated |
| SCR-007 | My Appointments | `Hi-Fi/wireframe-SCR-007-my-appointments.html` | P0 | Generated |
| SCR-008 | Intake – AI Chat | `Hi-Fi/wireframe-SCR-008-intake-ai-chat.html` | P0 | Generated |
| SCR-009 | Intake – Manual Form | `Hi-Fi/wireframe-SCR-009-intake-manual.html` | P0 | Generated |
| SCR-010 | Clinical Document Upload | `Hi-Fi/wireframe-SCR-010-document-upload.html` | P1 | Generated |
| SCR-011 | My Profile | `Hi-Fi/wireframe-SCR-011-profile.html` | P1 | Generated |
| SCR-012 | Waitlist Status | `Hi-Fi/wireframe-SCR-012-waitlist.html` | P1 | Generated |
| SCR-013 | Staff Dashboard | `Hi-Fi/wireframe-SCR-013-staff-dashboard.html` | P0 | Generated |
| SCR-014 | Walk-In Booking Form | `Hi-Fi/wireframe-SCR-014-walkin-booking.html` | P0 | Generated |
| SCR-015 | Same-Day Queue View | `Hi-Fi/wireframe-SCR-015-queue.html` | P0 | Generated |
| SCR-016 | Appointment Detail | `Hi-Fi/wireframe-SCR-016-appointment-detail.html` | P0 | Generated |
| SCR-017 | Patient 360° View | `Hi-Fi/wireframe-SCR-017-patient-360.html` | P1 | Generated |
| SCR-018 | Medical Code Verification | `Hi-Fi/wireframe-SCR-018-code-verification.html` | P1 | Generated |
| SCR-019 | Admin Dashboard | `Hi-Fi/wireframe-SCR-019-admin-dashboard.html` | P0 | Generated |
| SCR-020 | User Account Create/Edit | `Hi-Fi/wireframe-SCR-020-user-account.html` | P0 | Generated |
| SCR-021 | Reminder Configuration | `Hi-Fi/wireframe-SCR-021-reminder-config.html` | P1 | Generated |
| SCR-022 | Audit Log Viewer | `Hi-Fi/wireframe-SCR-022-audit-log.html` | P1 | Generated |
| SCR-023 | AI Agreement Rate Report | `Hi-Fi/wireframe-SCR-023-ai-report.html` | P2 | Generated |

---

## 6. Accessibility Notes

- All screens target WCAG 2.2 Level AA per UXR-201
- Focus management documented in navigation-map.md
- ARIA live regions required on SCR-008 (AI chat) per UXR-204
- Risk badges must use color + icon + text per UXR-205
- Session timeout modal appears at 13-min for all authenticated screens per UXR-604
