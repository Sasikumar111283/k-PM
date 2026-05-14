---
id: bug_appointment_type_dropdown_001
title: Fix Missing Appointment Type Options in Dropdown
severity: High
status: Ready for Implementation
created: 2026-05-13
tags:
  - booking-flow
  - scr-005-alignment
  - frontend
  - backend
  - data-contract
---

## Executive Summary

**Bug Report:** User cannot find multiple appointment type options in the appointment type dropdown on the booking page (SCR-005). The dropdown currently only shows "In-person" and "Telehealth," but the Figma wireframe specifies 5 specific appointment types: General Check-up, Follow-up, Dermatology, Cardiology, and Telehealth.

**Root Cause:** The backend `AppointmentType` enum is underdeveloped with only 2 values (InPerson=0, Telehealth=1) instead of the 5 types required by the wireframe. This cascades to the frontend type definition and dropdown rendering.

**Impact:** Patients cannot select specific appointment types as designed. The booking flow violates SCR-005 wireframe specification.

**Priority:** High - Core booking feature functionality misaligned with design spec and blocks patient workflow personalization.

---

## Issue Reproduction & Verification

### Reproduction Steps

1. Navigate to SCR-005 "Book an Appointment" page
2. Scroll to "Appointment details" section
3. Click on "Appointment type" dropdown
4. **Expected:** See options: General Check-up, Follow-up, Dermatology, Cardiology, Telehealth
5. **Actual:** See only: In-person, Telehealth

### Environment

- **Wireframe Reference:** `file:///D:/PropelIQ_CK_AB/.propel/context/wireframes/Hi-Fi/wireframe-SCR-005-slot-search.html`
- **Frontend Component:** `app/src/components/booking/SlotSearchForm.tsx` (lines 41-52)
- **Backend Enum:** `src/PropelIQ.Api/Modules/Scheduling/Enums/AppointmentType.cs` (lines 1-8)
- **Frontend Type:** `app/src/types/slotSearch.ts` (line 1: `type AppointmentTypeCode = 0 | 1`)

### Error Evidence

**Backend Enum (Current):**
```csharp
public enum AppointmentType
{
    InPerson = 0,
    Telehealth = 1
}
```

**Frontend Type (Current):**
```typescript
export type AppointmentTypeCode = 0 | 1
```

**Frontend Dropdown (Current):**
```jsx
<option value="0">In-person</option>
<option value="1">Telehealth</option>
```

**Wireframe Specification (Expected):**
```html
<option selected>General Check-up</option>
<option>Follow-up</option>
<option>Dermatology</option>
<option>Cardiology</option>
<option>Telehealth</option>
```

---

## Root Cause Analysis

### Immediate Trigger
The dropdown renders options directly from the `<select>` element's `<option>` children in `SlotSearchForm.tsx`, which currently hardcodes only 2 values.

### Underlying Cause
1. **Incomplete Backend Enum:** The `AppointmentType` enum in the backend was initially designed with only 2 types (binary: in-person vs. telehealth) instead of 5 specific appointment categories.
2. **Frontend Type Mismatch:** The TypeScript type `AppointmentTypeCode` restricts to `0 | 1`, preventing use of higher enum values (2, 3, 4) even if backend were extended.
3. **Missing Data Contract Sync:** No process ensured wireframe requirements were reflected in the backend enum before frontend implementation.

### Why Not Caught Earlier
- Wireframe was designed with 5 types but backend enum implementation was deferred
- Frontend implementation proceeded with assumption of only 2 types without verifying against wireframe
- Code review likely missed the enum cardinality marity (5 types in wireframe vs. 2 in code)

### Affected Components
- **Backend:** `AppointmentType` enum impacts SlotSearchRequest validation and database schema
- **Frontend:** `SlotSearchForm`, `SlotSearchFilters`, `AppointmentTypeCode` type
- **Contracts:** `SlotSearchRequest` (Scheduling module)
- **Database:** Any queries filtering or indexing by `AppointmentType`

---

## Impact Assessment

### User Impact
- **Affected Feature:** Appointment type selection in booking flow (Step 1 of 5)
- **Affected Workflows:** All patient-initiated appointment bookings
- **Estimated Users:** All patients attempting to book specific appointment types (e.g., "I need a dermatology appointment")

