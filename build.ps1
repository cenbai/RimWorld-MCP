param(
    [switch]$Install = $false
)

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$managedDir = "D:\STEAM\steamapps\common\RimWorld\RimWorldWin64_Data\Managed"
$modDir = "E:\Project\RimWorld-MCP\RimWorld-MCP-Mod"
$installDir = "D:\STEAM\steamapps\common\RimWorld\Mods\RimWorld-MCP"

$refs = @(
    "$managedDir\mscorlib.dll",
    "$managedDir\netstandard.dll",
    "$managedDir\System.dll",
    "$managedDir\System.Core.dll",
    "$managedDir\System.Xml.dll",
    "$managedDir\Assembly-CSharp.dll",
    "$managedDir\Unity.Mathematics.dll",
    "$managedDir\UnityEngine.CoreModule.dll",
    "$managedDir\UnityEngine.dll",
    "$managedDir\UnityEngine.IMGUIModule.dll",
    "$managedDir\UnityEngine.TextRenderingModule.dll",
    "$managedDir\UnityEngine.JSONSerializeModule.dll"
)

$srcFiles = @(
    "MCPMod.cs", "MCPController.cs", "PawnCommands.cs", "MapScanner.cs", "DebugHelper.cs", "MCPTickBehavior.cs", "JobSearch.cs"
)

$srcArgs = ($srcFiles | ForEach-Object { "`"$modDir\$_`"" }) -join " "
$refArgs = ($refs | ForEach-Object { "/reference:`"$_`"" }) -join " "

Write-Host "=== Building RimWorld MCP Mod ==="

$cmd = "& `"$csc`" /target:library /out:`"$modDir\Assemblies\RimWorldMCP.dll`" /nostdlib /noconfig $refArgs $srcArgs 2>&1"
$result = Invoke-Expression $cmd

if ($LASTEXITCODE -eq 0) {
    Write-Host "BUILD OK"
    
    if ($Install) {
        if (-not (Test-Path $installDir)) { New-Item -ItemType Directory -Path $installDir -Force | Out-Null }
        if (-not (Test-Path "$installDir\About")) { New-Item -ItemType Directory -Path "$installDir\About" -Force | Out-Null }
        if (-not (Test-Path "$installDir\Assemblies")) { New-Item -ItemType Directory -Path "$installDir\Assemblies" -Force | Out-Null }
        
        Copy-Item "$modDir\About\About.xml" "$installDir\About\" -Force
        Copy-Item "$modDir\Assemblies\RimWorldMCP.dll" "$installDir\Assemblies\" -Force
        
        Write-Host "INSTALL OK -> $installDir"
    }
} else {
    Write-Host "BUILD FAILED"
    $result
}
