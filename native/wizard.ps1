# Compile the wizard side panel from the same Win32 resource as the tray.
Add-Type -AssemblyName System.Drawing
$panel=New-Object Drawing.Bitmap(328,628,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($panel)
$g.Clear([Drawing.Color]::FromArgb(245,245,246))
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$brush=New-Object Drawing.SolidBrush([Drawing.Color]::FromArgb(24,24,24))
$font=New-Object Drawing.Font("Segoe UI Semibold",46,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
$icon=New-Object Drawing.Icon((Resolve-Path src\moon.ico).Path,128,128)
$g.DrawIcon($icon,(New-Object Drawing.Rectangle(100,204,128,128)))
$f=New-Object Drawing.StringFormat
$f.Alignment=[Drawing.StringAlignment]::Center
$g.DrawString("Luna",$font,$brush,[Drawing.PointF]::new(164,339),$f)
$panel.Save((Join-Path $PSScriptRoot 'out\wizard.bmp'),[Drawing.Imaging.ImageFormat]::Bmp)
foreach($obj in $g,$panel,$icon,$brush,$font,$f){$obj.Dispose()}
