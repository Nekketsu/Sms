# MonoGame player

Frontend for the SMS2 core. Requires .NET 11 and a graphics driver compatible with the selected MonoGame backend. No Content Pipeline or installed fonts are needed.

## Backend selection and running

| Target system | Default backend | Graphics API |
| --- | --- | --- |
| Windows | `WindowsDX12` | DirectX 12 |
| Linux | `DesktopVK` | Vulkan |
| Other systems | `DesktopGL` | OpenGL |

The target `RuntimeIdentifier` (`-r`) determines the default before the host system is considered. Without an explicit target RID, the SDK host determines the default. For example, publishing for `linux-x64` on Windows selects `DesktopVK`. The backend is chosen when building or publishing; there is no automatic runtime fallback.

Run with the default backend:

```powershell
dotnet run --project Sms.MonoGame -c Release -- "C:\Roms\game.sms"
dotnet run --project Sms.MonoGame -c Release -- --rom "C:\Roms\game.sms" --pal
dotnet run --project Sms.MonoGame -c Release
```

Select OpenGL for compatibility or raw joystick support, or select Vulkan explicitly, including on Windows:

```powershell
dotnet run --project Sms.MonoGame -c Release -p:MonoGamePlatform=DesktopGL -- "C:\Roms\game.sms"
dotnet run --project Sms.MonoGame -c Release -p:MonoGamePlatform=DesktopVK -- "C:\Roms\game.sms"
```

Allow the normal restore whenever switching backends: do not use `--no-restore` or build different backends concurrently. Build outputs are separated under `Sms.MonoGame/bin/<Configuration>/<Backend>/net11.0/`, followed by the RID for runtime-specific builds. Intermediate build outputs are also separated by backend, but NuGet restore files in `obj` are shared.

Without a ROM, the player displays instructions. Drag a `.sms` ROM onto the window to open it or switch games. The image keeps its aspect ratio and uses `PointClamp` filtering, with integer scaling when it fits. NTSC is the default; `--pal` selects PAL for the entire session.

## Controls, audio, and saves

| Action | Keyboard / controller |
| --- | --- |
| Player 1 | WASD, J and K / D-pad or left stick, A and B |
| Player 2 | Arrow keys, NumPad 1 and NumPad 2 (numeric keypad) / second controller, D-pad or left stick, A and B |
| Console Pause, NMI | Enter / Start on either controller |
| Console Reset button | R |
| Show/hide the controls bar | F1 |
| Pause/resume emulation | F5 |
| Advance one frame and remain paused | F6 |
| Restart the machine | F9 |
| Fullscreen | F11 |
| Exit | Escape |

Losing focus pauses emulation and releases all buttons; regaining focus resumes it unless F5 had paused it. Audio uses `DynamicSoundEffectInstance`, mono PCM16 at 44,100 Hz, with a bounded queue. Audio errors are reported; `--no-audio` skips opening the audio device.

Hiding the controls bar gives the game the full window height while preserving its aspect ratio and integer scaling. Press F1 again to restore it, including while paused or in fullscreen. This only changes the display layout; emulation and controller input continue normally.

Keyboard input and standard controllers through `GamePad` work with all three backends. Raw `Joystick` input is available only with `DesktopGL`. Native backends (`WindowsDX12` and `DesktopVK`) reject `--joystick` and `--joystick2` at startup with a message explaining that OpenGL is required. For devices not recognized as gamepads, select OpenGL and the joystick indexes explicitly:

```powershell
dotnet run --project Sms.MonoGame -c Release -p:MonoGamePlatform=DesktopGL -- game.sms --joystick 0 --joystick2 1
```

The selected joystick replaces that player's standard gamepad. It uses axes 0/1 or hat 0, buttons 0/1, and button 7 for Pause. This mapping is fixed; some devices need a different layout, and there is no remapping screen yet. Connected device indexes are logged to the console.

SRAM is loaded from the `.sav` file beside the ROM and saved when exiting or switching ROMs if it has changed. A save is first written to a temporary file in the same directory, then replaces the previous file when complete. If saving fails while switching ROMs, the current machine stays paused and an error is shown. There is no BIOS, FM, or full save state support.

## Publishing

Publish each target to a separate directory. These examples produce self-contained builds outside the repository, using DirectX 12 for Windows and Vulkan for Linux:

```powershell
dotnet publish Sms.MonoGame -c Release -r win-x64 --self-contained true -o "$env:TEMP\sms-publish\win-x64"
dotnet publish Sms.MonoGame -c Release -r linux-x64 --self-contained true -o "$env:TEMP\sms-publish\linux-x64"
```

To publish an OpenGL build, add `-p:MonoGamePlatform=DesktopGL` and choose a separate output directory. Target graphics and audio drivers are still required for self-contained builds. Linux desktop execution has not yet been verified.

## Frontend validation

```powershell
dotnet run --project Sms.MonoGame -c Release -- `
  Sms.Zexall/Roms/zexdoc.sms --smoke-test 150 --screenshot "$env:TEMP\sms-monogame.png"
```

`--smoke-test N` requires a ROM, runs exactly N frames through the actual MonoGame renderer, and exits with code 0 if no errors occurred. It does not modify SRAM on disk and ignores focus-loss pausing to allow automated checks. It prints frame and draw counts, CPU cycles, resolution, nonblack pixels, and buffers/samples sent to the audio device. When audio is enabled and the device opens successfully, it uses the actual PCM queue. This checks graphics integration and audio delivery; it does not certify game compatibility or validate a physical controller that is not connected. Add the desired `-p:MonoGamePlatform=...` before `--` to check a different backend.

`--screenshot path.png` exports the native SMS framebuffer when execution ends; without a ROM, it exports the instructions window. The capture uses the texture being drawn, not a simulated image. Normal runs capture on exit. The destination directory is created if missing.

API references: [GameWindow.FileDrop](https://docs.monogame.net/api/Microsoft.Xna.Framework.GameWindow.html), [GamePad](https://docs.monogame.net/api/Microsoft.Xna.Framework.Input.GamePad.html), [Joystick](https://docs.monogame.net/api/Microsoft.Xna.Framework.Input.Joystick.html), [DynamicSoundEffectInstance](https://docs.monogame.net/api/Microsoft.Xna.Framework.Audio.DynamicSoundEffectInstance.html).
