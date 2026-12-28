$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $dir

# 1. Generate a crisp multi-resolution TV app icon (16, 32, 48, 64, 256 px)
Add-Type -AssemblyName System.Drawing
$icoPath = Join-Path $dir 'CleanYourTV.ico'

function Render-AppIcon([int]$sz) {
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $m = [Math]::Max(1, [int]($sz * 0.045))
    $rect = New-Object System.Drawing.Rectangle($m, $m, ($sz - 2 * $m), ($sz - 2 * $m))
    $rad = [Math]::Max(4, [int]($sz * 0.24))
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($rect.X, $rect.Y, $rad * 2, $rad * 2, 180, 90)
    $path.AddArc($rect.Right - $rad * 2, $rect.Y, $rad * 2, $rad * 2, 270, 90)
    $path.AddArc($rect.Right - $rad * 2, $rect.Bottom - $rad * 2, $rad * 2, $rad * 2, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $rad * 2, $rad * 2, $rad * 2, 90, 90)
    $path.CloseFigure()

    # Deep midnight -> aurora cyan/emerald diagonal gradient
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point($sz, $sz)),
        [System.Drawing.Color]::FromArgb(255, 13, 19, 36),
        [System.Drawing.Color]::FromArgb(255, 6, 148, 162)
    )
    $g.FillPath($bgBrush, $path)

    # Subtle top glow sheen
    $sheenBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, $m)),
        (New-Object System.Drawing.Point(0, [int]($sz * 0.55))),
        [System.Drawing.Color]::FromArgb(60, 255, 255, 255),
        [System.Drawing.Color]::FromArgb(0, 255, 255, 255)
    )
    $g.FillPath($sheenBrush, $path)

    $penW = [Math]::Max(1.0, $sz * 0.024)
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(130, 255, 255, 255), $penW)
    $g.DrawPath($borderPen, $path)

    # Rounded TV bezel inside
    $tvX = [float]($sz * 0.20)
    $tvY = [float]($sz * 0.26)
    $tvW = [float]($sz * 0.60)
    $tvH = [float]($sz * 0.40)
    $tvR = [Math]::Max(2, [int]($sz * 0.06))
    $tvPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $tvPath.AddArc($tvX, $tvY, $tvR * 2, $tvR * 2, 180, 90)
    $tvPath.AddArc($tvX + $tvW - $tvR * 2, $tvY, $tvR * 2, $tvR * 2, 270, 90)
    $tvPath.AddArc($tvX + $tvW - $tvR * 2, $tvY + $tvH - $tvR * 2, $tvR * 2, $tvR * 2, 0, 90)
    $tvPath.AddArc($tvX, $tvY + $tvH - $tvR * 2, $tvR * 2, $tvR * 2, 90, 90)
    $tvPath.CloseFigure()

    $screenFill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(200, 9, 14, 24))
    $g.FillPath($screenFill, $tvPath)

    $tvPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, [Math]::Max(1.3, $sz * 0.048))
    $tvPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $tvPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawPath($tvPen, $tvPath)

    # Sleek wide stand bar
    $standY = [float]($sz * 0.745)
    $g.DrawLine($tvPen, [float]($sz * 0.36), $standY, [float]($sz * 0.64), $standY)

    # Crisp emerald play triangle centered inside screen
    $playBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 52, 211, 153))
    $pts = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF([float]($sz * 0.44), [float]($sz * 0.36))),
        (New-Object System.Drawing.PointF([float]($sz * 0.44), [float]($sz * 0.56))),
        (New-Object System.Drawing.PointF([float]($sz * 0.61), [float]($sz * 0.46)))
    )
    $g.FillPolygon($playBrush, $pts)

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()
    $ms.Dispose()
    $bmp.Dispose()
    return ,$bytes
}

$sizes = @(16, 32, 48, 64, 256)
$entries = @()
foreach ($s in $sizes) {
    $entries += ,(Render-AppIcon $s)
}

$fs = New-Object System.IO.FileStream($icoPath, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$sizes.Count)

$offset = 6 + ($sizes.Count * 16)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $data = $entries[$i]
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($dim)
    $bw.Write($dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $bw.Write($entries[$i])
}
$bw.Close()
$fs.Close()

# 2. Compile C# WPF executable with built-in .NET Framework 4.8 compiler + WebView2
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpfDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$outExe = Join-Path $dir 'CleanYourTV.exe'

$sources = @(
    'Models.cs',
    'Storage.cs',
    'SystemHelper.cs',
    'SoundEffects.cs',
    'AdbService.cs',
    'UiFactory.cs',
    'IconFactory.cs',
    'DigitalTvView.cs',
    'PhoneRemoteServer.cs',
    'EmbeddedWebView.cs',
    'LauncherView.cs',
    'AdbManagerView.cs',
    'Overlays.cs',
    'Program.cs'
)

$refs = @(
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\WindowsBase.dll",
    '/r:System.Xaml.dll',
    '/r:System.Web.Extensions.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:Microsoft.VisualBasic.dll',
    "/r:$dir\Microsoft.Web.WebView2.Core.dll",
    "/r:$dir\Microsoft.Web.WebView2.Wpf.dll"
)

$args = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    "/win32icon:$icoPath",
    "/out:$outExe"
) + $refs + $sources

Write-Host "Mengompilasi CleanYourTV.exe (x64 + WebView2 + Vector Icons)..." -ForegroundColor Cyan
& $csc $args
if ($LASTEXITCODE -ne 0) {
    throw "Kompilasi gagal dengan kode keluar $LASTEXITCODE"
}

Write-Host "BERHASIL! File executable dibuat di: $outExe" -ForegroundColor Green
Get-Item $outExe | Select-Object Name, Length, LastWriteTime
