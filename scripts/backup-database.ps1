[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Server,

    [Parameter(Mandatory = $true)]
    [string]$BackupDirectory,

    [string]$Database = 'ControlMediciones'
)

$ErrorActionPreference = 'Stop'
$sqlcmd = (Get-Command 'sqlcmd' -ErrorAction Stop).Source
$databaseIdentifier = $Database.Replace(']', ']]')
$safeDatabaseName = $Database -replace '[^A-Za-z0-9_-]', '_'
$directory = [System.IO.Path]::GetFullPath($BackupDirectory)

if (-not (Test-Path -LiteralPath $directory -PathType Container)) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}

$timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$backupFile = [System.IO.Path]::Combine($directory, "${safeDatabaseName}_${timestamp}.bak")
$backupPath = $backupFile.Replace("'", "''")
$query = "BACKUP DATABASE [$databaseIdentifier] TO DISK = N'$backupPath' WITH CHECKSUM, INIT; RESTORE VERIFYONLY FROM DISK = N'$backupPath' WITH CHECKSUM;"

$output = & $sqlcmd -S $Server -d 'master' -E -b -Q $query
if ($LASTEXITCODE -ne 0) {
    throw "El backup o su verificación fallaron. $($output -join ' ')"
}

Write-Output $backupFile