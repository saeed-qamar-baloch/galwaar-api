# Run this script ONCE to download Tesseract HIGH-ACCURACY language data for OCR.
# Uses tessdata_best (not the standard tessdata) — much better recognition for
# Arabic and Urdu Nastaleeq script used in InPage-generated Balochi PDFs.
#
# Open PowerShell in the RekhtaBalochi folder and run:
#   .\Setup-Tessdata.ps1

$tessdata = "$PSScriptRoot\tessdata"
New-Item -ItemType Directory -Force -Path $tessdata | Out-Null

# tessdata_best — high-accuracy training data (~8 MB each, vs ~1.7 MB standard)
# Required for Nastaleeq script recognition. Standard tessdata misses most glyphs.
$files = @{
    "ara.traineddata" = "https://github.com/tesseract-ocr/tessdata_best/raw/main/ara.traineddata"
    "urd.traineddata" = "https://github.com/tesseract-ocr/tessdata_best/raw/main/urd.traineddata"
}

foreach ($name in $files.Keys) {
    $dest = Join-Path $tessdata $name
    if (Test-Path $dest) {
        $sizeMB = [math]::Round((Get-Item $dest).Length / 1MB, 1)
        if ($sizeMB -lt 3) {
            Write-Host "  [UPD] $name exists but is small ($sizeMB MB) — replacing with tessdata_best..." -ForegroundColor Yellow
            Remove-Item $dest -Force
        } else {
            Write-Host "  [SKIP] $name already exists ($sizeMB MB)" -ForegroundColor Yellow
            continue
        }
    }
    Write-Host "  [DOWN] Downloading $name from tessdata_best..." -ForegroundColor Cyan
    Invoke-WebRequest -Uri $files[$name] -OutFile $dest -UseBasicParsing
    Write-Host "  [ OK ] $name saved ($([math]::Round((Get-Item $dest).Length/1MB,1)) MB)" -ForegroundColor Green
}

Write-Host "`nTessdata setup complete (tessdata_best). Files in: $tessdata" -ForegroundColor Green
Write-Host "Restart the backend server for changes to take effect." -ForegroundColor Cyan
