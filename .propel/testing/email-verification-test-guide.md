# Quick Test Guide - Email Verification Fix

## Pre-Test Setup
✅ **Already Done:**
- Configuration files updated to use `http://localhost:5173`
- Backend API restarted with new configuration
- Frontend still running on port 5173

## Test Steps

### Step 1: Create New Account
1. Open browser → `http://localhost:5173/register`
2. Fill form:
   - First Name: `Test`
   - Last Name: `User`
   - Email: `test.verify@example.com`
   - DOB: `1990-01-15`
   - Phone: `555-1234567`
   - Password: `TestPass123!`
3. Click "Create account"
4. Should see: "Check your email" page

### Step 2: Check Email Verification Link
**Look for email sent to:** `test.verify@example.com`

**Verify link contains:**
- `http://localhost:5173/verify-email?` ✅ (NOT 5174)
- `userId=` parameter
- `token=` parameter

### Step 3: Verify Account
1. Click verification link in email
2. Expected result:
   - Page redirects to `/login?activated=true`
   - Shows: "Account activated successfully. You can now sign in."
   - No errors in browser console

### Step 4: Login with New Account
1. Enter: `test.verify@example.com`
2. Enter password: `TestPass123!`
3. Click "Sign in"
4. Expected result:
   - Redirect to Patient Dashboard
   - See "No upcoming appointments" message
   - Navigation menu visible with all options

### Step 5: Verify in Admin Dashboard
1. Sign out
2. Sign in as Admin: `admin@propeliq.dev` / `Admin@12345!`
3. Go to User Management (Admin → User Management)
4. Search for: `test.verify@example.com`
5. Verify status: `Active` (not Inactive)

## Success Criteria - All Must Pass ✅
- [ ] Email received with verification link
- [ ] Link URL shows `localhost:5173` (not 5174)
- [ ] Clicking link verifies account successfully
- [ ] User redirects to login with success message
- [ ] User can log in with new credentials
- [ ] Admin dashboard shows user as "Active"
- [ ] No 401 or 403 errors in browser console

## If Test Fails
Check backend logs for error details. Common issues:
- Backend not restarted (stop and restart dotnet process)
- Email not received (check spam folder or backend logs)
- Port still showing 5174 in email link (restart backend again)

## Troubleshooting

**Email not received:**
- Check backend console for send errors
- Verify email service is configured
- Check spam/junk folder

**Verification fails with "Link expired":**
- Token might be corrupted during transmission
- Try resending verification email
- Check token hasn't already been used

**Still getting 401 on login:**
- Clear browser cookies/cache
- Ensure `IsActive` flag is `true` in database
- Check authentication service logs
