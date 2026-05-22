# Bug Fix Task - Notification Preferences Missing from My Profile

## Bug Report Reference
- Bug ID: bug_profile_notification_preferences
- Source: User report from prompt input
- Reported issue: Notification preferences column/field is not displaying under My Profile.
- Required UI: Email reminders and SMS reminders toggle controls below Insurance information.
- Wireframe reference: .propel/context/wireframes/Hi-Fi/wireframe-SCR-011-profile.html
- Affected screen: /patient/profile

## Bug Summary

### Issue Classification
- **Priority**: High
- **Severity**: Major UX and settings parity defect
- **Affected Version**: Current workspace head
- **Environment**: Web frontend (React + TypeScript) with ASP.NET Core profile API

### Steps to Reproduce
1. Open My Profile as a signed-in patient.
2. Scroll to the end of the profile form.
3. **Expected**: A Notification preferences section appears below Insurance information with Email reminders and SMS reminders toggle buttons.
4. **Actual**: The section is missing from the page.

**Error Output**:
```text
N/A - visual/UI omission with no runtime exception.
```

### Root Cause Analysis
- **File**: `app/src/components/profile/ProfileEditForm.tsx`
- **Component**: `ProfileEditForm`
- **Function**: `ProfileEditForm`
- **Cause**: The form renders only personal, contact, and insurance sections. There is no Notification preferences block after insurance, so the wireframe content is never presented to users.
- **File**: `app/src/types/profile.ts`
- **Component**: Profile contract types
- **Function**: `ProfileView`, `ProfileUpdateRequest`, `ProfileFieldName`
- **Cause**: The frontend profile contract does not model reminder preference fields, so the page state cannot load, edit, or submit Email reminders and SMS reminders.
- **File**: `app/src/hooks/useProfileFormState.ts`
- **Component**: Profile form state hook
- **Function**: `useProfileFormState`
- **Cause**: Initial state and profile-to-form mapping omit notification preference values, which prevents the feature from being represented in local form state.
- **File**: `src/PropelIQ.Api/Modules/UserManagement/Models/ProfileViewResponse.cs`
- **Component**: Profile API response DTO
- **Function**: `ProfileViewResponse`
- **Cause**: The backend response does not expose reminder preference fields, so the UI has no source of truth for default toggle state.
- **File**: `src/PropelIQ.Api/Modules/UserManagement/Models/ProfileUpdateRequest.cs`
- **Component**: Profile API request DTO
- **Function**: `ProfileUpdateRequest`
- **Cause**: The backend update contract does not accept reminder preference values, so the feature cannot persist through the profile save flow.
- **File**: `src/PropelIQ.Api/Modules/UserManagement/Services/ProfileService.cs`
- **Component**: Profile persistence service
- **Function**: `GetByUserIdAsync`, `UpdateAsync`, mapping helpers
- **Cause**: The service maps only personal, contact, and insurance data. There is no persistence or hydration logic for reminder preferences.

### Impact Assessment
- **Affected Features**: My Profile page, appointment reminder preferences, design parity with SCR-011
- **User Impact**: Patients cannot view or configure reminder delivery preferences from their profile.
- **Data Integrity Risk**: No corruption risk, but reminder preference data is unavailable end-to-end.
- **Security Implications**: None identified.

## Fix Overview
Add reminder preference fields to the backend profile contract and service mapping, extend the frontend profile state to carry the same fields, and render a Notification preferences section below Insurance information with accessible Email reminders and SMS reminders toggle controls that match the wireframe copy and placement.

## Fix Dependencies
- Confirm whether reminder preferences are stored as profile fields or claims, then keep GET and PUT behavior aligned.
- Confirm the default values for Email reminders and SMS reminders before enabling save/persist behavior.
- Align the final toggle behavior with the wireframe in `.propel/context/wireframes/Hi-Fi/wireframe-SCR-011-profile.html`.

## Impacted Components
### Frontend
- `app/src/types/profile.ts` - extend profile contracts to include reminder preference fields.
- `app/src/hooks/useProfileFormState.ts` - initialize and map reminder toggle state.
- `app/src/components/profile/ProfileEditForm.tsx` - render the Notification preferences section and switches.
- `app/src/pages/profile/ProfilePage.tsx` - include the new fields in the update request mapping.
- `app/src/App.css` - add styling for the toggle controls and section layout if needed.

