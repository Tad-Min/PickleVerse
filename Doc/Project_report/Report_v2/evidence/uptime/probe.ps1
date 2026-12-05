# Uptime probe of the PickleVerse staging API (NFR-05, TC-N07): one GET /health/ready, appended to probe.csv as
# UTC time, HTTP status (0 = no answer) and duration in milliseconds. Run every 5 minutes by Windows Task Scheduler
# (task "PickleVerse uptime probe") from 01/12/2026 for 14 days, only while this computer is on.
$csv = Join-Path $PSScriptRoot "probe.csv"
if (-not (Test-Path $csv)) { "utc,status,ms" | Out-File -FilePath $csv -Encoding ascii }
$time = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
$watch = [Diagnostics.Stopwatch]::StartNew()
$status = 0
try {
    $response = Invoke-WebRequest -Uri "https://tad-min.io.vn/health/ready" -UseBasicParsing -TimeoutSec 20
    $status = [int]$response.StatusCode
} catch {
    if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
}
$watch.Stop()
"$time,$status,$($watch.ElapsedMilliseconds)" | Out-File -FilePath $csv -Encoding ascii -Append
