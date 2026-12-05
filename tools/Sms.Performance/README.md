# Reproducible core performance checks

This .NET 11 console application has no NuGet dependencies. It references the
emulator core directly and uses only public APIs shared by the baseline and the
optimized implementation. Build and run in Release mode, sequentially. Do not
run competing benchmarks, builds, or the graphical emulator at the same time.

## Build the same runner against two revisions

`SmsRoot` is the directory containing `Sms/Sms.csproj`. It defaults to the root of
this repository. It changes the referenced core, not the runner source.
Use separate output directories so a later build cannot replace the other DLL.

```powershell
$baseline = Join-Path $env:TEMP 'sms-baseline'
$results = Join-Path $env:TEMP 'sms-performance-results'
git worktree add --detach "$baseline" b4ed536
dotnet build tools/Sms.Performance/Sms.Performance.csproj -c Release -p:SmsRoot="$baseline" -o "$results/baseline"
dotnet build tools/Sms.Performance/Sms.Performance.csproj -c Release -o "$results/current"

dotnet "$results/baseline/Sms.Performance.dll" indexed --label baseline > "$results/indexed-baseline.json"
dotnet "$results/current/Sms.Performance.dll" indexed --label current > "$results/indexed-current.json"
```

Run the existing built DLLs, not `dotnet run`, for measured comparisons. Repeat
each pair several times and alternate their order. Compare medians while keeping
the SDK, build configuration, machine power policy, ROM and options identical.
The JSON records the runtime, OS, process architecture, GC mode and referenced
source root. Process startup, ROM loading, emulator construction, warmup, forced
GC after warmup, final hashes and JSON output are outside performance timing.

`Compare.ps1` requires PowerShell 7, runs seven alternating pairs and rejects any
mismatch in outputs, cycle counts, sample counts or workload sizes. It warms up
ten million indexed instructions, 6,000 video-only frames or 1,200 ROM frames. On
Windows, `-Processor 0` pins both variants to the same logical processor; omit
this option to use the normal scheduler. Pinning changes absolute timings and
does not represent the graphical player's scheduling policy.

```powershell
./tools/Sms.Performance/Compare.ps1 -BeforeRunner "$results/baseline/Sms.Performance.dll" `
    -AfterRunner "$results/current/Sms.Performance.dll" `
    -Roms @('C:\Roms\game.sms', 'C:\Roms\test-suite.sms') `
    -Processor 0 -OutputDirectory "$results/comparison"
```

Raw reports and `summary.json` contain every measured duration. The summary
reports elapsed-time reduction, not a percentage increase in presented FPS.
Use `-IndexedWarmup`, `-VideoWarmup` and `-RomWarmup` to keep warmup identical
when comparing other experiments. `-Workloads video` selects only that case;
`-DisableTiering` is an optional diagnostic applied equally to both children,
not the default execution policy. The standalone runner retains the defaults
listed below. Warmup counts are not a universal guarantee: inspect repeated
samples for JIT transitions, especially when pinning to a single processor.

## Workloads

```powershell
dotnet "$results/current/Sms.Performance.dll" indexed --warmup 1000000 --iterations 10000000
dotnet "$results/current/Sms.Performance.dll" video --warmup 240 --frames 1200
dotnet "$results/current/Sms.Performance.dll" rom --rom 'C:\Roms\game.sms' --warmup 300 --frames 1200
dotnet "$results/current/Sms.Performance.dll" verify --rom 'C:\Roms\game.sms' --frames 1200 > "$results/verify-current.json"
```

- **indexed** executes INC, DEC and immediate LD for B/C/D/E/IXH/IXL/A,
  then B/C/D/E/IYH/IYL/A, followed by JP 0000: 42 prefixed instructions and
  one jump per loop. Counts are complete instructions, not loops or bytes.
  Measurement continues from the state reached during warmup.
- **video** advances only `TMS9918A.Update`, one NTSC frame per call. Its fixed,
  deterministic 256x192 Mode 4 scene has 256 patterns, both tile flips, both
  palettes, priority tiles, horizontal/vertical scrolling with scroll locks,
  and 48 sprites. There is no CPU, PSG, texture upload or presentation.
- **rom** runs the complete NTSC machine with rendering and audio generation
  enabled. Each measured frame includes deterministic input, `MasterSystem.Update`
  and `DrainSamples`; allocating the returned PCM array is part of that work.
  Warmup frames run on the same machine and also drain audio. Only the final
  framebuffer and final frame's PCM are hashed, after the timer stops.
- **verify** starts from reset with no warmup. Every frame's entire RGB image and
  signed 16-bit PCM are hashed, and a per-frame digest is included in the report.
  This is an equivalence check, **not a performance workload**: `elapsedMs` and
  `allocatedBytes` include verification copies, hashes and per-frame records.

ROM input uses zero-based frame indices since reset, including warmup: player 1
button 1 is held on frames 400..405, down on 800..849, and up on 850..899. All
other buttons are released, including player 2 and reset. The same sequence is
used in both implementations. The raw ROM file's SHA-256 identifies the input.

## Interpreting results and equivalence

`elapsedMs` measures the scope stated in `timingScope`. `allocatedBytes` is the
managed allocation delta on the synchronous runner thread, not process working
set or GPU memory. `garbageCollections` lists generation 0, 1 and 2 collections.
No frame pacing, window, GPU, audio device or VSync is involved. Headless frames
per second are **not** the graphical player's presented FPS or VSync behavior.

For each matching workload/options/ROM, compare `checksums`, CPU and VDP states,
cycle counts and sample counts before interpreting performance differences.
For `verify`, additionally compare the complete `frames` array. The aggregate
pixel and audio SHA-256 streams cover every frame in order, including a
little-endian header with frame index, width/channel count, height/sample rate
and byte length. Pixels use row-major RGB24; PCM uses signed little-endian mono
16-bit samples. Individual frame hashes cover the payload bytes only.

Final checksums also cover the full 64 KiB CPU-visible memory map, all VRAM,
CRAM and cartridge save RAM, plus exposed CPU/VDP state, total CPU cycles,
memory control and controller ports. `checksums.checksum` combines those hashes.
These checks establish identical observed frame/audio output and exposed final
state for this run; they do not serialize every private hardware latch or prove
equivalence for every possible ROM.
