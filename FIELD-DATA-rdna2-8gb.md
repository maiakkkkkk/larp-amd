# RDNA 2 / 8 GB field data — what the issue tracker says

Collected from [`iceboerg00/larp-amd` issues](https://github.com/iceboerg00/larp-amd/issues) on
2026-12-06 (91 open issues). Only the entries that name an RDNA 2 card are kept, with the 8 GB ones
first, because that is what this build targets.

## The 8 GB cards (RX 6600 / 6600 XT / 6600M / 6650 XT)

| Issue | Card | What it says | What it means for us |
|---|---|---|---|
| [#227](https://github.com/iceboerg00/larp-amd/issues/227) | RX 6600 | Crashes a few minutes into play. `page fault at 0x1eb033000`; *view heap and sampler heap indexed ~0xe8af9800 past their end*; `unordered buffer view refused, raw, width=182452224`; `byteviews supported=false`. | The same two warnings appear in **our** logs. They are the strongest lead for the world-entry removal, not just noise. |
| [#220](https://github.com/iceboerg00/larp-amd/issues/220) | RX 6600M | Device removed ~15 s into the world **with** `heap_first_lane` on; **BSOD 0xD1** with it off. | `heap_first_lane` is not a safe toggle on 8 GB laptops: one side faults, the other takes the kernel down. |
| [#141](https://github.com/iceboerg00/larp-amd/issues/141) | RX 6600 | `0x887A0006`, exit `-2005270523`, Series S. | Baseline for "the card that this fork exists for". |
| [#146](https://github.com/iceboerg00/larp-amd/issues/146) | RX 6600 | `DEVICE_HUNG` with a DRED page fault, Series S, build `f6954fc`. | GPU crash data (DRED) does name the fault on this card: worth keeping `gpu_debug = on` while testing. |
| [#193](https://github.com/iceboerg00/larp-amd/issues/193) | RX 6600 8 GB, R5 5600G | Crash report with log, Series S. | Same CPU class as ours (6 cores). |
| [#178](https://github.com/iceboerg00/larp-amd/issues/178) | RX 6600 | 4.3-test1 runs at **7–9 fps** where 4.2 ran at ~25; 4.2 crashed at "aviators on rusty anchor". | Our own 4.3 measurement was 25 fps, so this is not universal — configuration and cache state matter a lot. |
| [#174](https://github.com/iceboerg00/larp-amd/issues/174) | RX 6650 XT | Crash report. | The card of the #64 write-up. |

## 12–16 GB RDNA 2 (the same driver, more headroom)

- [#214](https://github.com/iceboerg00/larp-amd/issues/214) **RX 6700 XT**: 25–33 fps, dropping to
  **20–22 fps in dense areas**, GPU at ~80 % instead of full load, draws **9 000–10 500/frame**,
  CPU "preparing" **12–17 ms**. Our own numbers land in the same band (10 055–11 220 draws, 12.2 fps
  worst minute, 7–13 ms preparing), which confirms the bottleneck is the draw path, not the card.
- [#152](https://github.com/iceboerg00/larp-amd/issues/152) **RX 6700 XT 16 GB**: 4.3-test1 fixes the
  device-removed crash for 39 minutes, then ends on an **8.5 GiB host allocation**.
- [#187](https://github.com/iceboerg00/larp-amd/issues/187) **RX 6800 XT**: device removed **during the
  first-run pipeline compile** (18 140 / 22 866, "no heap for a thread's target views"), then, after a
  restart, a **20 s stall and a title crash after 41 minutes** — the same signature we hit at 19:21.
- [#206](https://github.com/iceboerg00/larp-amd/issues/206) **RX 6800**: crash ~1 minute after launch,
  right after a heavy frame (5.9 fps, 9 595 draws). Radeon GPU Detective captures attached.
- [#198](https://github.com/iceboerg00/larp-amd/issues/198) **RX 6800**: device removed 1–3 minutes in
  **whenever the host FSR runtime runs**; without it, a black screen instead.
- [#197](https://github.com/iceboerg00/larp-amd/issues/197) **RX 6900 XT**: **frame generation 2x does
  not raise the frame rate** (stays 20–30). Matches what we measured: FG doubles a *low* base.
- [#229](https://github.com/iceboerg00/larp-amd/issues/229) **RX 6950 XT**: 30–45 fps, then device
  removed at a different point each run.

## What this changes in our plan

1. **The 20 s stall → crash is not ours alone** (#187, #178). It is the streamer/`dstorage` path, and
   it is the top thing to kill for "no crashes".
2. **Frame generation on RDNA 2 is reported as not delivering** by two independent testers (#197 and
   our own runs). MVFG is the interesting alternative precisely because it does not depend on FSR FG.
3. **The heap-index warnings are a shared signal** (#227): `unordered buffer view … width=182452224`
   and `byteviews supported=false` appear on other RX 6600s too. A fix there would help several
   people at once.
4. **8 GB needs its own defaults**: the 12–16 GB cards tolerate what a 6600 does not, so a preset that
   lowers `stream_budget` and texture detail by default is justified, not cosmetic.
