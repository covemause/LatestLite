param (
    [string]$appId
)

if (-not $appId) {
    Write-Error "AppId parameter is required."
    exit 1
}

try {
    # Run winget show to check the latest version in the store
    $showResult = winget show --id $appId --accept-source-agreements --accept-package-agreements
    
    # Search for version line (e.g. "Version: 1.2.3" or "バージョン: 1.2.3")
    $versionLine = $showResult | Where-Object { $_ -match '(Version|バージョン):\s*([^\s]+)' }
    
    if ($versionLine -and $Matches) {
        Write-Output $Matches[2].Trim()
    } else {
        # Fallback: Try regex match directly on whole output
        if ($showResult -join "`n" -match '(Version|バージョン):\s*([^\s\r\n]+)') {
            Write-Output $Matches[2].Trim()
        } else {
            Write-Error "Could not parse version from winget output."
            exit 1
        }
    }
} catch {
    Write-Error "WinGet execution failed: $_"
    exit 1
}