### Business Impact
- Patients cannot specify appointment specialty, reducing booking conversion and increasing support tickets
- Violates SCR-005 wireframe specification, causing QA/design regression

### Technical Impact
- Type safety violated (frontend restricted to 2 values, backend may need to support 5)
- Database schema may need migration if new enum values added
- API contract changes required (SlotSearchRequest)

### Severity
- **Data Integrity:** Low (no data corruption risk)
- **Security:** None (no security exposure)
- **Performance:** None (no perf impact)
- **System Availability:** None (no availability risk)

---

## Solution Strategy

### Fix Overview

| Fix Component | Type | Rationale |
|---|---|---|
| Extend `AppointmentType` enum to 5 values | Backend code | Align enum with wireframe (General Check-up=0, Follow-up=1, Dermatology=2, Cardiology=3, Telehealth=4) |
| Update `AppointmentTypeCode` type to `0 \| 1 \| 2 \| 3 \| 4` | Frontend type | Enable TypeScript to enforce all 5 valid values |
| Create type-to-label mapping constant | Frontend utility | Map enum values to display labels (e.g., 0 → "General Check-up") |
| Update `SlotSearchForm` dropdown options | Frontend UI | Replace hardcoded 2 options with dynamic rendering from mapping constant |
| Add database migration (if needed) | Database | Ensure new enum values don't conflict with existing records |

### Implementation Approach

**Phase 1: Backend Enum Extension**
1. Reorder `AppointmentType` enum to preserve backward compatibility:
   - Keep `InPerson = 0` → map to "General Check-up" (default in-person type)
   - Change `Telehealth = 1` (keep same value)
   - Add `FollowUp = 2`
   - Add `Dermatology = 3`
   - Add `Cardiology = 4`

   **Rationale:** Preserving 0 and 1 ensures existing database records remain valid. New types get values 2-4.

2. Update all usages of the enum to handle 5 values (search, filtering, caching)

**Phase 2: Frontend Type Alignment**
1. Update `AppointmentTypeCode` type definition to accept all 5 values
2. Create constants for enum-to-label mapping:
   ```typescript
   export const APPOINTMENT_TYPE_LABELS: Record<AppointmentTypeCode, string> = {
     0: "General Check-up",
     1: "Telehealth",
     2: "Follow-up",
     3: "Dermatology",
     4: "Cardiology"
   }
   ```

**Phase 3: UI Update**
1. Update `SlotSearchForm` to render dropdown options from the mapping constant
2. Maintain accessibility (ARIA labels, required state)

**Phase 4: Validation & Testing**
1. Verify backend API accepts all 5 types in slot search requests
2. Confirm frontend dropdown renders all 5 labels
3. Test backward compatibility (existing 0, 1 values still work)
4. Validate database queries with new enum values

### Edge Cases to Handle
1. **Backward Compatibility:** Existing records with type 0 or 1 must still render correctly
2. **Null/Undefined:** Default selection should be "General Check-up" (0)
3. **API Filtering:** Backend slot search must accept and process all 5 types
4. **Caching:** Cache keys that include appointment type must still invalidate correctly

---

## Implementation Steps

### Step 1: Backend Enum Extension (30 min)

**File:** `src/PropelIQ.Api/Modules/Scheduling/Enums/AppointmentType.cs`

Update enum to include all 5 types:
```csharp
namespace PropelIQ.Api.Modules.Scheduling.Enums;

public enum AppointmentType
{
    GeneralCheckUp = 0,
    Telehealth = 1,
    FollowUp = 2,
    Dermatology = 3,
    Cardiology = 4
}
```

### Step 2: Frontend Type Definition Update (15 min)

**File:** `app/src/types/slotSearch.ts`

Update `AppointmentTypeCode` type:
```typescript
export type AppointmentTypeCode = 0 | 1 | 2 | 3 | 4

export const APPOINTMENT_TYPE_LABELS: Record<AppointmentTypeCode, string> = {
  0: "General Check-up",
  1: "Telehealth",
  2: "Follow-up",
  3: "Dermatology",
  4: "Cardiology"
}
```

### Step 3: Update SlotSearchForm Dropdown (20 min)

**File:** `app/src/components/booking/SlotSearchForm.tsx`

