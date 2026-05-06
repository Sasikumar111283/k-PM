---
title: "Navigation Map – Unified Patient Access & Clinical Intelligence Platform"
version: "1.0"
date: "2026-05-06"
status: "Draft"
source: ".propel/context/docs/figma_spec.md Section 11 (FL-XXX flows)"
---

# Navigation Map – UPACI Platform

## Cross-Screen Navigation Index

All navigation links between wireframes are wired per FL-XXX prototype flows defined in [figma_spec.md](.propel/context/docs/figma_spec.md).

---

## FL-001: Patient Registration & Login

| Screen | Element | Action | Target Screen | Wireframe Link |
|--------|---------|--------|---------------|----------------|
| SCR-001 | "Create account" submit button | click | SCR-002 (success) / SCR-001 error state | `wireframe-SCR-002-email-verification.html` |
| SCR-002 | Email verified (link click simulation) | click | SCR-003 | `wireframe-SCR-003-login.html` |
| SCR-002 | "Resend verification email" | click | SCR-002 (resend state) | self |
| SCR-003 | "Sign in" button | click | SCR-004 (Patient) / SCR-013 (Staff) / SCR-019 (Admin) | `wireframe-SCR-004-patient-dashboard.html` |
| SCR-003 | "Create account" link | click | SCR-001 | `wireframe-SCR-001-registration.html` |

---

## FL-002: Patient Appointment Booking

| Screen | Element | Action | Target Screen | Wireframe Link |
|--------|---------|--------|---------------|----------------|
| SCR-004 | "Book Appointment" button | click | SCR-005 | `wireframe-SCR-005-slot-search.html` |
| SCR-005 | "Join Waitlist" CTA (no slots) | click | SCR-012 | `wireframe-SCR-012-waitlist.html` |
| SCR-005 | "Confirm Booking" submit | click | SCR-006 | `wireframe-SCR-006-booking-confirmation.html` |
| SCR-005 | "Back" stepper | click | SCR-004 | `wireframe-SCR-004-patient-dashboard.html` |
| SCR-006 | "Back to Dashboard" | click | SCR-004 | `wireframe-SCR-004-patient-dashboard.html` |
| SCR-006 | "View My Appointments" | click | SCR-007 | `wireframe-SCR-007-my-appointments.html` |

---

## FL-003: Patient Intake

| Screen | Element | Action | Target Screen | Wireframe Link |
|--------|---------|--------|---------------|----------------|
| SCR-004 | "Complete Intake" on appt card | click | SCR-008 | `wireframe-SCR-008-intake-ai-chat.html` |
| SCR-008 | "Switch to Manual Form" toggle | click | SCR-009 | `wireframe-SCR-009-intake-manual.html` |
| SCR-008 | Submit intake (AI mode) | click | SCR-004 (success toast) | `wireframe-SCR-004-patient-dashboard.html` |
| SCR-009 | "Switch to AI Mode" toggle | click | SCR-008 | `wireframe-SCR-008-intake-ai-chat.html` |
| SCR-009 | "Submit Intake" button | click | SCR-004 (success toast) | `wireframe-SCR-004-patient-dashboard.html` |
| SCR-009 | "Back" | click | SCR-004 | `wireframe-SCR-004-patient-dashboard.html` |

---

## FL-004: Clinical Document Upload

| Screen | Element | Action | Target Screen | Wireframe Link |
|--------|---------|--------|---------------|----------------|
| SCR-004 | "Upload Documents" nav/card | click | SCR-010 | `wireframe-SCR-010-document-upload.html` |
| SCR-010 | "View 360° Profile" (success) | click | SCR-017 | `wireframe-SCR-017-patient-360.html` |
| SCR-010 | "Back to Dashboard" | click | SCR-004 | `wireframe-SCR-004-patient-dashboard.html` |

---

## FL-005: Staff Walk-In & Queue Management

