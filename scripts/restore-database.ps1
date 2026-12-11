[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$HostName,

    [string]$Username = 'postgres',

    [int]$Port = 5432,

    [Parameter(Mandatory = $true)]
    [string]$BackupFile,

    [Parameter(Mandatory = $true)]
    [string]$TargetDatabase
)

$ErrorActionPreference = 'Stop'
$psql = (Get-Command 'psql' -ErrorAction Stop).Source
$createdb = (Get-Command 'createdb' -ErrorAction Stop).Source
$pgRestore = (Get-Command 'pg_restore' -ErrorAction Stop).Source
$backupPath = [System.IO.Path]::GetFullPath($BackupFile)
if (-not (Test-Path -LiteralPath $backupPath -PathType Leaf)) {
    throw "No existe el archivo de backup: $backupPath"
}

$verification = & $pgRestore --list $backupPath
if ($LASTEXITCODE -ne 0) {
    throw "El archivo no es un backup PostgreSQL válido. $($verification -join ' ')"
}

$targetLiteral = $TargetDatabase.Replace("'", "''")
$databaseExistsQuery = "SELECT 1 FROM pg_database WHERE datname = '$targetLiteral';"
$databaseExistsResult = & $psql --host=$HostName --port=$Port --username=$Username --dbname=postgres --tuples-only --no-align --set=ON_ERROR_STOP=1 --command=$databaseExistsQuery --no-password
if ($LASTEXITCODE -ne 0) {
    throw "No se pudo comprobar si existe la base destino. $($databaseExistsResult -join ' ')"
}
if (($databaseExistsResult -join '').Trim() -eq '1') {
    throw "La base destino '$TargetDatabase' ya existe. Restaura a un nombre nuevo; el script no sobrescribe bases."
}

$createResult = & $createdb --host=$HostName --port=$Port --username=$Username --no-password $TargetDatabase
if ($LASTEXITCODE -ne 0) {
    throw "No se pudo crear la base de destino. $($createResult -join ' ')"
}

$restoreResult = & $pgRestore --exit-on-error --host=$HostName --port=$Port --username=$Username --dbname=$TargetDatabase --no-password $backupPath
if ($LASTEXITCODE -ne 0) {
    throw "La restauración de PostgreSQL falló. $($restoreResult -join ' ')"
}

Write-Output "Restauración completada en la base PostgreSQL '$TargetDatabase'."