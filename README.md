# College ERP v2

An office system for schools and colleges. Many institutions share one application, and each sees only its own data.

Built so far: sign-in, institutions, user management, academic setup, staff profiles, student admission, enrolment, moving to the next year and student reports. It uses .NET 8, ASP.NET Core MVC, Entity Framework Core and SQL Server.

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

3. Create the key that encrypts Aadhaar and other identity numbers. Run this in PowerShell, once per database:

   ```
   $key = New-Object byte[] 32
   [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($key)
   dotnet user-secrets set "IdentityNumbers:Key" ([Convert]::ToBase64String($key)) --project src/CollegeERP
   ```

   Keep a copy in a safe place, apart from the database backups. Without this key, saved identity numbers cannot be read again.

4. Choose a folder for photos and documents. It must be a full path outside this project's `wwwroot`, and it needs a backup together with the database:

   ```
   dotnet user-secrets set "FileStorage:Folder" "C:\CollegeERPFiles" --project src/CollegeERP
   ```

5. Create the tables and the first platform admin. The command asks for a name, an email and a password:

   ```
   dotnet run --project src/CollegeERP -- setup
   ```

   It shows the database it will use, and stops without changes if that database holds another application's tables.

6. Start the application, then open http://localhost:5291/admin/login:

   ```
   dotnet run --project src/CollegeERP
   ```

7. Give the application its own database login, so that it can reach only `CollegeERPv2` and no other database on the server. Then restart it:

   ```
   powershell -ExecutionPolicy Bypass -File scripts/create-database-login.ps1
   ```

   The script makes a random password and saves it in your user secrets. Never use `sa` for the application.

## Where it runs

For now the application runs on one office computer, and is not open to the internet:

| Part | Where |
| --- | --- |
| Application | This folder, started with `dotnet run`, at http://localhost:5291 |
| Database | `CollegeERPv2` on SQL Server on the same computer |
| Settings and passwords | .NET user secrets of the Windows user who starts it |
| Uploaded files | The folder in `FileStorage:Folder` |

Back up the database, the uploaded files and the `IdentityNumbers:Key` setting. Before real schools use it over the internet, choose a server with HTTPS and a SQL Server edition licensed for that use. The Developer edition is only for development and testing.

The application allows 30 sign-in attempts a minute from one network address. Behind a proxy or load balancer, everybody seems to have the address of the proxy. Then configure ASP.NET Core forwarded headers for that proxy, or one person can block sign-in for all.

## Try the flow

1. Sign in as platform admin and add an institution with its first administrator. Copy the temporary password, which is shown once.
2. Sign out, open `/login`, and sign in with the institution code, login name and temporary password.
3. Choose a new password, then follow the [setup guide](docs/setup-guide.md) to choose a starting setup and add the academic year, and the [administrator guide](docs/administrator-guide.md) to add users, staff and the logo.
4. To admit students, switch on **Students** on the institution's page as platform admin. Then follow the [admission guide](docs/admission-guide.md), and at the end of the year the [year-end guide](docs/year-end-guide.md).

| Who | Can do |
| --- | --- |
| Platform admin | Add, edit, suspend and activate institutions; switch their modules on and off; reset an administrator's password |
| Administrator | Edit the institution profile with logo, stamp and signature; keep staff profiles and documents; add, edit, deactivate and reactivate users; reset passwords; set up years, programmes, lists and the admission form; open every module of the institution |
| Staff | Edit their own profile and password; open the modules that are ticked for them |
| Accountant | Edit their own profile and password; see the student list without caste, religion or income |

Users are deactivated, not deleted, so later records can still show who made them.

## Languages

The pages are in English, Hindi and Marathi. People choose a language at the top of the page, and the browser remembers it. What people type is never translated.

To correct a translation, edit the `<value>` in `SharedResource.hi.resx` (Hindi) or `SharedResource.mr.resx` (Marathi) in `src/CollegeERP/Resources`. Leave the `name` and any `{0}` as they are, then check the files:

```
dotnet test --filter "FullyQualifiedName~TranslationFileTests"
```

## Starting setups

The ready-made setups for each kind of institution are the files in `src/CollegeERP/StartingSetups`. To change one, edit its file and run the tests. Institutions that already used it do not change. A new word or a new name for a setup also needs its translations.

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
powershell -ExecutionPolicy Bypass -File scripts/check-migrations.ps1
dotnet run --project src/CollegeERP -- setup
```

The script applies and undoes all migrations on a new test database and then removes it. It never touches `CollegeERPv2`.

## Secret scan

GitHub looks for passwords and keys in every push and pull request, and marks it as failed when it finds one. The rules are in `.gitleaks.toml`.

## Rules for new code

- Take the institution from `ICurrentInstitution`, never from a form or an address.
- Answer "not found" for another institution's record.
- Give every text on a page a Hindi and a Marathi translation.
- Keep passwords and connection strings out of this repository.

## Not built yet

Attendance, fees and the other modules are planned in `openspec/changes/`.
