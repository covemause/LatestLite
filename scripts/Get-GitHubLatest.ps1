param (
    [string]$repo # "owner/repo" format (e.g. "microsoft/terminal")
)

if (-not $repo) {
    Write-Error "Repository parameter is required."
    exit 1
}

try {
    # Call GitHub API to get the latest release
    $uri = "https://api.github.com/repos/$repo/releases/latest"
    # Use Basic web request (avoid progress bar issues in script)
    $response = Invoke-RestMethod -Uri $uri -Method Get -Headers @{ "User-Agent" = "LatestLite-App" }
    
    if ($response.tag_name) {
        # Return cleaned version string (e.g. "v1.2.3" -> "1.2.3")
        $version = $response.tag_name -replace '^v', ''
        Write-Output $version
    } else {
        Write-Error "No release tag found."
        exit 1
    }
} catch {
    Write-Error "Failed to fetch latest version from GitHub: $_"
    exit 1
}
