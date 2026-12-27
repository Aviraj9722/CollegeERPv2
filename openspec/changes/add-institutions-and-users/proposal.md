# Proposal

## Why

The ERP is sold as a service to many schools and colleges. The owner must be able to create an institution with its first login, and each institution must then manage its own users without help.

## What Changes

- Platform admin sign-in, and create, edit, activate and suspend institutions.
- Choose which modules each institution can use.
- First administrator login with a temporary password.
- Sign-in, password change, reset by an administrator, and lockout after repeated failures.
- Institution profile with name, logo, stamp and signature.
- Institution administrators add, edit and deactivate users, and tick the modules each may open.
- Staff profiles with resume and identity documents.

## Capabilities

### New Capabilities

- `institution-management`: Lets the platform admin create and control the schools and colleges that use the ERP, and lets each institution keep its own profile.
- `user-auth`: Controls how people sign in, how passwords are kept safe, and when a session ends.
- `user-access`: Decides which people in an institution may open which modules, and lets the institution manage those people itself.

### Modified Capabilities

None.

## Impact

- New tables for users, roles, module access and staff profiles.
- Extends `institutions` with profile and module columns.
- Every later module checks access through this change.
