# SMS

SEGA Master System emulator written in C# 15 and .NET 11. It boots directly from
the cartridge, without a BIOS. The core is independent of the user interface;
`Sms.MonoGame` provides video, audio, keyboard and controller support through
selectable MonoGame backends.

## Build and play

Requires the **.NET 11 SDK**. The full solution includes WPF tools and builds on
Windows. The core and the MonoGame player do not depend on WPF.

The default backend is `WindowsDX12` (DirectX 12) for Windows targets,
`DesktopVK` (Vulkan) for Linux targets, and `DesktopGL` (OpenGL) for other systems.
An explicit target RID takes priority over the SDK host when choosing the default.
Backend selection happens at build/publish time; there is no automatic runtime
fallback. Use `-p:MonoGamePlatform=DesktopGL` for OpenGL compatibility and raw
joysticks, or `-p:MonoGamePlatform=DesktopVK` to select Vulkan explicitly, including
on Windows.

```powershell
dotnet build Sms.sln -c Release
dotnet run --project Sms.MonoGame -c Release -- "C:\path\game.sms"
dotnet run --project Sms.MonoGame -c Release
dotnet run --project Sms.MonoGame -c Release -p:MonoGamePlatform=DesktopGL -- "C:\path\game.sms"
```

Allow the normal restore when switching backends: do not use `--no-restore` or
build different backends concurrently. Build outputs are separated under
`Sms.MonoGame/bin/<Configuration>/<Backend>/net11.0/`, followed by the RID for
runtime-specific builds; NuGet restore files are shared.

Without a ROM, the player displays instructions. Drag a `.sms` file onto the
window to open it or switch games. `--pal` selects PAL; NTSC is the default.
The image keeps its aspect ratio and avoids blurry filtering.

| Action | Keyboard / controller |
| --- | --- |
| Player 1 | WASD, J/K; D-pad or left stick, A/B |
| Player 2 | Arrow keys, NumPad 1/2 (numeric keypad); second controller, D-pad or left stick, A/B |
| Console Pause (NMI) | Enter / Start |
| Console Reset button | R |
| Pause emulation / advance one frame | F5 / F6 |
| Restart / fullscreen / exit | F9 / F11 / Escape |

Losing focus pauses the machine and releases all buttons. The PSG generates
mono PCM at 44,100 Hz. Audio errors are reported; `--no-audio` skips opening
the audio device. Keyboard and standard gamepads work with all three backends.
Native backends reject `--joystick` and `--joystick2` at startup and explain
that raw joysticks require the OpenGL backend.
Modified SRAM is saved to a `.sav` file beside the ROM when exiting or switching
games. See [Sms.MonoGame](Sms.MonoGame/README.md) for more options, joystick support
and validation and publication commands.

`Sms.Debugger` provides WPF tools to inspect registers and memory, execute
instructions, and run until an address or opcode is reached, with a step limit.
`Sms.Tools` lists the implemented instruction classes by family; opcodes handled
by prefix/NOP rules do not require their own class.

```powershell
dotnet run --project Sms.Debugger -c Release -- "C:\path\game.sms"
dotnet run --project Sms.Tools -c Release
```

## Local tests and diagnostic ROMs

```powershell
dotnet test Sms.Tests -c Release
dotnet run --project Sms.Zexall -c Release -- "Sms.Zexall/Roms/zexdoc.sms" --timeout 180 --no-render
dotnet run --project Sms.Zexall -c Release -- "Sms.Zexall/Roms/zexall.sms" --timeout 180 --no-render
```

`Sms.Zexall` runs the included SMS ROMs using the actual memory map and writes
the SDSC console output to stdout. It recognizes `Tests complete`; the exit code
is 0 on success, 1 on failure, and 2 when interrupted or a limit is reached.
`--timeout` is measured in real seconds; `--max-instructions N` limits execution
steps. Without explicit limits, execution continues until completion or Ctrl+C.
These ROMs contain long-running test groups.

