# Switches the monster pictures of the PC-98 (or PC-8801) images #1–#3 between the MSX2 pictures and the original ones.
#
#   tools\msxpics\switch-pictures.ps1 msx        MSX2 pictures
#   tools\msxpics\switch-pictures.ps1 original   original pictures (from the untouched images in media_org)
#   tools\msxpics\switch-pictures.ps1 status     which pictures each image holds
#
# Options: -Platform PC98 (default) or PC88, -Media <folder> (default: media), -Original <folder> (default: media_org).
# Only 400.MONSTERS and 200.MONSTERS are rewritten, so characters and play progress stay.
# Each image that changes gets a backup "name.bak_date-time" first. Close the emulator before switching.
param(
    [Parameter(Mandatory)][ValidateSet('msx', 'original', 'status')][string]$Mode,
    [ValidateSet('PC98', 'PC88')][string]$Platform = 'PC98',
    [string]$Media,
    [string]$Original
)

$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..\..')
if (-not $Media) { $Media = Join-Path $repo 'media' }
if (-not $Original) { $Original = Join-Path $repo 'media_org' }

$folder, $extension = if ($Platform -eq 'PC98') { 'NEC PC-9801', 'fdi' } else { 'NEC PC-8801', 'd88' }
$scenarios = 'I - Proving Grounds of the Mad Overlord', 'II - Knight of Diamonds', 'III - Legacy of Llylgamyn'

dotnet build (Join-Path $PSScriptRoot 'MsxPics.csproj') -c Release --nologo -v quiet | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'The build of msxpics failed.' }
$exe = Get-ChildItem (Join-Path $PSScriptRoot 'bin') -Recurse -Filter msxpics.exe |
    Where-Object FullName -like '*Release*' | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $exe) { throw 'msxpics.exe was not found after the build.' }

$failed = 0
foreach ($scenario in $scenarios) {
    $image = Join-Path $Media "$folder\${Platform}_Wizardry $scenario.$extension"
    $msx = Join-Path $Media "MSX\MSX_Wizardry $scenario.dsk"
    $untouched = Join-Path $Original "$folder\${Platform}_Wizardry $scenario.$extension"
    if (-not (Test-Path $image)) { Write-Warning "Not found: $image"; continue }

    switch ($Mode) {
        'msx' { & $exe.FullName msx $image $msx }
        'original' { & $exe.FullName restore $image $untouched }
        'status' { & $exe.FullName status $image $msx $untouched }
    }
    if ($LASTEXITCODE -ne 0) { $failed++ }
}
if ($failed -gt 0) { throw "$failed image(s) failed." }