| Screen | Element | Action | Target Screen | Wireframe Link |
|--------|---------|--------|---------------|----------------|
| SCR-013 | "Walk-In Booking" button | click | SCR-014 | `wireframe-SCR-014-walkin-booking.html` |
| SCR-013 | "View Queue" button | click | SCR-015 | `wireframe-SCR-015-queue.html` |
| SCR-014 | Submit walk-in | click | SCR-015 | `wireframe-SCR-015-queue.html` |
| SCR-014 | "Cancel" | click | SCR-013 | `wireframe-SCR-013-staff-dashboard.html` |
| SCR-015 | "Mark Arrived" button | click | SCR-016 (check-in confirm modal) | `wireframe-SCR-016-appointment-detail.html` |
| SCR-015 | "Back to Dashboard" | click | SCR-013 | `wireframe-SCR-013-staff-dashboard.html` |
| SCR-016 | "Confirm Arrival" | click | SCR-016 (Arrived state) | self |
| SCR-016 | "View 360° Profile" | click | SCR-017 | `wireframe-SCR-017-patient-360.html` |

---

## FL-006: Staff 360° View & Code Verification

| Screen | Element | Action | Target Screen | Wireframe Link |
|--------|---------|--------|---------------|----------------|
| SCR-013 | Patient name link in appt table | click | SCR-017 | `wireframe-SCR-017-patient-360.html` |
| SCR-017 | "Review Codes" tab | click | SCR-018 | `wireframe-SCR-018-code-verification.html` |
| SCR-017 | "Back to Dashboard" | click | SCR-013 | `wireframe-SCR-013-staff-dashboard.html` |
| SCR-018 | Accept / Reject / Substitute actions | click | SCR-018 (updated state) | self |
| SCR-018 | "Back to 360° View" | click | SCR-017 | `wireframe-SCR-017-patient-360.html` |

---

## FL-007: Admin User Management

| Screen | Element | Action | Target Screen | Wireframe Link |
|--------|---------|--------|---------------|----------------|
| SCR-019 | "Add User" button | click | SCR-020 (Create mode) | `wireframe-SCR-020-user-account.html` |
| SCR-019 | User row "Edit" action | click | SCR-020 (Edit mode) | `wireframe-SCR-020-user-account.html` |
| SCR-019 | "Audit Log" nav item | click | SCR-022 | `wireframe-SCR-022-audit-log.html` |
| SCR-019 | "Reminders" nav item | click | SCR-021 | `wireframe-SCR-021-reminder-config.html` |
| SCR-019 | "AI Reports" nav item | click | SCR-023 | `wireframe-SCR-023-ai-report.html` |
| SCR-020 | "Save" button | click | SCR-019 (success toast) | `wireframe-SCR-019-admin-dashboard.html` |
| SCR-020 | "Cancel" | click | SCR-019 | `wireframe-SCR-019-admin-dashboard.html` |
| SCR-020 | "Deactivate" → Confirm modal | click | SCR-019 (updated list) | `wireframe-SCR-019-admin-dashboard.html` |

---

## Global Navigation

| Element | Present On | Action | Target |
|---------|-----------|--------|--------|
| "Patient Access" logo | All screens | click | Role dashboard |
| Logout button (header) | All authenticated | click | SCR-003 |
| Session timeout warning modal "Stay Signed In" | All authenticated | click | Current screen (session reset) |
| Session timeout warning modal "Save & Sign Out" | All authenticated | click | SCR-003 |

---

## Dead-End Screens

| Screen | Reason | Exit Path |
|--------|--------|-----------|
| SCR-002 | Awaiting email verification — user acts externally | Back to SCR-003 via link; or verify email externally |
| SCR-006 | Confirmation terminal — flow complete | "Back to Dashboard" CTA exits to SCR-004 |
| SCR-012 | Waitlist status — passive view | "Back to Dashboard" CTA exits to SCR-004 |
| SCR-023 | Report view — read only | Nav sidebar back to SCR-019 |
