# Rebuilds the SEP490 v2 reports and workbooks, then lets Word update the tables of contents and export PDFs,
# and Excel store the calculated values of the workbook formulas.
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$env:PYTHONUTF8 = "1"
$v2 = Split-Path $PSScriptRoot -Parent
python record_old.py gen_r1 gen_r2 gen_r3 gen_r4 gen_r5 gen_r6
python diagrams_v2.py
python diagrams_vp.py
python vpstate.py
python vpclass.py
python api_v2.py
python gen_xlsx.py
$xl = New-Object -ComObject Excel.Application; $xl.Visible = $false; $xl.DisplayAlerts = $false
try { foreach ($n in @("SEP490_Report5_Test_Cases.xlsx", "SEP490_Report5_Unit_Test.xlsx")) { $wb = $xl.Workbooks.Open((Join-Path $v2 $n)); $xl.CalculateFull(); $wb.Save(); $wb.Close($false) } }
finally { $xl.Quit(); [System.Runtime.InteropServices.Marshal]::ReleaseComObject($xl) | Out-Null }
python build.py
$pdf = Join-Path $v2 "pdf"; New-Item -ItemType Directory -Force $pdf | Out-Null
$fin = Join-Path (Split-Path $v2 -Parent) "Report\build\word_finalize.ps1"
Get-ChildItem $v2 -Filter "SEP490_Report*.docx" | ForEach-Object {
    $out = & $fin -DocxPath $_.FullName -PdfPath (Join-Path $pdf ($_.BaseName + ".pdf"))
    "$($_.Name): $out"
}
