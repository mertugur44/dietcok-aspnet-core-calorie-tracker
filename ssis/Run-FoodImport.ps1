param(
    [string]$Workbook = (Join-Path $PSScriptRoot 'Foods.xlsx'),
    [string]$Database = 'DietCokEtl'
)

$ErrorActionPreference = 'Stop'
if (-not [Environment]::Is64BitProcess -or $PSVersionTable.PSEdition -ne 'Desktop') {
    throw 'Use 64-bit Windows PowerShell 5.1.'
}
[void][Reflection.Assembly]::Load('Microsoft.SqlServer.ManagedDTS, Version=16.0.0.0, Culture=neutral, PublicKeyToken=89845dcd8080cc91')
$secretFile = Join-Path $env:APPDATA 'Microsoft\UserSecrets\DietCok-CalorieTracker-Development\secrets.json'
$secret = (Get-Content $secretFile -Raw -Encoding UTF8 | ConvertFrom-Json).'ConnectionStrings:SqlServer'
$settings = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($secret)
$connection = [System.Data.OleDb.OleDbConnectionStringBuilder]::new()
$connection.Provider = 'MSOLEDBSQL19'
$connection['Data Source'] = $settings.DataSource
$connection['Initial Catalog'] = $Database
$connection['User ID'] = $settings.UserID
$connection['Password'] = $settings.Password
$connection['Use Encryption for Data'] = 'Mandatory'
$connection['Trust Server Certificate'] = $settings.TrustServerCertificate
$connection['Persist Security Info'] = $false

$app = [Microsoft.SqlServer.Dts.Runtime.Application]::new()
$package = $app.LoadPackage((Join-Path $PSScriptRoot 'FoodImport.dtsx'), $null)
$package.Connections['Database'].ConnectionString = $connection.ConnectionString
$package.Connections['Workbook'].Properties['ExcelFilePath'].SetValue($package.Connections['Workbook'], (Resolve-Path $Workbook).Path)
$timer = [Diagnostics.Stopwatch]::StartNew()
$result = $package.Execute()
$timer.Stop()
if ($result -ne 'Success') {
    foreach ($errorItem in $package.Errors) {
        Write-Warning ($errorItem.Description.Replace($settings.Password, '***'))
    }
    throw "SSIS execution failed ($result)."
}
[pscustomobject]@{ Result = $result; ElapsedMs = $timer.Elapsed.TotalMilliseconds }
