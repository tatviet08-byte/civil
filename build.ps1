# Build plugin cho các phiên bản Civil 3D đã cài trên máy và đóng gói bundle.
# Cách dùng:  .\build.ps1                (tự tìm các bản đã cài)
#             .\build.ps1 -Versions 2024,2025
param([int[]]$Versions)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not $Versions) {
    $Versions = 2020..2026 | Where-Object { Test-Path "C:\Program Files\Autodesk\AutoCAD $_\C3D\AeccDbMgd.dll" }
}
if (-not $Versions) { throw 'Không tìm thấy Civil 3D nào trong C:\Program Files\Autodesk.' }

dotnet test "$root\tests\RoadTcvn.Core.Tests" -c Release

$bundle = "$root\artifacts\RoadTcvn.bundle"
Remove-Item $bundle -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item "$root\bundle\RoadTcvn.bundle" $bundle -Recurse

foreach ($v in $Versions) {
    Write-Host "== Civil 3D $v ==" -ForegroundColor Cyan
    dotnet build "$root\src\RoadTcvn.Civil" -c Release -p:Civil3DVersion=$v
    New-Item "$bundle\Contents\$v" -ItemType Directory -Force | Out-Null
    Copy-Item "$root\artifacts\$v\*.dll" "$bundle\Contents\$v" -Force
    # File cấu hình để người dùng tự sửa layer/kiểu chữ mà không cần build lại
    Copy-Item "$root\data\drawing\*.json" "$bundle\Contents\$v" -Force
    Copy-Item "$root\data\standards\mat-cat-dien-hinh-*.json" "$bundle\Contents\$v" -Force
}
Write-Host "Xong. Chép $bundle vào %APPDATA%\Autodesk\ApplicationPlugins\" -ForegroundColor Green
