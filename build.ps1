#requires -Version 7.0
[CmdletBinding()]
param([switch] $Verify)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) {
    throw '请在 Windows 桌面环境构建零号桌宠。'
}

# Every build gets a fresh folder. No previous build or user file goes into the ZIP.
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$work = Join-Path $PSScriptRoot "artifacts/$stamp"
$publish = Join-Path $work 'publish'
$bundle = Join-Path $work 'bundle'
$samples = Join-Path $work 'samples'
$release = Join-Path $work 'release'
$licenses = Join-Path $bundle '运行库许可'
New-Item -ItemType Directory -Path $licenses, $samples, $release | Out-Null

function Invoke-ZeroPetTool {
    param([string] $Program, [string] $Folder, [string[]] $Options)
    $run = Start-Process -FilePath $Program -ArgumentList $Options -WorkingDirectory $Folder `
        -WindowStyle Hidden -Wait -PassThru
    if ($run.ExitCode -ne 0) {
        $file = Join-Path $Folder 'checks/error.txt'
        if (Test-Path -LiteralPath $file) { Get-Content -LiteralPath $file | Write-Warning }
        throw "零号桌宠 $Options 运行失败，退出码 $($run.ExitCode)"
    }
}

function New-ZeroPetArchive {
    param([string] $Source, [string] $Destination)
    [System.IO.Compression.ZipFile]::CreateFromDirectory(
        $Source, $Destination, [System.IO.Compression.CompressionLevel]::Optimal,
        $false, [System.Text.Encoding]::UTF8
    )
}

$project = Join-Path $PSScriptRoot 'src/ZeroPet.csproj'
dotnet publish $project -c Release -r win-x64 --self-contained true -o $publish `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=false
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish 失败。' }

# Include only the executable, user manual and the corresponding runtime notices.
$exe = Join-Path $bundle '零号桌宠.exe'
Copy-Item -LiteralPath (Join-Path $publish '零号桌宠.exe') -Destination $exe
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs/manual.txt') -Destination (Join-Path $bundle '使用说明.txt')
foreach ($file in 'DOTNET-LICENSE.txt', 'ThirdPartyNotices.txt', 'WindowsDesktop-LICENSE.txt') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "notices/$file") -Destination $licenses
}

$windowsZip = Join-Path $release 'ZeroPet-Windows-x64.zip'
$stickersZip = Join-Path $release 'ZeroPet-Stickers.zip'
New-ZeroPetArchive -Source $bundle -Destination $windowsZip
Invoke-ZeroPetTool -Program $exe -Folder $samples -Options '--samples'
$stickers = Join-Path $samples '表情包'
$items = @(Get-ChildItem -LiteralPath $stickers -Force)
if ($items.Count -ne 9 -or @($items | Where-Object { $_.PSIsContainer -or $_.Extension -ne '.gif' }).Count) {
    throw '导出的表情包文件不完整。'
}
New-ZeroPetArchive -Source $stickers -Destination $stickersZip

if ($Verify) {
    # Run a complete game and window tests from a clean extraction, using an isolated profile.
    $test = Join-Path $work 'test'
    [System.IO.Compression.ZipFile]::ExtractToDirectory($windowsZip, $test)
    $testExe = Join-Path $test '零号桌宠.exe'
    if ((Get-FileHash -LiteralPath $testExe).Hash -ne (Get-FileHash -LiteralPath $exe).Hash) {
        throw '解压后程序文件校验失败。'
    }
    Invoke-ZeroPetTool -Program $testExe -Folder $test -Options '--qa', '--full-game'
    $report = Join-Path $test 'checks/report.txt'
    $checks = @(Select-String -LiteralPath $report -Pattern '^PASS\s')
    if ($checks.Count -eq 0) { throw '未生成完整的测试报告。' }
    Write-Host "通过 $($checks.Count) 项测试，报告位于 $report"
}

$hashes = foreach ($file in $windowsZip, $stickersZip) {
    $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $([System.IO.Path]::GetFileName($file))"
}
Set-Content -LiteralPath (Join-Path $release 'SHA256SUMS.txt') -Value $hashes -Encoding ascii
Write-Host "发布文件位于 $release"
$hashes