`--no-render` is a fast CPU diagnostic mode: it keeps rendering during hardware
detection, then skips pixels and sprite flags. It preserves the VDP clock and
interrupts. The runner does not generate audio. Omit this option to verify the
machine with normal rendering. `--frame path.ppm` saves the framebuffer when
execution ends.

Local tests cover exhaustive 8-bit arithmetic, prefixes, interrupts,
RAM/banks/SRAM, VDP, PSG, and actual booting of both included ROMs.

## SingleStepTests

The runner supports the JSON v1 vectors from
[SingleStepTests/Z80](https://github.com/SingleStepTests/z80):

```powershell
./scripts/Get-SingleStepVectors.ps1
dotnet run --project Sms.Cpu.Tests.Cli -c Release -- "C:\path\z80\v1"
dotnet run --project Sms.Cpu.Tests.Cli -c Release -- "C:\path\z80\v1" "ed b1.json"
```

The downloader requires PowerShell 7, stores about 1.3 GiB outside the repository
(TEMP by default), reuses verified files, and checks their size and Git SHA.
The included manifest pins commit `ebe1875d48f374bcfd4b505d8eb8ee751568b5f7`,
without requiring GitHub authentication. It prints the destination path and
execution command when finished.

No opcodes are excluded automatically. Checks cover registers, memory, all
eight flags, total cycles, WZ/Q/IM/EI when present, and port transactions using
the low address byte (SMS bus). Individual T-state bus signals and the internal
P latch are not compared. `--documented-flags` explicitly limits the comparison
of F to the six documented flags.

## Organization and conventions

Repeatable core performance workloads and before/after comparison commands are
documented in [tools/Sms.Performance](tools/Sms.Performance/README.md). See the
[December 2026 performance report](docs/performance/2026-12-05.md) for measured
results and correctness checks.

- `Sms`: Z80 CPU, memory, cartridge, VDP, PSG, and the shared machine clock.
- `Sms.MonoGame`: playback and input/output devices.
- `Sms.Tests`, `Sms.Cpu.Tests.Cli`, `Sms.Zexall`: regression tests and diagnostic runners.
- `Sms.Debugger`, `Sms.Tools`: optional WPF tools.

Use English for comments, documentation, and other repository text.
Keep each class in its own file.

Each `.csproj` specifies its target framework and enables nullable reference
types, implicit usings, and code style checks during builds. The SDK selects
the C# version and analysis level for the target framework.
`.editorconfig` defines the style; the code uses file-scoped namespaces,
primary constructors, collection expressions, and value types where useful.
CPU registers are plain properties, without MVVM dependencies or notifications
during emulation. The interface refreshes its bindings when execution stops.
Instruction tables use opcode indexes rather than dictionaries in the decoder.
Framebuffer colors use a `readonly record struct`.

```powershell
dotnet format whitespace Sms.sln
dotnet format style Sms.sln --diagnostics IDE0161 IDE0005 --severity info
```

## Emulated hardware and limitations

- NMOS Z80 CPU, including undocumented opcodes and ignored/repeated prefixes.
- Sega and Codemasters mappers; the core can export/import SRAM, and the
  MonoGame player saves it to disk.
- SMS2 VDP, mode 4 and legacy modes, NTSC/PAL. Graphics are evaluated per
  scanline; pixel-level VRAM access timing and SMS1 VDP quirks are not emulated.
- Basic digital PSG; the analog filter and optional FM chip are not emulated.
- No BIOS, Game Gear hardware, complete light gun support, full save states,
  or other third-party mappers. CPU tests do not guarantee compatibility with
  every game.

References: [Zilog Z80](https://www.zilog.com/docs/z80/um0080.pdf),
[flags measured on hardware](https://github.com/hoglet67/Z80Decoder/wiki/Undocumented-Flags),
[SMS Power](https://www.smspower.org/Development/Index),
[ZEXALL SMS ROMs](https://github.com/maxim-zhao/zexall-sms).
