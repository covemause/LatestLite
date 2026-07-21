param (
    [string]$url,
    [string]$regex
)

if (-not $url -or -not $regex) {
    Write-Error "Both url and regex parameters are required."
    exit 1
}

try {
    # Fetch webpage content
    $html = Invoke-RestMethod -Uri $url -Method Get -Headers @{ "User-Agent" = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)" }
    
    # Try applying regex match
    if ($html -match $regex) {
        # If there's a capture group, return it. Otherwise output the full match.
        if ($Matches.Count -gt 1) {
            Write-Output $Matches[1].Trim()
        } else {
            Write-Output $Matches[0].Trim()
        }
    } else {
        Write-Error "Regex pattern '$regex' did not match any content in the HTML from $url."
        exit 1
    }
} catch {
    Write-Error "Web scraping execution failed: $_"
    exit 1
}
