# Applies and undoes all migrations on a new, empty SQL Server database, then removes that database.
# Usage: powershell -File scripts/check-migrations.ps1 [-Server localhost] [-Database CollegeERPv2_MigrationTest]
# Signs in to SQL Server as the current Windows user, who must be allowed to create databases.
param(
    [string]$Server = 'localhost',
    [string]$Database = 'CollegeERPv2_MigrationTest'
)
$ErrorActionPreference = 'Stop'

# The name rule keeps this script away from every real database.
if ($Database -notmatch '^[A-Za-z0-9_]+_MigrationTest$') {
    Write-Host "Refused: '$Database' is not a test database. Its name must end with _MigrationTest."
    exit 1
}

function Invoke-Sql([string]$Catalog, [string]$Sql) {
    $connection = New-Object System.Data.SqlClient.SqlConnection "Server=$Server;Database=$Catalog;Integrated Security=True;Pooling=False"
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $Sql
        return $command.ExecuteScalar()
    }
    finally { $connection.Dispose() }
}

function Invoke-Migration([string]$Target) {
    $project = Join-Path $PSScriptRoot '..\src\CollegeERP'
    $arguments = @('ef', 'database', 'update') + @($Target | Where-Object { $_ }) + @('--project', $project)
    & dotnet @arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'The migration command failed.' }
}

$countTables = "SELECT COUNT(*) FROM sys.tables WHERE name <> '__EFMigrationsHistory'"
if ((Invoke-Sql 'master' "SELECT COUNT(*) FROM sys.databases WHERE name = '$Database'") -ne 0) {
    Write-Host "Refused: the database '$Database' already exists. Check what it holds and remove it first."
    exit 1
}

$before = $env:ConnectionStrings__DefaultConnection
Invoke-Sql 'master' "CREATE DATABASE [$Database]" | Out-Null
try {
    # This setting wins over the user secrets, so the real database is never used here.
    $env:ConnectionStrings__DefaultConnection = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True"
    Invoke-Migration ''
    $applied = Invoke-Sql $Database $countTables
    if ($applied -eq 0) { throw 'No tables were created.' }
    Invoke-Migration '0'
    $left = Invoke-Sql $Database $countTables
    if ($left -ne 0) { throw "$left tables were left after undoing the migrations." }
    Write-Host "Passed: $applied tables were created, and undoing the migrations removed all of them."
}
finally {
    $env:ConnectionStrings__DefaultConnection = $before
    Invoke-Sql 'master' "ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$Database]" | Out-Null
}
