# Kiểm thử tích hợp cho Phần mềm Quản lý Nhà trọ.
#  1. Build ứng dụng (tự tải gói NuGet)
#  2. Tạo database kiểm thử RIÊNG (QuanLyNhaTro_Test) từ db/db/QuanLyNhaTro.sql — không đụng database thật
#  3. Chạy Harness: mở các màn hình thật của ứng dụng, điền form, bấm nút, kiểm tra dữ liệu trong DB
#
# Cách chạy (PowerShell):   powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1
# Dùng SQL Server khác LocalDB: -Server ".\SQLEXPRESS"
param(
    [string]$Server = '(localdb)\MSSQLLocalDB'
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8

$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $PSScriptRoot 'out'
$testDb = 'QuanLyNhaTro_Test'

# --- Tìm MSBuild và trình biên dịch C# của Visual Studio ---
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) { throw 'Không tìm thấy Visual Studio (cần VS 2019 trở lên, workload ".NET desktop development").' }
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\amd64\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'Không tìm thấy MSBuild.' }
$csc = Join-Path (Split-Path (Split-Path $msbuild)) 'Roslyn\csc.exe'
$refs = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7.2'
if (-not (Test-Path $refs)) { throw 'Thiếu .NET Framework 4.7.2 Developer Pack.' }

# --- 1. Build ---
Write-Host '== Build ứng dụng ==' -ForegroundColor Cyan
& $msbuild (Join-Path $root 'PMQLNhaTro\PMQLNhaTro\PMQLNhaTro.sln') -restore -p:RestorePackagesConfig=true `
    -p:Configuration=Debug "-p:OutDir=$out/" -v:minimal -nologo
if ($LASTEXITCODE -ne 0) { throw 'Build ứng dụng thất bại.' }

& $csc -nologo -out:(Join-Path $out 'Harness.exe') `
    "-r:$refs\PresentationFramework.dll" "-r:$refs\PresentationCore.dll" "-r:$refs\WindowsBase.dll" `
    "-r:$refs\System.Xaml.dll" "-r:$refs\System.Data.dll" "-r:$refs\System.Configuration.dll" `
    "-r:$refs\System.Core.dll" "-r:$refs\System.dll" (Join-Path $PSScriptRoot 'Harness.cs')
if ($LASTEXITCODE -ne 0) { throw 'Biên dịch Harness thất bại.' }

$config = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Harness.exe.config'))
$config = $config.Replace('(localdb)\MSSQLLocalDB', $Server)
[IO.File]::WriteAllText((Join-Path $out 'Harness.exe.config'), $config, (New-Object Text.UTF8Encoding $true))

# --- 2. Database kiểm thử ---
Write-Host "== Tạo database kiểm thử $testDb trên $Server ==" -ForegroundColor Cyan
function Invoke-SqlBatches([string]$connectionString, [string]$sql) {
    $conn = New-Object System.Data.SqlClient.SqlConnection $connectionString
    $conn.Open()
    try {
        foreach ($batch in [regex]::Split($sql, '(?im)^\s*GO\s*$')) {
            if ($batch.Trim()) {
                $cmd = $conn.CreateCommand()
                $cmd.CommandText = $batch
                $cmd.CommandTimeout = 120
                [void]$cmd.ExecuteNonQuery()
            }
        }
    }
    finally { $conn.Close() }
}

Invoke-SqlBatches "Server=$Server;Database=master;Integrated Security=True" @"
IF DB_ID('$testDb') IS NOT NULL
BEGIN
    ALTER DATABASE [$testDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$testDb];
END
CREATE DATABASE [$testDb];
"@

# Lấy phần tạo bảng + dữ liệu mẫu (bỏ CREATE DATABASE / USE QuanLyNhaTro ở đầu script)
$script = [IO.File]::ReadAllText((Join-Path $root 'db\db\QuanLyNhaTro.sql'), [Text.Encoding]::UTF8)
$match = [regex]::Match($script, '(?im)^USE \[QuanLyNhaTro\]\s*\r?\nGO\s*\r?\n')
if (-not $match.Success) { throw 'Không tìm thấy "USE [QuanLyNhaTro]" trong script SQL.' }
Invoke-SqlBatches "Server=$Server;Database=$testDb;Integrated Security=True" $script.Substring($match.Index + $match.Length)

# --- 3. Chạy kiểm thử ---
Write-Host '== Chạy kiểm thử ==' -ForegroundColor Cyan
& (Join-Path $out 'Harness.exe') (Join-Path $out 'PMQLNhaTro.exe')
exit $LASTEXITCODE
