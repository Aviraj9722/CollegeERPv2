# Creates a SQL Server login that can use only the CollegeERPv2 database, and saves it as the connection of the application.
# Usage: powershell -ExecutionPolicy Bypass -File scripts/create-database-login.ps1 [-Server localhost]
# Run it as a Windows user who is an administrator of SQL Server. Running it again gives the login a new password.
# The server must allow SQL Server logins, not only Windows logins.
param([string]$Server = 'localhost')
$ErrorActionPreference = 'Stop'
$database = 'CollegeERPv2'
$login = 'CollegeERPv2App'
$project = Join-Path $PSScriptRoot '..\src\CollegeERP'

function Invoke-Sql([string]$ConnectionString, [string]$Sql) {
    $connection = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $Sql
        return $command.ExecuteScalar()
    }
    finally { $connection.Dispose() }
}

$admin = "Server=$Server;Database=$database;Integrated Security=True;TrustServerCertificate=True;Pooling=False"
$bytes = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
# Only letters and digits, so it is safe inside the SQL text and the connection string. The ending meets the password rules of Windows.
$password = ([Convert]::ToBase64String($bytes) -replace '[^A-Za-z0-9]', '') + 'aA1'

Invoke-Sql $admin @"
IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = '$login')
    ALTER LOGIN [$login] WITH PASSWORD = '$password';
ELSE
    CREATE LOGIN [$login] WITH PASSWORD = '$password', DEFAULT_DATABASE = [$database];
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = '$login')
    CREATE USER [$login] FOR LOGIN [$login];
-- Reading, writing, and changing tables, which the setup command needs. Nothing outside this database.
ALTER ROLE db_datareader ADD MEMBER [$login];
ALTER ROLE db_datawriter ADD MEMBER [$login];
ALTER ROLE db_ddladmin ADD MEMBER [$login];
"@ | Out-Null

$limited = "Server=$Server;Database=$database;User Id=$login;Password=$password;TrustServerCertificate=True"
# Every login can enter these three system databases. The application cannot start without them.
$others = Invoke-Sql "$limited;Pooling=False" "SELECT COUNT(*) FROM sys.databases WHERE HAS_DBACCESS(name) = 1 AND name NOT IN ('$database', 'master', 'tempdb', 'msdb')"
$isAdmin = Invoke-Sql "$limited;Pooling=False" "SELECT IS_SRVROLEMEMBER('sysadmin')"
if ($others -ne 0 -or $isAdmin -ne 0) {
    Write-Host "Stopped: $login can reach $others other databases (server administrator: $isAdmin). The connection of the application was not changed."
    exit 1
}

& dotnet user-secrets set 'ConnectionStrings:DefaultConnection' $limited --project $project | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'The connection could not be saved.' }
Write-Host "Passed: the application now signs in as $login, which can use only $database. Restart the application."