Replace hardcoded options with mapping:
```tsx
import { APPOINTMENT_TYPE_LABELS } from '../../types/slotSearch'

// In the form JSX:
<select
  id="slot-appointment-type"
  value={String(filters.appointmentType)}
  onChange={(event) => {
    onFiltersChange({
      ...filters,
      appointmentType: Number(event.target.value) as SlotSearchFilters['appointmentType'],
    })
  }}
  disabled={isSubmitting}
>
  <option value="">Select an appointment type</option>
  {(Object.entries(APPOINTMENT_TYPE_LABELS) as Array<[string, string]>).map(([value, label]) => (
    <option key={value} value={value}>{label}</option>
  ))}
</select>
```

### Step 4: Verify Backend API Handling (15 min)

**File:** `src/PropelIQ.Api/Modules/Scheduling/Models/SlotSearchRequest.cs`

Ensure the enum field accepts all values (no additional validation needed if using standard enum):
```csharp
public AppointmentType? AppointmentType { get; init; }
```

### Step 5: Backend Validation & Cache Updates (20 min)

**Files to Review:**
- `src/PropelIQ.Api/Infrastructure/Cache/CacheKeys.cs` (line 20-21): Verify cache keys work with all enum values
- `src/PropelIQ.Api/Modules/Scheduling/Services/SlotSearchService.cs`: Ensure slot search logic handles all types

No code changes needed if enum values are simply accepted. Cache keys use enum value in string format, which works with all values.

### Step 6: Database Migration (if required) (15 min)

**Files to Check:**
- `db/migrations/`: Check for any migration that constrains `AppointmentType` values
- `src/PropelIQ.Api/Infrastructure/Data/`: Review DbContext configuration

If no explicit check constraints exist, new enum values are compatible. No migration needed.

### Step 7: Add Regression Test (40 min)

**New File:** `tools/frontend/run-booking-appointment-types-audit.mjs`

Create Playwright test to verify all 5 appointment types appear in dropdown:
```javascript
import { chromium } from 'playwright';

const appointmentTypes = [
  'General Check-up',
  'Telehealth',
  'Follow-up',
  'Dermatology',
  'Cardiology'
];

async function auditAppointmentTypes() {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  
  // Add auth via localStorage (same pattern as booking-shell-audit)
  await page.addInitScript(() => {
    const session = {
      userId: 'test-user-123',
      accessToken: 'test-token',
      isAuthenticated: true
    };
    localStorage.setItem('propeliq.auth.session.v1', JSON.stringify(session));
  });

  await page.goto('http://localhost:5173/patient/appointments/slots');
  
  // Check dropdown exists
  const dropdown = await page.locator('#slot-appointment-type');
  await dropdown.waitFor({ state: 'visible' });
  
  // Verify all 5 types present
  const allPassed = [];
  for (const type of appointmentTypes) {
    const option = await page.locator(`select#slot-appointment-type option:has-text("${type}")`);
    const exists = await option.count() > 0;
    allPassed.push({
      type,
      exists,
      passed: exists
    });
  }
  
  console.log(`Appointment Type Dropdown Audit:`);
  allPassed.forEach(result => {
    console.log(`[${result.passed ? 'PASS' : 'FAIL'}] ${result.type} option present: ${result.exists}`);
  });
  
  await browser.close();
  
  return allPassed.every(r => r.passed);
}

