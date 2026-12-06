# larp setup — a pre-launcher for larp on RDNA 2

A small, self-contained setup window for [`larp`](https://github.com/gamingwithhomie/larp), the Xbox
Series → Windows D3D12 compatibility layer for the game. It edits the pack's own `options.ini`,
`settings.ini` and `game-dir.txt`, so the `.cmd` files, the in-game F10 menu and this window always
agree. Nothing else is written, and nothing is installed.

Built for the 8 GB RDNA 2 cards (RX 6600 / 6600 XT / 6650 XT) where most of the crash reports come
from, but it runs on any pack: **it reads whatever the folder in front of it contains.**

![dark theme](docs/screenshot-dark.png)

## What it does

- **Game folder** — picks and validates the folder holding `game_scarlett_master.exe`.
- **Preset** — Xbox Series S (up to 12 GB of VRAM), Xbox Series X (16 GB or more), or Custom. A preset
  writes the matching resolution, upscaler, sharpening, texture detail and frame-rate cap.
- **Picture** — resolution, upscaler (FSR / DLSS / DittoSR / off), upscaler mode, sharpening, texture
  detail. Every row has an **Automatic** choice, which leaves the game's own value alone.
- **Frame generation** — how many generated frames (off, 2x…6x) and the generator: **MVFG** (the
  layer's own, any card, up to 6x), FSR, XeSS or DLSS.
- **Performance** — frame-rate cap, texture budget, and *GPU crash data* (DRED: slower, but a crash
  then names the shader and the command list).
- **Report** — opens `play.log`, zips `play.log` + `crashes.log` + both `.ini` files, and opens a new
  issue on GitHub with the zip ready to attach.

Dark and light themes follow the window, including the title bar. The language comes from Windows —
English, Português (Brasil), Español, Deutsch, Français, Italiano — and can be switched in the header.
Technology names (FSR, DLSS, MVFG, XeSS, DittoSR, Xbox Series S/X) are never translated.

![light theme](docs/screenshot-light.png)

## Install

1. Download `LarpSetup.exe` from the [Releases](../../releases) page.
2. Put it in the larp pack's folder, **beside `series-s.cmd`** (not in `bin\`).
3. Run it. That is the whole install: it is a single self-contained executable, no .NET to install.

It can also live in `bin\`; it then treats the folder above it as the pack.

## Where it writes

| File | What |
|---|---|
| `game-dir.txt` | the game folder |
| `options.ini` | `frame_rate`, `stream_budget`, `gpu_debug` |
| `data\7952987A\settings.ini` | resolution, upscaler, sharpening, frame generation, textures |
| `setup.ini` | the window's own state: theme, language, preset |

Comments in both `.ini` files are preserved; only the lines that change are rewritten.

## Why some settings say "applied at the next start"

The game creates its window and back buffers once, at startup, so resolution and upscaler changes
cannot be live. The window says so instead of pretending. Frame generation, sharpening, texture
detail and the frame-rate cap apply immediately.

## Building it

```
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

`dotnet build` alone is enough for development; `--shot <file.png> [--page start|picture|fg|perf|report]`
renders the window off-screen to a PNG, which is how the screenshots here were made, and
`--lang <code>` / `--light` set the state before that.

## Reporting a crash

Use the **Report** page: *Zip logs*, then *Open an issue* and attach the zip. Turn **GPU crash data**
on first, and play until it crashes — that log is the only one that names the shader and the command
list the card stopped on.

## Licence

GPL-3.0-or-later, the same as the layer it configures. It contains no game code, assets or binaries.
