# Frontend Circuit Breaker - Implementation Guide

## Status
Task 002 (Frontend Staff Alert and Manual Coding Fallback Indicators) - Partially Completed

## Completed Components

### 1. ✅ Circuit Status API Client
**File**: `app/src/services/aiCircuitStatusApi.ts`
- `getCircuitState()` - Fetches current circuit state from backend
- `acknowledgeAlert()` - Marks alert as acknowledged
- `resetCircuit()` - Manually resets circuit breaker
- `deriveUIStatus()` - Converts backend state to UI-friendly status
- `startCircuitStatePolling()` - Real-time circuit state polling

### 2. ✅ Circuit Status Types
**File**: `app/src/types/aiCircuitStatus.ts`
- `AiCircuitState` - Backend state contract
- `AiCircuitUIStatus` - UI-derived status
- `AiCircuitResetRequest` - Reset payload
- `AiCircuitAcknowledgeRequest` - Acknowledge payload

### 3. ✅ AiPipelineAlertBanner Component
**File**: `app/src/components/ops/AiPipelineAlertBanner.tsx`
- Persistent alert banner (never auto-dismisses)
- Critical severity styling per designsystem.md
- Acknowledge + Reset Circuit action buttons
- Responsive layout (stacks on mobile)
- Integrated error handling and loading states

**Usage**:
```tsx
import { AiPipelineAlertBanner } from '../components/ops/AiPipelineAlertBanner'
import { usePatient360Context } from '../context/Patient360Context'

function MyPage() {
  const { circuitUIStatus, refreshCircuitStatus } = usePatient360Context()
  
  return (
    <AiPipelineAlertBanner
      uiStatus={circuitUIStatus}
      onAlertStateChange={refreshCircuitStatus}
    />
  )
}
```

### 4. ✅ ManualCodingRequiredCard Component
**File**: `app/src/components/ops/ManualCodingRequiredCard.tsx`
- Fallback mode CTA card
- Two variants: full card + compact inline
- UXR-603 compliant messaging
- Safe queuing info + action CTA

**Usage**:
```tsx
import { ManualCodingRequiredCard } from '../components/ops/ManualCodingRequiredCard'

function CodeVerificationPage() {
  return (
    <ManualCodingRequiredCard
      compact={true}
      onUseManuallyCodingClick={() => {
        // Switch to manual form
      }}
    />
  )
}
```

## Remaining Tasks

### Task 5: Update Patient360Context to Track Circuit Status
**File**: `app/src/context/Patient360Context.tsx`

**Changes Needed**:
1. Import circuit status functions:
   ```tsx
   import { getCircuitState, deriveUIStatus } from '../services/aiCircuitStatusApi'
   import type { AiCircuitState, AiCircuitUIStatus } from '../types/aiCircuitStatus'
   ```

2. Add to context interface:
   ```tsx
   interface Patient360ContextValue {
     // existing fields...
     circuitState: AiCircuitState | null
     circuitUIStatus: AiCircuitUIStatus | null
     isLoadingCircuitStatus: boolean
     refreshCircuitStatus: () => Promise<void>
   }
   ```

3. Add state in provider:
   ```tsx
   const [circuitState, setCircuitState] = useState<AiCircuitState | null>(null)
   const [isLoadingCircuitStatus, setIsLoadingCircuitStatus] = useState(false)
   ```

4. Add refresh function:
   ```tsx
   const refreshCircuitStatus = useCallback(async () => {
     setIsLoadingCircuitStatus(true)
     try {
       const state = await getCircuitState()
       setCircuitState(state)
     } catch (error) {
       console.error('Failed to refresh circuit status:', error)
     } finally {
       setIsLoadingCircuitStatus(false)
     }
   }, [])
   ```

5. Update main refresh:
   ```tsx
   const refresh = useCallback(async () => {
     await Promise.all([
       refreshProfile(),
       refreshConflicts(),
       refreshCircuitStatus()  // ADD THIS
     ])
   }, [refreshCircuitStatus, refreshConflicts, refreshProfile])  // ADD refreshCircuitStatus
   ```

6. Add UI status derivation:
   ```tsx
   const circuitUIStatus = useMemo(
     () => (circuitState ? deriveUIStatus(circuitState) : null),
     [circuitState],
   )
   ```

7. Update context value memoization to include:
   - `circuitState`
   - `circuitUIStatus`
   - `isLoadingCircuitStatus`
   - `refreshCircuitStatus`

### Task 6: Update StaffDashboardPage
**File**: `app/src/pages/staff/StaffDashboardPage.tsx`

**Changes**:
1. Import context and components:
   ```tsx
   import { usePatient360Context } from '../../context/Patient360Context'
   import { AiPipelineAlertBanner } from '../../components/ops/AiPipelineAlertBanner'
   ```

2. Get circuit status from context (or create new StaffDashboardContext if isolated):
   ```tsx
   // Option A: If using Patient360Context for staff page too
   const { circuitUIStatus, refreshCircuitStatus } = usePatient360Context()
   
   // Option B: Create separate staff context (recommended)
   // Use standalone circuit state polling
   ```

3. Place alert banner after page header:
   ```tsx
   <header className="top-header">
     {/* header content */}
   </header>
   
   {/* ADD ALERT BANNER HERE */}
   {circuitUIStatus && (
     <AiPipelineAlertBanner
       uiStatus={circuitUIStatus}
       onAlertStateChange={refreshCircuitStatus}
       className="dashboard-alert"
     />
   )}
   
   <main className="page-body">
     {/* dashboard content */}
   </main>
   ```

