# WallShot

[Download the latest Windows x64 release](https://github.com/lakshitha1992/WallShot/releases/latest). Run WallShot-Setup.exe for a per-user install, or keep WallShot.exe in a permanent folder for portable use. The builds are unsigned.

## Browse and save

Discover reads the public GitHub gallery at startup. Choose a pack and a filename to preview it. Previewing fetches that image into memory. Save image or Download pack stores files under Pictures/WallShot/<pack>. My library works offline. Import copies your own JPG or PNG to the Imports pack. Existing local files are preserved. Rename updated images to publish new variants.

Set wallpaper applies the selected picture. Calendar draws the month on the desktop, refreshes at sign-in and 00:01, and can be disabled. Keep a portable EXE in place while these tasks are on.

## Publish packs

Place JPG, JPEG or PNG images directly in folders such as galary/Swiss-Wallpapers-4K/. Use unique Windows-compatible filenames. These files become public. From the repository root in PowerShell, run:

    .\Sync-Gallery.ps1

The script commits image additions, changes and deletions, then pushes main including any pending commits. Click Discover again to refresh. No app release is needed.

## Build and release

Use the root App project with .NET 10 on Windows x64. The nested WallShot copy and optional Server are legacy projects. The Avalonia client uses GitHub and local imports.

    dotnet run --project App
    dotnet publish App -c Release -r win-x64 --self-contained true -o artifacts

For each release, update Version in App/WallShot.csproj to a higher three-part number, commit and push main, then push a matching tag. For example:

    git tag v1.1.0
    git push origin v1.1.0

GitHub Actions builds the portable EXE and Inno Setup installer and publishes both. Run the workflow manually for a test build without a release. At startup or via Updates, the app compares its version with the latest stable GitHub release. The dialog opens the release page so the user can choose when to install.
