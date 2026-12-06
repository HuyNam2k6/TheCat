<#
.SYNOPSIS
    Installs the bundled 33 Unity Agent Skills and official Unity Plugin onto this machine or into a specific project.

.DESCRIPTION
    Supports Windows PowerShell 5.1+ and PowerShell 7+.
    By default installs:
      1. All 33 skills into "$HOME\.agents\skills\" (compatible with Antigravity, Claude Code, Codex, Gemini CLI)
      2. The full Unity plugin into "$HOME\.gemini\config\plugins\unity\"

.PARAMETER Target
    All (default): install both global skills and Antigravity Unity plugin.
    SkillsOnly:    install only the 33 skills into "$HOME\.agents\skills\".
    PluginOnly:    install only the plugin folder into "$HOME\.gemini\config\plugins\unity\".

.PARAMETER ProjectDir
    Optional path to a specific Unity project root. When provided, installs the 33 skills into
    "<ProjectDir>\.agents\skills\" instead of touching global user directories.

.PARAMETER DryRun
    Preview planned copy actions without modifying any files.

.EXAMPLE
    .\install-skills.ps1
.EXAMPLE
    .\install-skills.ps1 -Target SkillsOnly
.EXAMPLE
    .\install-skills.ps1 -ProjectDir "D:\Games\MyUnity6Game"
.EXAMPLE
    .\install-skills.ps1 -DryRun
#>
[CmdletBinding()]
param(
    [ValidateSet("All", "SkillsOnly", "PluginOnly")]
    [string]$Target = "All",

    [string]$ProjectDir = "",

    [switch]$DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$pluginSource = Join-Path $scriptRoot "unity-plugin"
$skillsSource = Join-Path $pluginSource "skills"

if (-not (Test-Path $skillsSource)) {
    throw "Bundled Unity skills directory not found at: $skillsSource"
}

$skillDirs = Get-ChildItem -Path $skillsSource -Directory | Sort-Object Name
if ($skillDirs.Count -eq 0) {
    throw "No skill directories found under: $skillsSource"
}

function Copy-DirectoryClean {
    param(
        [Parameter(Mandatory = $true)][string]$SourcePath,
        [Parameter(Mandatory = $true)][string]$DestinationPath,
        [switch]$PreviewOnly
    )

    if ($PreviewOnly) {
        Write-Host "[DRY-RUN] Sync $SourcePath -> $DestinationPath" -ForegroundColor DarkYellow
        return
    }

    if (Test-Path $DestinationPath) {
        Remove-Item -Path $DestinationPath -Recurse -Force
    }

    $parent = Split-Path -Parent $DestinationPath
    if (-not (Test-Path $parent)) {
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
    }

    Copy-Item -Path $SourcePath -Destination $DestinationPath -Recurse -Force
}

Write-Host ""
Write-Host "=== He Core - Unity Agent Skills Installer ($($skillDirs.Count) skills) ===" -ForegroundColor Cyan

if (-not [string]::IsNullOrWhiteSpace($ProjectDir)) {
    $resolvedProject = [System.IO.Path]::GetFullPath($ProjectDir)
    $projectSkillsDest = Join-Path $resolvedProject ".agents\skills"
    Write-Host "Mode: Project-local install -> $projectSkillsDest" -ForegroundColor Yellow

    foreach ($skill in $skillDirs) {
        $destSkill = Join-Path $projectSkillsDest $skill.Name
        Copy-DirectoryClean -SourcePath $skill.FullName -DestinationPath $destSkill -PreviewOnly:$DryRun
    }

    if (-not $DryRun) {
        Write-Host "[OK] Installed $($skillDirs.Count) Unity skills into project: $projectSkillsDest" -ForegroundColor Green
    }
    exit 0
}

$homeDir = $env:USERPROFILE
if ([string]::IsNullOrWhiteSpace($homeDir)) {
    $homeDir = $HOME
}

if ($Target -eq "All" -or $Target -eq "SkillsOnly") {
    $globalSkillsDest = Join-Path $homeDir ".agents\skills"
    Write-Host "Installing $($skillDirs.Count) skills -> $globalSkillsDest" -ForegroundColor Yellow

    foreach ($skill in $skillDirs) {
        $destSkill = Join-Path $globalSkillsDest $skill.Name
        Copy-DirectoryClean -SourcePath $skill.FullName -DestinationPath $destSkill -PreviewOnly:$DryRun
    }

    if (-not $DryRun) {
        Write-Host "[OK] Installed $($skillDirs.Count) Unity skills into: $globalSkillsDest" -ForegroundColor Green
    }
}

if ($Target -eq "All" -or $Target -eq "PluginOnly") {
    $pluginDest = Join-Path $homeDir ".gemini\config\plugins\unity"
    Write-Host "Installing Unity plugin -> $pluginDest" -ForegroundColor Yellow
    Copy-DirectoryClean -SourcePath $pluginSource -DestinationPath $pluginDest -PreviewOnly:$DryRun

    if (-not $DryRun) {
        Write-Host "[OK] Installed Unity plugin into: $pluginDest" -ForegroundColor Green
    }
}

Write-Host ""
if ($DryRun) {
    Write-Host "Dry run complete. No files were modified." -ForegroundColor Cyan
} else {
    Write-Host "Done! Restart your AI IDE / agent session to reload newly installed Unity skills." -ForegroundColor Green
}