### Backend
- `src/PropelIQ.Api/Modules/UserManagement/Models/ProfileViewResponse.cs` - expose reminder preference values in the profile response.
- `src/PropelIQ.Api/Modules/UserManagement/Models/ProfileUpdateRequest.cs` - accept reminder preference values in the profile update request.
- `src/PropelIQ.Api/Modules/UserManagement/Services/ProfileService.cs` - hydrate and persist reminder preference values.

## Expected Changes
| Action | File Path | Description |
|--------|-----------|-------------|
| MODIFY | app/src/types/profile.ts | Add Email reminders and SMS reminders fields to the profile view, update request, form values, and field-name unions. |
| MODIFY | app/src/hooks/useProfileFormState.ts | Extend initial values and profile-to-form mapping so the toggles have stable defaults and persist through form state. |
| MODIFY | app/src/components/profile/ProfileEditForm.tsx | Add a Notification preferences section below Insurance information with two accessible toggle controls that match the wireframe copy. |
| MODIFY | app/src/pages/profile/ProfilePage.tsx | Map the new reminder preference values into the profile save request and keep client-side state in sync. |
| MODIFY | app/src/App.css | Add or adjust styles for the notification preferences layout and toggle switch presentation. |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileViewResponse.cs | Return the reminder preference values from GET /api/v1/profile. |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Models/ProfileUpdateRequest.cs | Accept the reminder preference values in PUT /api/v1/profile. |
| MODIFY | src/PropelIQ.Api/Modules/UserManagement/Services/ProfileService.cs | Load and save the reminder preference values so the profile round-trip is deterministic. |

## Fix Components
| Fix Component | Type | Rationale |
|---------------|------|-----------|
| Profile contract update | Code change | Add reminder fields end-to-end so the UI can load and save toggle state. |
| Notification preferences UI | Code change | Render the missing section in the My Profile form in the same position as the wireframe. |
| Toggle accessibility and styling | Code change | Make the switches keyboard reachable and visually match the expected hi-fi design. |
| Persistence round-trip | Code change | Ensure the selected reminder preferences survive save and reload. |
| Regression validation | Test/validation | Prevent the section from disappearing again in future profile refactors. |

## Implementation Plan
1. Extend the backend profile response and request models with the two reminder preference values.
2. Update the profile service to hydrate those values on load and persist them on save.
3. Add the new reminder fields to the frontend profile types and form state.
4. Render the Notification preferences section below Insurance information with Email and SMS switches.
5. Wire the profile save flow so the toggle states are submitted and restored after reload.
6. Validate the UI against the SCR-011 wireframe and confirm the profile round-trip works end to end.

## Regression Prevention Strategy
- [ ] Load My Profile and confirm the Notification preferences section appears below Insurance information.
- [ ] Toggle Email reminders and SMS reminders independently and verify the controls are keyboard accessible.
- [ ] Save the profile and reload the page to confirm the selected values persist.
- [ ] Confirm the backend profile GET and PUT payloads include the reminder preference values.
- [ ] Run frontend and backend build validation for the touched files.

## Rollback Procedure
1. Revert the reminder preference fields from the backend DTOs and service mapping.
2. Remove the Notification preferences section from the frontend profile form.
3. Re-run the profile load/save smoke check to confirm the previous behavior is restored.

## External References
- `.propel/context/wireframes/Hi-Fi/wireframe-SCR-011-profile.html`
- `.propel/context/tasks/bug_profile_notification_toggle/task_001_fix_profile_notification_toggle.md`

## Build Commands
- `cd app && npm run build`
- `dotnet build src/PropelIQ.Api/PropelIQ.Api.csproj -c Release`

## Implementation Validation Strategy
- [ ] Bug no longer reproducible on the My Profile page.
- [ ] GET and PUT profile requests round-trip the reminder preference values.
- [ ] Frontend build passes.
- [ ] Backend build passes.

## Implementation Checklist
- [ ] Add reminder preference fields to the backend profile contract.
- [ ] Add reminder preference fields to the frontend profile contract and form state.
- [ ] Render the Notification preferences section and switch controls.
- [ ] Persist the selected values through the profile save flow.
- [ ] Validate placement and behavior against the wireframe.