auditAppointmentTypes().then(success => {
  process.exit(success ? 0 : 1);
});
```

Update `app/package.json`:
```json
{
  "scripts": {
    "frontend:appointment-types-audit": "node ../tools/frontend/run-booking-appointment-types-audit.mjs"
  }
}
```

### Total Estimated Time: 2 hours 35 minutes

---

## Validation Criteria

### Functional Validation
- [ ] Dropdown renders 5 appointment types: General Check-up, Follow-up, Dermatology, Cardiology, Telehealth
- [ ] User can select each type without errors
- [ ] Selected value is correctly transmitted to backend in slot search request
- [ ] Backend API accepts all 5 appointment types and returns slots correctly
- [ ] Slot search filtering works for each appointment type

### Backward Compatibility
- [ ] Existing appointments with type 0 or 1 still render correctly
- [ ] API continues to accept legacy values (0, 1)
- [ ] No database errors or constraint violations

### Accessibility
- [ ] Dropdown is keyboard navigable (Tab, arrow keys)
- [ ] Labels are announced correctly by screen readers
- [ ] Required state is properly marked

### Performance
- [ ] No performance degradation from dynamic option rendering
- [ ] Cache invalidation works correctly with all 5 types
- [ ] No N+1 queries or additional database calls

### Test Coverage
- [ ] Playwright booking appointment types audit passes (6/6 checks)
- [ ] Unit tests cover appointment type mapping for all 5 values
- [ ] Integration tests verify backend accepts all types

---

## Rollback Procedure

### Detection
- Rollback if: (1) Slot search API returns 500 error for types 2-4, (2) Dropdown renders blank options, (3) Database constraint violation during deployment

### Reversion Steps

1. **Frontend Revert (npm):**
   ```bash
   git revert <commit-hash-for-frontend-changes>
   npm run build
   npm run deploy
   ```

2. **Backend Revert (C#):**
   ```bash
   git revert <commit-hash-for-backend-enum>
   dotnet build
   dotnet test
   # Redeploy API
   ```

3. **Database Fallback:**
   - If migration was applied, rollback migration to previous version
   - No data cleanup needed (enum values are numeric)

4. **Validation After Rollback:**
   - Verify dropdown shows only 2 options again
   - Confirm API returns 400 if types 2-4 submitted
   - Check logs for no errors

---

## Guardrails & Standards Applied

| Standard | Rule | Application |
|---|---|---|
| DRY Principle | Single source of truth | APPOINTMENT_TYPE_LABELS constant in `slotSearch.ts` (frontend) and `AppointmentType` enum (backend) |
| Code Anti-Patterns | Avoid magic constants | Defined `AppointmentTypeCode` union type with explicit values |
| Language-Agnostic | KISS, clear naming | Enum values use descriptive names (GeneralCheckUp, Dermatology) not abbreviations |
| React Standards | Dynamic rendering | Dropdown options rendered from config constant, not hardcoded |
| TypeScript Standards | Type safety | Union type restricts to valid values; no "any" types |
| Code Documentation | Comment WHY, not WHAT | Enum values preserve order for backward compatibility (comment in code) |
| Frontend Standards | Accessibility | Dropdown maintains ARIA labels and semantic HTML |
| Security Standards (OWASP) | Input validation | Backend enum restricts to valid values; no injection risk |

---

## Questions for Clarification

1. Should "General Check-up" be the default selection (value 0), or should we preserve a "Select type..." placeholder?
2. Are there any existing appointments in the database with type values 0 or 1 that must be tested?
3. Should the new appointment types affect insurance eligibility checks or other business logic?

---

## Related Issues & Dependencies

- **SCR-005 Wireframe Alignment:** This fix brings the dropdown into compliance with the wireframe specification
- **Previous Work:** Booking shell audit (task_001_fix_booking_page_discovery) aligned layout; this task aligns data content
- **Related Features:** Insurance eligibility checks may need to account for new appointment types

---

## Testing Strategy

### Unit Tests (Backend)
- Test AppointmentType enum has 5 distinct values
- Test SlotSearchRequest accepts all enum values
- Test cache key generation works with all types

### Integration Tests (Backend)
- POST `/api/v1/slots/search` with type 0, 1, 2, 3, 4 each returns valid response
- Backward compatibility: type 0 and 1 work same as before

### Component Tests (Frontend)
- SlotSearchForm renders 5 options correctly
- onChange handler updates state correctly for all values
- Dropdown is properly disabled during submission

### E2E Test (Playwright Audit)
- Navigate to booking page
- Verify all 5 appointment types visible in dropdown
- Select each type and confirm value transmitted
- Verify no console errors or warnings

### Manual Testing
- Test in Chrome, Firefox, Safari on desktop
- Test on mobile (iOS Safari, Chrome Android)
- Test keyboard navigation (Tab through options)
- Test screen reader (NVDA, JAWS)

---

**Task Status:** Ready for implementation  
**Estimated Effort:** 2 hours 35 minutes  
**Blocking Issues:** None  
**Risk Level:** Low (backward compatible, no data migration required)
