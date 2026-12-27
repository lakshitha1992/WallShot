# WallShot

Needs Windows 10/11 x64, the .NET 10 SDK and internet for the first build.

1. Start the server:   cd Server  then  dotnet run
2. Start the app:      cd App     then  dotnet run
3. Click "Load wallpapers", Upload a picture, select it, then Apply or Download.

To share the app, run in App:  dotnet publish -c Release --self-contained
Keep the published folder in one place; the calendar refresh points to the exe.

## Calendar and RAM
The month is drawn into the wallpaper image, so you can close the app.
It redraws at sign-in and at 00:01, then exits. (If the PC sleeps through 00:01,
it updates at the next sign-in or when you reopen it and toggle the calendar.)
Turn the calendar off to remove both scheduled refreshes.

## Before putting the server online
It listens on localhost only. Anyone who can reach it can upload, so add
sign-in, rate limits, moderation and HTTPS first.
