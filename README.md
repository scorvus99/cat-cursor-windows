# Cat Cursor Offline for Windows

A desktop cat that follows your pointer, swats when you click, and falls asleep when you leave the mouse still. Choose a black cat or an orange tabby. Both have 16 animations and work offline from the first launch.

**[Download the Windows x64 builder](https://github.com/scorvus99/cat-cursor-windows/releases/latest/download/CatCursor-Builder.exe)** · [Release notes](https://github.com/scorvus99/cat-cursor-windows/releases)

**Before you download**, make sure you have a local copy of the supported `app.js` file that you have permission to use. The builder needs this file once to create the portable app.

## Original creator

**[Bitan Paul (@bitan_builds)](https://x.com/bitan_builds)** created the original cat designs, models, animations, and movement controller.

[Original Cat Cursor](https://cat-cursor-xi.vercel.app/) · [Animation viewer](https://cat-cursor-xi.vercel.app/#sheet) · [Creator’s post on X](https://x.com/bitan_builds/status/2136065279038029899)

This independent Windows project uses the original engine. We found no redistribution license on the website or in the version of the script we reviewed. The public download therefore contains only the builder. Please obtain the rights holder’s permission before redistributing the app you build.

## Build your portable app

1. Run **CatCursor-Builder.exe**. It works offline and requires no installation.
2. Select your local `app.js`. The builder checks its SHA-256 hash and stops if the file differs from the supported version.
3. Choose where to save **CatCursor-Offline.exe**. Once the build finishes, you can move this file to another folder or a USB drive. You can store the builder and `app.js` separately.
4. If another version is running, right-click the cat in the system tray and select **Exit**. Launch **CatCursor-Offline.exe**.

The supported `app.js` has the following SHA-256 hash.

```text
3305BF0F2995F1D3FEE572DC7F1DFE07731255032FF63A42FE1A642073837DCF
```

## Requirements

- Windows 10 or 11, x64
- .NET Framework 4.7.2 or later
- Microsoft Edge WebView2 Runtime for the desktop app

If WebView2 is already installed, you only need the portable EXE to run the cat. Otherwise, you can unpack the [Microsoft Fixed Version x64 runtime](https://developer.microsoft.com/microsoft-edge/webview2/) into a folder named `WebView2` beside the EXE. The folder should contain `msedgewebview2.exe`. See [Microsoft’s Fixed Version instructions for Windows 10](https://learn.microsoft.com/microsoft-edge/webview2/concepts/distribution#details-about-the-fixed-version-runtime-distribution-mode).

Both executables are unsigned. The app extracts its libraries and creates a temporary browser profile under `%TEMP%\CatCursor-<GUID>`. It removes that folder on normal exit. A crash or forced shutdown may leave files behind. The app does not add itself to Windows startup.

## Controls

Right-click the cat in the system tray to switch coat color, change size, preview animations, or select **Hide and pause**.

| Action | Cat’s response |
| --- | --- |
| Move the mouse | Walks or runs after the pointer |
| Click the left, right, or middle button | Swats with the left paw, right paw, or both paws |
| Hold the left button and drag a file, move a window, or select text | Reaches forward with both paws without picking up the yarn |
| Click the yarn ball | Bats the ball away |
| Start a left-button drag on the ball | Holds the yarn, then releases it to roll and bounce |
| Scroll the wheel | Rolls over |
| Shake the mouse gently | Purrs and turns around |
| Shake the mouse quickly | Spins and falls over |
| Leave the mouse still | Sits, lies down, then falls asleep |
| Change the system volume | Meows |

The standard pointer stays visible and clicks pass through the cat. Only a drag that starts on the ball can pick it up. The ball stays behind the paws during a grab and while the cat lets go. Once clear, it can roll in front of the cat again. Use **Show yarn ball** to hide or restore it, or **Reset yarn position** to bring it to the current monitor. Ordinary drag animations also work with the yarn hidden.

### Purr and turn

With the mouse buttons released, move the pointer back and forth along a short straight line. Try two or three smooth cycles over 1–1.5 seconds, traveling about 50–100 pixels each way. A faster shake can trigger **Spin and fall** instead. You can also choose **Animations → Purr and turn** in the tray.

### Sound effects

The builder uses the original cat effects and yarn simulation from your local script. Open **Sound effects** in the tray to adjust the volume (40% by default), mute all sounds, or toggle meows, purring, paw taps, yarn and stretch, rolls and falls, and sleeping independently. Choose **Preview meow** to try the current settings with meows enabled. These controls leave the Windows volume unchanged.

After you change a sound setting or yarn visibility, the app saves those preferences to `CatCursor.ini` beside the portable EXE. The file is optional. In a read-only folder, changes last until you exit.

## Build from source

Run `.\compile.ps1` in PowerShell from the repository root on Windows x64. It builds `dist\v1.2.1\CatCursor-Builder.exe`. The first source build downloads Microsoft WebView2 SDK 1.0.2903.40 from NuGet and verifies its SHA-256 hash. Keep `build\sdk.zip` for subsequent offline builds. Both executables include the [SDK license](third-party/webview2/LICENSE.txt) and [third-party notices](third-party/webview2/NOTICE.txt).

To build the portable app without dialogs, supply the path to your local script and a new output file name.

```powershell
.\dist\v1.2.1\CatCursor-Builder.exe "D:\Files\app.js" "D:\Files\CatCursor-Offline.exe"
```

## Test offline operation

Run `CatCursor-Offline.exe --test` from a separate writable folder. The test disables networking inside WebView2, checks 1,070 frames per coat color, and writes `test.log` and PNG frames to the working directory. It simulates desktop and yarn drags, checks the relative order of both windows, and leaves the system pointer in place.

A successful run exits with code zero and logs `black states 16`, `orange states 16`, and `done`. The test checks yarn grabs and verifies an audio signal internally while keeping the test window muted. The app also blocks HTTP and HTTPS requests from the animation page during normal use.
