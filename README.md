# College ERP v2

An office system for schools and colleges. Many institutions share one application, and each sees only its own data.

This is the starting point: sign-in, institutions and user management. It uses .NET 8, ASP.NET Core MVC, Entity Framework Core and SQL Server.

## Run it on your computer

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and SQL Server with a database named `CollegeERPv2`.

1. Get the code:

   ```
   git clone https://github.com/Aviraj9722/CollegeERPv2.git
   cd CollegeERPv2
   ```

2. Save the database connection on your computer. It goes to .NET user secrets, outside this folder, so it is never committed. Change `Server` if yours is not `localhost`:

   ```
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=CollegeERPv2;Trusted_Connection=True;TrustServerCertificate=True" --project src/CollegeERP
   ```

3. Create the tables and the first platform admin. The command asks for a name, an email and a password:

   ```
   dotnet run --project src/CollegeERP -- setup
   ```

   It shows the database it will use, and stops without changes if that database holds another application's tables.

4. Start the application, then open http://localhost:5291/admin/login:

   ```
   dotnet run --project src/CollegeERP
   ```

## Try the flow

1. Sign in as platform admin and add an institution with its first administrator. Copy the temporary password, which is shown once.
2. Sign out, open `/login`, and sign in with the institution code, login name and temporary password.
3. Choose a new password, then add users under **Users**.

| Who | Can do |
| --- | --- |
| Platform admin | Add, edit, suspend and activate institutions; reset an administrator's password |
| Administrator | Edit the institution profile; add, edit, deactivate and reactivate users; reset passwords |
| Accountant, Staff | Edit their own profile and password. Their modules come later |

Users are deactivated, not deleted, so later records can still show who made them.

## Languages

The pages are in English, Hindi and Marathi. People choose a language at the top of the page, and the browser remembers it. What people type is never translated.

To correct a translation, edit the `<value>` in `SharedResource.hi.resx` (Hindi) or `SharedResource.mr.resx` (Marathi) in `src/CollegeERP/Resources`. Leave the `name` and any `{0}` as they are, then check the files:

```
dotnet test --filter "FullyQualifiedName~TranslationFileTests"
```

## Tests

```
dotnet test
```

The tests use a temporary in-memory database and never touch SQL Server.

## Change the database

After changing a class in `Models`, create a migration and apply it:

```
dotnet tool restore
dotnet ef migrations add DescribeTheChange --project src/CollegeERP -o Data/Migrations
dotnet run --project src/CollegeERP -- setup
```

## Rules for new code

- Take the institution from `ICurrentInstitution`, never from a form or an address.
- Answer "not found" for another institution's record.
- Give every text on a page a Hindi and a Marathi translation.
- Keep passwords and connection strings out of this repository.

## Not built yet

Module switches per institution and user, logo and other file uploads, staff profiles and documents, and the audit trail.
