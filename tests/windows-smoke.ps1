# Runs the real Windows app, opens every page, saves a screenshot of each and checks it stays up.
#   tests/windows-smoke.ps1 path\to\EasyNotch.exe screenshot-folder
param([string]$Exe, [string]$Out)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null

function Save-Screen($name) {
    $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
    $bmp.Save((Join-Path $Out "$name.png"))
    $g.Dispose(); $bmp.Dispose()
}

foreach ($page in 'clock','weather','media','focus','notes','clipboard','notifications','messages','mixer','about','settings') {
    $p = Start-Process $Exe -ArgumentList '--open', $page -PassThru
    Start-Sleep 5
    if ($p.HasExited) { throw "Easy Notch stopped on the $page page (code $($p.ExitCode))" }
    Save-Screen $page
    Stop-Process $p; $p.WaitForExit()
    Write-Host "ok: $page"
}
