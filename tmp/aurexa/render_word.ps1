$ErrorActionPreference = 'Stop'
$reportPath = 'C:\gAME PROJECT\SLIDOO\output\aurexa\AUREXA_Mini_Project_Report.docx'
$pdfPath = 'C:\gAME PROJECT\SLIDOO\output\aurexa\AUREXA_Mini_Project_Report.pdf'
$wordApp = New-Object -ComObject Word.Application
$wordApp.Visible = $false
$wordApp.DisplayAlerts = 0
try {
    $reportDoc = $wordApp.Documents.Open($reportPath)
    $reportDoc.Fields.Update() | Out-Null
    $reportDoc.Repaginate()
    foreach ($tocEntry in $reportDoc.TablesOfContents) { $tocEntry.Update() }
    $reportDoc.Repaginate()
    foreach ($tocEntry in $reportDoc.TablesOfContents) { $tocEntry.UpdatePageNumbers() }
    $reportDoc.Save()
    $reportDoc.ExportAsFixedFormat($pdfPath, 17)
    Write-Output ('Pages: ' + $reportDoc.ComputeStatistics(2))
    $reportDoc.Close(0)
} finally {
    $wordApp.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($wordApp) | Out-Null
}
