# Proposal

## Why

The ERP is sold as a service to many schools and colleges. The owner must be able to create an institution with its first login, and each institution must then manage its own users without help.

## What Changes

Already built, and kept as it is:

- Platform admin sign-in, and create, edit, activate and suspend institutions.
- First administrator login with a temporary password.
- Sign-in, password change, reset by an administrator, and lockout after repeated failures.
- Institution profile with name, address, contact and affiliation details.
- Institution administrators add, edit, deactivate and reactivate users, and give them roles.

Still to build:

- Choose which modules each institution can use, and tick the modules each user may open.
- Logo, stamp and signature images in the institution profile.
- Staff profiles with resume and identity documents.
- A limit on repeated sign-in requests from one network address.

## Capabilities

### New Capabilities

- `institution-management`: Lets the platform admin create and control the schools and colleges that use the ERP, and lets each institution keep its own profile.
- `user-auth`: Controls how people sign in, how passwords are kept safe, and when a session ends.
- `user-access`: Decides which people in an institution may open which modules, and lets the institution manage those people itself.

### Modified Capabilities

None.

## Impact

- New tables for module access and staff profiles. The user and role tables already exist.
- Extends `Institutions` with the three images.
- Needs the central institution filter, private file storage and audit trail from `add-platform-foundation`.
- All new pages and messages need Hindi and Marathi text.
- Every later module checks access through this change.
