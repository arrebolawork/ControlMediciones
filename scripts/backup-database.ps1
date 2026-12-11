[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$HostName,

    [string]$Username = 'postgres',

    [int]$Port = 5432,

    [Parameter(Mandatory = $true)]
    [string]$BackupDirectory,

    [string]$Database = 'ControlMediciones'
)

$ErrorActionPreference = 'Stop'
$pgDump = (Get-Command 'pg_dump' -ErrorAction Stop).Source
$pgRestore = (Get-Command 'pg_restore' -ErrorAction Stop).Source
$safeDatabaseName = $Database -replace '[^A-Za-z0-9_-]', '_'
$directory = [System.IO.Path]::GetFullPath($BackupDirectory)

if (-not (Test-Path -LiteralPath $directory -PathType Container)) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}

$timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$backupFile = [System.IO.Path]::Combine($directory, "${safeDatabaseName}_${timestamp}.dump")

$output = & $pgDump --host=$HostName --port=$Port --username=$Username --dbname=$Database --format=custom --file=$backupFile --no-password
if ($LASTEXITCODE -ne 0) {
    throw "El backup de PostgreSQL falló. $($output -join ' ')"
}

if (-not (Test-Path -LiteralPath $backupFile -PathType Leaf) -or (Get-Item -LiteralPath $backupFile).Length -eq 0) {
    throw 'pg_dump no creó un archivo de backup válido.'
}

$verification = & $pgRestore --list $backupFile
if ($LASTEXITCODE -ne 0) {
    throw "El backup no superó la verificación de pg_restore. $($verification -join ' ')"
}

Write-Output $backupFile