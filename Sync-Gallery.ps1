$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if ((git branch --show-current) -ne 'main') { throw 'Switch to main before syncing.' }
    $paths = @(':(glob,icase)galary/*/*.jpg', ':(glob,icase)galary/*/*.jpeg', ':(glob,icase)galary/*/*.png')
    $files = @(git -c core.quotepath=false ls-files --cached --others --exclude-standard -- $paths)
    if ($LASTEXITCODE) { throw 'Could not inspect gallery.' }
    $deleted = @(git -c core.quotepath=false diff --cached --name-only --diff-filter=D -- $paths)
    if ($LASTEXITCODE) { throw 'Could not inspect staged deletions.' }

    function Publish-WallShotGallery {
        git -c http.version=HTTP/1.1 -c http.postBuffer=8388608 push origin main
        if ($LASTEXITCODE) { throw 'Push failed. Check GitHub access and retry the script.' }
    }

    # Resume a previous interrupted push before adding more images.
    Publish-WallShotGallery
    foreach ($file in ($files + $deleted | Sort-Object -Unique)) {
        if ($file -notin $deleted) { git --literal-pathspecs add -A -- $file }
        if ($LASTEXITCODE -and $file -notin $deleted) { throw "Could not stage $file" }
        git --literal-pathspecs diff --cached --quiet -- $file
        if ($LASTEXITCODE -eq 0) { continue }
        if ($LASTEXITCODE -ne 1) { throw "Could not inspect $file" }
        git --literal-pathspecs commit --only -m "Sync $file" -- $file
        if ($LASTEXITCODE) { throw "Could not commit $file" }
        Publish-WallShotGallery
    }
} finally {
    Pop-Location
}

