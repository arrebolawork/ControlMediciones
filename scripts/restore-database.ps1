[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Server,

    [Parameter(Mandatory = $true)]
    [string]$BackupFile,

    [Parameter(Mandatory = $true)]
    [string]$TargetDatabase,

    [Parameter(Mandatory = $true)]
    [string]$LogicalDataName,

    [Parameter(Mandatory = $true)]
    [string]$LogicalLogName,

    [Parameter(Mandatory = $true)]
    [string]$DataDirectory,

    [Parameter(Mandatory = $true)]
    [string]$LogDirectory
)

$ErrorActionPreference = 'Stop'
$sqlcmd = (Get-Command 'sqlcmd' -ErrorAction Stop).Source
$backupPath = [System.IO.Path]::GetFullPath($BackupFile)
if (-not (Test-Path -LiteralPath $backupPath -PathType Leaf)) {
    throw "No existe el archivo de backup: $backupPath"
}

$targetIdentifier = $TargetDatabase.Replace(']', ']]')
$targetLiteral = $TargetDatabase.Replace("'", "''")
$backupLiteral = $backupPath.Replace("'", "''")
$logicalDataLiteral = $LogicalDataName.Replace("'", "''")
$logicalLogLiteral = $LogicalLogName.Replace("'", "''")
$safeTargetName = $TargetDatabase -replace '[^A-Za-z0-9_-]', '_'
$dataPath = [System.IO.Path]::Combine([System.IO.Path]::GetFullPath($DataDirectory), "${safeTargetName}.mdf").Replace("'", "''")
$logPath = [System.IO.Path]::Combine([System.IO.Path]::GetFullPath($LogDirectory), "${safeTargetName}_log.ldf").Replace("'", "''")

$databaseExistsQuery = "SET NOCOUNT ON; SELECT CASE WHEN DB_ID(N'$targetLiteral') IS NULL THEN 0 ELSE 1 END;"
$databaseExistsResult = & $sqlcmd -S $Server -d 'master' -E -b -h '-1' -W -Q $databaseExistsQuery
if ($LASTEXITCODE -ne 0) {
    throw "No se pudo comprobar el estado de la base destino. $($databaseExistsResult -join ' ')"
}
if (($databaseExistsResult -join '').Trim() -ne '0') {
    throw "La base destino '$TargetDatabase' ya existe. Restaura a un nombre nuevo; el script no sobrescribe bases."
}

$verifyQuery = "RESTORE VERIFYONLY FROM DISK = N'$backupLiteral' WITH CHECKSUM;"
$verifyResult = & $sqlcmd -S $Server -d 'master' -E -b -Q $verifyQuery
if ($LASTEXITCODE -ne 0) {
    throw "El backup no superó RESTORE VERIFYONLY. $($verifyResult -join ' ')"
}

$restoreQuery = @"
RESTORE DATABASE [$targetIdentifier]
FROM DISK = N'$backupLiteral'
WITH MOVE N'$logicalDataLiteral' TO N'$dataPath',
     MOVE N'$logicalLogLiteral' TO N'$logPath',
     CHECKSUM, RECOVERY;
"@
$restoreResult = & $sqlcmd -S $Server -d 'master' -E -b -Q $restoreQuery
if ($LASTEXITCODE -ne 0) {
    throw "La restauración falló. Comprueba los nombres lógicos y las rutas del servidor SQL. $($restoreResult -join ' ')"
}

Write-Output "Restauración completada en la base '$TargetDatabase'."