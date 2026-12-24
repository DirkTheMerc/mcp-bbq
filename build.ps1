#Requires -Version 5.1
# Prepare a new local marketplace. Never write to Codex or an existing output.
if ($args.Count -ne 1 -or $args[0] -isnot [string] -or
    -not [string]::Equals($args[0],'-StageOnly',[StringComparison]::Ordinal) -or
    $MyInvocation.InvocationName -eq '.') { throw 'Use .\build.ps1 -StageOnly' }
$ErrorActionPreference = 'Stop'
function Assert-Plain([string]$path) {
    $item = Get-Item -LiteralPath $path -Force
    if ($item.LinkType -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Linked path refused: $path"
    }
}
$out = Join-Path $PSScriptRoot 'artifacts'
Assert-Plain $PSScriptRoot
if (!(Test-Path -LiteralPath $out)) { New-Item -ItemType Directory -Path $out | Out-Null }
Assert-Plain $out
$manifest = Get-Content -Raw -LiteralPath "$PSScriptRoot\plugin\plugin.json" | ConvertFrom-Json
if ($manifest.name -cne 'next-time-we-talk' -or $manifest.version -cne '1.7.0') { throw 'Unexpected package.' }
$stage = Join-Path $out ("bbq-1.7.0-" + [guid]::NewGuid().ToString('N'))
$plugin = Join-Path $stage 'plugins\next-time-we-talk'
foreach ($path in @($stage,"$stage\.agents","$stage\.agents\plugins","$stage\plugins",$plugin,
                    "$plugin\hooks","$plugin\skills","$plugin\skills\next-time-we-talk")) {
    New-Item -ItemType Directory -Path $path | Out-Null
    Assert-Plain $path
}
$files = @('plugin.json','mcp.json','hooks\hooks.json','skills\next-time-we-talk\SKILL.md')
foreach ($rel in $files) {
    $path = "$PSScriptRoot\plugin\$rel"
    Assert-Plain $path
    [IO.File]::Copy($path,"$plugin\$rel",$false)
}
[IO.File]::Copy("$PSScriptRoot\marketplace.json","$stage\.agents\plugins\marketplace.json",$false)
$csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$sources = foreach ($file in 'Program','Store','Db','Queue','Mcp','Hooks','Window','Alarm','Projects','Dashboard','Review','Alerts','Ordering','Views') {
    $path = "$PSScriptRoot\src\$file.cs"
    Assert-Plain $path
    $path
}
& $csc /noconfig /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$stage\Talk.exe" $sources
if ($LASTEXITCODE -ne 0) { throw 'Build failed. Do not use this output.' }
[IO.File]::Move("$stage\Talk.exe","$plugin\Talk.exe")
$hashes = [ordered]@{}
foreach ($rel in ($files + 'Talk.exe')) { $hashes[$rel.Replace('\','/')] = (Get-FileHash -LiteralPath "$plugin\$rel").Hash }
$hashes | ConvertTo-Json | Set-Content -LiteralPath "$stage\package.sha256.json" -Encoding UTF8
Write-Host "Staged BBQ 1.7.0 at $stage"
Write-Host 'REQUIRED after install or update: Codex Settings > Hooks > BBQ (or /hooks in Codex CLI).' -ForegroundColor Yellow
Write-Host 'Review SessionStart and UserPromptSubmit. Confirm both are trusted before opening a new chat.' -ForegroundColor Yellow
Write-Output $stage
