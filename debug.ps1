param(
    [string]$SaveName = "Agent",
    [switch]$SkipBuild = $false
)

Write-Host "=== RimWorld MCP Dev Cycle ==="

# 1. Kill RimWorld
$proc = Get-Process -Name "RimWorldWin64" -ErrorAction SilentlyContinue
if ($proc) {
    Write-Host "Killing RimWorld (PID: $($proc.Id))..."
    Stop-Process -Name "RimWorldWin64" -Force
    Start-Sleep 2
}

# 2. Build
if (-not $SkipBuild) {
    Write-Host "`nBuilding..."
    & "E:\Project\RimWorld-MCP\build.ps1"
    if ($LASTEXITCODE -ne 0) { exit 1 }
}

# 3. Deploy
Copy-Item "E:\Project\RimWorld-MCP\RimWorld-MCP-Mod\Assemblies\RimWorldMCP.dll" "D:\STEAM\steamapps\common\RimWorld\Mods\RimWorld-MCP\Assemblies\" -Force

# 4. Start RimWorld
Write-Host "`nStarting RimWorld..."
Start-Process -FilePath "D:\STEAM\steamapps\common\RimWorld\RimWorldWin64.exe"

# 5. Wait for HTTP server
Write-Host "Waiting for mod..."
for ($i = 1; $i -le 30; $i++) {
    Start-Sleep -Seconds 2
    try { $r = Invoke-WebRequest "http://localhost:5199/api/health" -UseBasicParsing -TimeoutSec 1 -ErrorAction Stop; if ($r.Content -match "ok") { Write-Host "Mod online (${i}s)"; break } } catch { }
}

Write-Host "`nRimWorld is running. Load your save game."
Write-Host "I'll automatically detect when it's ready."
Write-Host ""

# 6. Wait for save load (poll pawns)
for ($i = 1; $i -le 120; $i++) {
    Start-Sleep -Seconds 2
    try {
        $r = Invoke-WebRequest "http://localhost:5199/api/pawns" -UseBasicParsing -TimeoutSec 1 -ErrorAction Stop
        $c = $r.Content
        if ($c -and $c.Length -gt 5 -and $c -ne "[]") {
            Write-Host "Save detected! Pawns online."
            Write-Host ""
            Write-Host "=== RimWorld MCP API Ready ==="
            Write-Host "Pawns: $c"
            Write-Host ""
            Write-Host "Next: \`.\debug.ps1\` to rebuild and restart"
            Write-Host "API:   http://localhost:5199/api/"
            exit 0
        }
    } catch { }
}
Write-Host "Timeout waiting for save load."