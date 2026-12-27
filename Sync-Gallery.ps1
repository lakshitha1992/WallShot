$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if ((git branch --show-current) -ne 'main') { throw 'Switch to main before syncing.' }
$paths = @(':(glob,icase)galary/*/*.jpg', ':(glob,icase)galary/*/*.jpeg', ':(glob,icase)galary/*/*.png')
$files = @(git ls-files --cached --others --exclude-standard -- $paths)
if ($LASTEXITCODE) { throw 'Could not inspect gallery.' }
if (!$files.Count) { Write-Host 'Add images under galary/<Pack name>/ first.'; return }
$matched = @($paths | Where-Object { git ls-files --cached --others --exclude-standard -- $_ })
git add -A -- $matched
if ($LASTEXITCODE) { throw 'Could not stage images.' }
git diff --cached --quiet -- $matched
if ($LASTEXITCODE -eq 1) {
    git commit --only -m 'Sync wallpaper packs' -- $matched
    if ($LASTEXITCODE) { throw 'Could not commit gallery.' }
}
git push origin main
if ($LASTEXITCODE) { throw 'GitHub push failed. Check authentication and branch status.' }
