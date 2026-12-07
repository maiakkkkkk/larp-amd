# larp setup — a pre-launcher for the compatibility layer

A small, self-contained setup window for **larp**, the Xbox Series → Windows D3D12 compatibility
layer. It edits only the pack's own `options.ini`, `settings.ini` and `game-dir.txt`, so the `.cmd`
files, the in-game F10 menu and this window always agree. Nothing else is written, nothing is
installed.

Built for 8 GB RDNA 2 cards (RX 6600 / 6600 XT / 6650 XT), where most of the crash reports come from.
It runs on any pack, and it **asks the pack what it can do**: the generator list is read from the
`larp.exe` it finds, so it never offers a value that build would refuse.

> ### Experimental, unofficial, and used at your own risk
>
> This project is a **technical experiment** with a compatibility layer. It contains **no game code,
> no game assets and no game data**. It is not affiliated with, endorsed by, or sponsored by any game
> publisher or platform holder, and it ships nothing that belongs to them.
>
> It does not distribute, host or link to the game. Running any of it requires a copy of the game that
> you **own and installed yourself** — obtaining one is your responsibility alone, and nothing here
> helps you do that.
>
> Nothing is guaranteed: this is research tooling for people testing their own hardware. Using it may
> break your installation, your settings or your save. Back them up. **Use at your own risk.**
>
> If you are a rights holder and something here concerns you, open an issue and it will be dealt with
> promptly.

![dark theme](docs/screenshot-dark.png)

## What it does

- **Game folder** — picks and validates the folder the game is installed in. The window never needs
  to know what the game's executable is called: it looks for an executable plus the data files the
  game streams from.
- **Preset** — Xbox Series S (up to 12 GB of VRAM), Xbox Series X (16 GB or more), or Custom. A preset
  writes the matching resolution, upscaler, sharpening, texture detail and frame-rate cap.
- **Picture** — resolution, upscaler (FSR / DLSS / DittoSR / off), upscaler mode, sharpening, texture
  detail. Every row has an **Automatic** choice, which leaves the game's own value alone.
- **Frame generation** — how many generated frames (off, 2x…6x) and the generator the pack supports:
  **MVFG** (the layer's own, any card, up to 6x), FSR, XeSS or DittoSR.
- **Performance** — frame-rate cap, texture budget, and **GPU crash data** (slower, but a crash then
  names the shader and the command list).
- **Report** — opens `play.log`, zips `play.log` + `crashes.log` + both `.ini` files, and opens a new
  issue with the zip ready to attach.

Dark and light themes follow the window, including the title bar. The language comes from Windows —
English, Português (Brasil), Español, Deutsch, Français, Italiano — and is switched from a small
dropdown with flags. Technology names (FSR, DLSS, MVFG, XeSS, DittoSR, Xbox Series S/X) are never
translated.

![light theme](docs/screenshot-light.png)

## Install

1. Download `LarpSetup.exe` from the [Releases](../../releases) page.
2. Put it in the pack's folder, **beside `series-s.cmd`** (not in `bin\`).
3. Run it. That is the whole install: one self-contained executable, no .NET to install.

It also works from `bin\`, where it treats the folder above it as the pack.

## Where it writes

| File | What |
|---|---|
| `game-dir.txt` | the game folder |
| `options.ini` | `frame_rate`, `stream_budget`, `gpu_debug` |
| `data\<title>\settings.ini` | resolution, upscaler, sharpening, frame generation, textures |
| `setup.ini` | the window's own state: theme, language, preset |

Comments in both `.ini` files are preserved; only the lines that change are rewritten. A value the
window does not know is kept as it is rather than reset.

## Why some settings say "applied at the next start"

The game creates its window and back buffers once, at startup, so resolution and upscaler changes
cannot be live. The window says so instead of pretending. Frame generation, sharpening, texture detail
and the frame-rate cap apply immediately.

## Reporting a crash

Use the **Report** page: *Zip logs*, then *Open an issue* and attach the zip. Turn **GPU crash data**
on first and play until it crashes — that log is the only one that names the shader and the command
list the card stopped on.

## Building it

```
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

`--shot <file.png> [--page start|picture|fg|perf|report] [--light] [--lang <code>]` renders the window
off-screen to a PNG (the screenshots above), and `--save` runs the Save path and writes
`setup-selftest.txt` with what the files then hold.

## Licence

GPL-3.0-or-later, the same as the layer it configures. It contains no game code, assets or binaries.