4. Ensure dashboard table still shows queued documents
   - Circuit open state should NOT hide queued docs
   - Only pause processing, not display

### Task 7: Update Patient360Page
**File**: `app/src/pages/staff/Patient360Page.tsx`

**Changes**:
1. Import manual coding card:
   ```tsx
   import { ManualCodingRequiredCard } from '../../components/ops/ManualCodingRequiredCard'
   ```

2. Get circuit status:
   ```tsx
   const { circuitUIStatus } = usePatient360Context()
   ```

3. Conditionally render manual coding indicator:
   ```tsx
   {circuitUIStatus?.isProcessingBlocked && (
     <ManualCodingRequiredCard
       compact={true}
       onUseManuallyCodingClick={() => {
         // Navigate to manual code entry or show form
       }}
     />
   )}
   ```

4. Location: Below patient header, above tabs
   - Ensures visibility without blocking existing content
   - Queued documents remain visible in their tabs

### Task 8: Build and Validate Styling

**Commands**:
```bash
cd app
npm install  # Install dependencies if needed
npm run build  # Build TypeScript
npm run lint  # Check linting
```

**Expected Results**:
- Zero TypeScript errors
- All imports resolve correctly
- CSS-in-JS styles compile

### Task 9: Verify Wireframe Compliance

**Breakpoint Testing** (resize to test):
- **375px** (mobile): Alert stacks vertically, cards responsive
- **768px** (tablet): Compact layout, mobile warning on staff pages
- **1440px** (desktop): Full alert with side-by-side actions

**Visual Comparison**:
- Alert banner uses designsystem.md token colors:
  - Critical: `#C53030` border, `#FFF5F5` background
  - Info: `#2B6CB0` border, `#EBF8FF` background
- Typography matches wireframe sizes (14px base, 16px headings)
- Spacing matches token system (4px base unit)

**Wireframe Files to Reference**:
- `.propel/context/wireframes/Hi-Fi/wireframe-SCR-013-staff-dashboard.html`
- `.propel/context/wireframes/Hi-Fi/wireframe-SCR-017-patient-360.html`

### Task 10: Evaluation Metrics Report

**Metrics to Measure**:

| Metric | Target | Method |
|--------|--------|--------|
| **Build Success** | 0 errors | `npm run build` output |
| **TypeScript Validation** | 0 errors | TypeScript compiler check |
| **Component Render** | Alert displays when circuit open | Manual browser test |
| **Alert Persistence** | Never auto-dismisses | Set timer, wait >10s |
| **Action Buttons** | Both buttons responsive | Click during loading state |
| **Mobile Responsive** | Stacks at 375px | Resize browser |
| **Design Token Compliance** | 100% | Visual inspection against designsystem.md |
| **Accessibility** | WCAG AA | aria-live, role="alert" attributes |

## Key Design Decisions

### Alert Behavior
- **Never auto-dismisses** (critical operational alert)
- **Persistent until acknowledged** (per UXR-603)
- **Manual reset action** available for staff override
- **Acknowledge ≠ reset**: Alert acknowledges but circuit stays open

### Circuit State Display
- **Closed**: No banner shown (normal operation)
- **Open**: Red critical banner + "Manual Coding Active"
- **HalfOpen**: Blue info banner + "Testing Recovery"

### Manual Coding Flow
- User sees "Manual Coding Required" when circuit open
- No automatic fallback (user explicitly chooses manual mode)
- Queued documents retained and visible
- Processing resumes automatically when circuit closes

### Styling Approach
- **CSS-in-JS** for component-scoped styles
- **Design tokens** for all colors, spacing, typography
- **Responsive** via media queries (mobile-first)
- **ARIA** attributes for accessibility

## Testing Checklist

Before marking task complete:

- [ ] npm run build succeeds (0 errors, 0 warnings)
- [ ] All components render without JavaScript errors
- [ ] Alert banner appears when `isAlertActive = true`
- [ ] Alert does NOT auto-dismiss after 10+ seconds
- [ ] Acknowledge button marks alert as acknowledged
- [ ] Reset button manually resets circuit
- [ ] Manual coding card appears when circuit open
- [ ] Queued documents still visible during fallback mode
- [ ] All wireframe breakpoints tested (375px, 768px, 1440px)
- [ ] Colors match designsystem.md tokens
- [ ] ARIA labels and roles present and correct
- [ ] No accessibility violations (axe/WAVE audit)

## Performance Notes

- Circuit state polling: 30s default interval (adjustable)
- Alert refresh: Triggered by user action + polling
- No unnecessary re-renders via useMemo/useCallback
- Graceful fallback: Assumes closed if API unreachable

## Files Modified/Created

**Created**:
- ✅ `app/src/services/aiCircuitStatusApi.ts`
- ✅ `app/src/types/aiCircuitStatus.ts`
- ✅ `app/src/components/ops/AiPipelineAlertBanner.tsx`
- ✅ `app/src/components/ops/ManualCodingRequiredCard.tsx`

**To Modify** (not yet edited due to tool constraints):
- 🟡 `app/src/context/Patient360Context.tsx`
- 🟡 `app/src/pages/staff/StaffDashboardPage.tsx`
- 🟡 `app/src/pages/staff/Patient360Page.tsx`

## Next Steps

1. Apply Patient360Context changes (add circuit state + refreshCircuitStatus)
2. Integrate AiPipelineAlertBanner into StaffDashboardPage
3. Integrate ManualCodingRequiredCard into Patient360Page
4. Run `npm run build` and verify 0 errors
5. Test in browser at all breakpoints
6. Generate evaluation metrics report
