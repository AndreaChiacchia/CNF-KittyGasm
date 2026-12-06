# CLI Commands & Environment Variables Reference

---

## 1. CLI Subcommands (`larp.exe`)

| Command | Description |
|---|---|
| `larp.exe run "<game_exe>" --execute [--console series-x\|series-s] [--stream-budget <MB>]` | Runs the title (normally invoked via `series-s.cmd` / `series-x.cmd`). |
| `larp.exe nv-profile` | Shows the current NVIDIA driver shader heap (`0x001ABC0F`) setting for `larp.exe` (no Admin needed). |
| `larp.exe nv-profile --mb 2048` *(or `1024`)* | Creates/updates the `"Larp (shader heap)"` NVIDIA driver profile (run from **Administrator** PowerShell/CMD). |
| `larp.exe nv-profile --remove` | Removes the `"Larp (shader heap)"` NVIDIA profile (requires Administrator). |
| `larp.exe zip-logs` | Bundles `logs/*.log`, `options.ini`, `controls.ini`, `crashes.log`, and `settings.ini` into `Larp\logs\larp-logs-<timestamp>.zip`. Common profile paths in text are masked. Review the archive before sharing. |
| `larp.exe config` | Displays active `LARP_GAME_DIR`, `LARP_CACHE_DIR`, and `LARP_DATA_DIR` paths. |
| `larp.exe translate --save-cache <paths>...` | Offline pre-warming: translates every shader container found in `<paths>` using the host GPU's wave size and view-heap limits and saves the resulting DXIL into `cache\shaders` so `larp.exe run` reuses it. |
| `larp.exe inspect <file> [--imports] [--exports]` | Summarises one PE image: headers, sections, imports, TLS, and build id. `--imports` / `--exports` list every imported / exported function. |
| `larp.exe census [paths...] [--strict] [--missing]` | Aggregates the imports of every PE image under the given paths (default `LARP_GAME_DIR`) and shows which ones the runtime covers. `--strict` does not count host pass-through as covered; `--missing` lists every missing `dll!function`, most used first. |
| `larp.exe lib-exports <lib> [--list]` | Lists the `dll!export` pairs an import library describes. `--list` lists every export, not just the per-DLL counts. |
| `larp.exe shader-info <paths...> [--verbose] [--disasm]` | Finds shader containers in files or directories (also inside engine archives, if uncompressed) and reports their layout. `--verbose` prints one line per container; `--disasm` also lists the decoded native instructions (implies `--verbose`). |
| `larp.exe translate <paths...> [--validate] [--pipelines] [--list] [--jobs <N>]` | Runs every shader found (containers, SGD5 files) through the translator and reports what it cannot handle yet. `--validate` checks emitted DXIL with `dxil.dll`'s validator (`LARP_DXIL`, else the newest Windows SDK's); `--pipelines` also creates a host D3D12 pipeline for each emitted shader; `--list` prints one line per program and outcome; `--jobs <N>` sets worker threads (default: every logical core). |

> **Cache/data paths (#512):** a direct `larp.exe` run honors `LARP_CACHE_DIR` and `LARP_DATA_DIR`, and `larp.exe config` prints the paths it resolved (with a `POLICY VIOLATION` line if one is inside the source tree). The packaged Windows `bin\launch.ps1` in the release zip may reset them; that release-packaging fix is separate from this repository. See the [FAQ](faq.md#9-where-are-the-cache-and-data-folders-and-can-i-move-them) for keeping the cache outside the package tree.

---

## 2. Environment Variables (`LARP_*`)

Set these in `Larp\bin\launch.ps1` (or in your shell before running `larp.exe run`):

### Input, Mouse & DualSense
| Variable | Values | Default | Description |
|---|---|---|---|
| `LARP_CONTROLS` | `auto`, `mnk`, `pad` | `auto` | `mnk` forces PC Mouse & Keyboard mode; `pad` disables Raw Input mouse capture; `auto` uses KB+M until a gamepad is used. |
| `LARP_MOUSE_SENS` | finite float > `0.05` | `1.0` | Multiplier for the standard right-stick mouse-look path (can also be set in `controls.ini`); the direct camera path uses `LARP_MOUSE_CAMERA_SENS` instead. |
| `LARP_MOUSE_CAMERA` | `direct`, `1`, `native` | unset (right stick) | On title build `1.0.2.1`, opts into the direct Raw Input camera path (no stick deadzone, smoothing or acceleration). Requires mouse/keyboard input; disabled by `LARP_CONTROLS=pad`. Does not change cursor capture/confinement. |
| `LARP_MOUSE_CAMERA_SENS` | finite float `0.00005..=0.05` | `0.0015` | Direct camera sensitivity in radians per raw mouse count. Values outside this range fall back to the default. |
| `LARP_CONTROLS_INI` | `<path>` | unset | Full path to a custom `controls.ini`. When unset, larp searches `Larp\controls.ini`, `Larp\data\7952987A\controls.ini`, `bin\controls.ini`, then the working directory; `F10 -> Controls` saves to this path. |
| `LARP_MOUSE_SENS` | float (e.g. `1.0`, `1.5`) | `1.0` | Mouse look sensitivity multiplier (can also be set in `controls.ini`). |
| `LARP_MOUSE_INVERT_Y` | `0`, `1` | `0` | Inverts vertical mouse look when `1`. |
| `LARP_WHEEL_SCROLL_INVERT` | `0`, `1` | `0` | Inverts scroll-wheel weapon/radio cycling direction. |
| `LARP_VEHICLE_AUTO_CENTER` | `0`, `1` | `1` | Set `0` to keep the vehicle camera where you left it (no auto-center; build 1.0.2.1). Also `vehicle_auto_center` in `controls.ini`. |
| `LARP_KEYBOARD_DRIVING` | `0`, `1` | `0` | Set `1` for keyboard driving: at the wheel W / S are gas / brake, Shift / Ctrl lean, right / left mouse buttons are LB / RB (build 1.0.2.1). Also `keyboard_driving` in `controls.ini`. |
| `LARP_PROMPTS` | `auto`, `playstation`, `keys`, `xbox` | `auto` | In-game button icon style, chosen once at start. `auto` = key caps with `LARP_CONTROLS=mnk` or when no controller is connected, PlayStation symbols if a DualSense/DS4 is connected, otherwise Xbox; `keys` = PC keyboard key caps. |
| `LARP_DS_TRIGGERS` | `0`, `1` | `0` (`1` in `launch.ps1`) | Enables DualSense adaptive triggers over USB & Bluetooth. |
| `LARP_DS_TRIGGER_RUMBLE` | `0`, `1` | `0` | Mirrors controller rumble onto DualSense triggers. |
| `LARP_DS_LIGHTBAR` | `RRGGBB` hex or `off` | blue | Custom DualSense LED lightbar color (e.g. `FF0080`) or `off`. |
| `LARP_SWITCH` | `0` | on | `0` stops reading Nintendo Switch Pro-style pads (Pro Controller, GameSir Nova in Switch mode) over HID. |
| `LARP_SWITCH_IDS` | `vid:pid[,vid:pid]` (hex) | unset | Extra HID ids read as Switch Pro-style pads. |

### Display, HDR, Upscaling & Frame Generation
| Variable | Values | Default | Description |
|---|---|---|---|
| `LARP_RESOLUTION` | `<WxH>` | title default | Selects the output at startup. On retail build 1.0.2.1, `3440x1440` enables native ultrawide output. `LARP_NATIVE_OUTPUT` and `LARP_NATIVE_SIZE` take precedence, in that order. |
| `LARP_MATCH_MONITOR` | `0`, `1` | `0` | Opt-in. When none of `LARP_RESOLUTION`, `LARP_NATIVE_OUTPUT`, `LARP_NATIVE_SIZE` or an upscaler scale is set and the primary display's current mode is smaller than 4K (width 1280 to 3839), the title's output takes the display's size instead of 3840x2160 shown scaled down, and the upscaler scale is set so the internal render size stays what the default makes of a 4K output (1920 wide: 0.75 at 2560x1440, render 1920x1088). FSR, post-processing and the UI then run at the monitor's size, about 3-4 ms of GPU time per frame less at 2560x1440 on an RX 9060 XT. The size is read once at startup and logged (`settings: LARP_MATCH_MONITOR asks for the monitor's size`). The size takes the same path as `LARP_RESOLUTION`: only `3440x1440` uses the native ultrawide output; other sizes use the UI pool path for non-default resolutions. |
| `LARP_RESOLUTION` | `<WxH>` | title default | Selects the output at startup. On retail build 1.0.2.1, `3440x1440` and `5120x1440` enable native ultrawide output. `LARP_NATIVE_OUTPUT` and `LARP_NATIVE_SIZE` take precedence, in that order. |
| `LARP_DISPLAY_MODE` | `windowed`, `borderless`, `fullscreen` | `windowed` | Automatically enters Borderless or Exclusive Fullscreen at startup. |
| `LARP_STRETCH` | `0`, `1` | `0` | Set `1` to stretch the output over the whole window instead of keeping the picture's aspect ratio. Without it, a monitor whose aspect differs from the output's (16:10, 21:9, 32:9) gets black bars so pixels stay square. Also the `stretch` row in the `F10` menu. |
| `LARP_DISPLAY_REFRESH` | `<Hz>` (`24..500`) | desktop | Target refresh rate when `LARP_DISPLAY_MODE=fullscreen`. |
| `LARP_ADAPTER` | `<index>` or part of a card's name (e.g. `RTX`, any case) | automatic | Graphics card the game runs on. Unset: on a machine with more than one card (an integrated and a dedicated GPU), the first card of Windows' high-performance order when Windows' first card is integrated (as DXCore reports it; on older Windows, less than half the dedicated memory), unless Windows has a per-app graphics preference for `larp.exe` (Settings > Display > Graphics), which is then followed; with one card, or two dedicated cards, Windows' first card. A picked card that cannot run the layer falls back to Windows' first card. `play.log` lists the cards with their index (`host adapters: listed`) and names the one picked (`host adapter:`). Not used under Wine/Proton. |
| `LARP_DARK_TITLE` | `auto`, `1`, `0` | `auto` | Applies Windows 10/11 dark title bar (`auto` follows system theme). |
| `LARP_SKIP_INTRO` | `0`, `1` | `0` | Skips the intro movie at start (the 3840x2160, 450-frame first movie), straight to the menu. No later movie is skipped. |
| `LARP_SKIP_BINK` | `0`, `1`, `all` | `0` | Skips Bink movies: `1` those that play once (logos, intros), `all` the looping ones too (menu backgrounds, which then stay dark). Movies looked up by `GetProcAddress` are not wrapped. |
| `LARP_EXPOSURE` | `-2.0` .. `+2.0` | `0.0` | Live brightness offset in EV (also adjustable live in the `F10` menu). |
| `LARP_HDR` | `0`, `1` | `0` | Enables native HDR10 (`DXGI_COLOR_SPACE_RGB_FULL_G2084_NONE_P2020`) when Windows HDR is on. |
| `LARP_HDR_MAX_NITS` | `200..10000` | EDID | Overrides display peak luminance reported to the title in HDR10 mode. |
| `LARP_HDR_PAPER_WHITE` | `80..500` | `150` | SDR HUD / UI brightness in nits when `LARP_HDR=1`. |
| `LARP_MFG_UNLOCKER` | `0`, `1` | `0` | Loads `winmm.dll` from `mfg\` before D3D12/NGX init to unlock DLSS Frame Gen on RTX 30-series GPUs. |
| `LARP_MFG_UNLOCKER_DLL` | `<path>` | unset | Explicit path to MFGUnlocker `winmm.dll`. |
| `LARP_CVV` | `0`, `1`, `off`, `on` | `0` (`off`) | Opt-in NVIDIA NVAPI CPU-Visible VRAM (CVV) for NVIDIA GPUs with Resizable BAR / expanded BAR1 (> 256 MiB) when D3D12 `GPU_UPLOAD` is unavailable (e.g. RTX 20 Turing or Windows 10 / pre-24H2 RTX 30/40/50; also toggleable in `F10` -> `nvapi_cvv`, applies on next start). |
| `LARP_FG_HUDLESS` | `0`, `off`, `false`, `no` to disable | on | Frame generation excludes the title's interface (DLSS-G `HUDLess` / FSR `HUDLessColor`) by capturing the frame before the UI composite. Set to `0` only if that capture misbehaves; frame generation then works as before it existed. |
| `LARP_FG_PACE_MADE` | `0` to disable | on | Frame generation paces the shown frames from when the GPU has made the first generated one, not from the title's present. Before, the generated frame reached the screen a generation's GPU time late while the title's own frame kept its slot, so the gaps alternated short and long (judder at an even frame count). `0` restores the old timing. |
| `LARP_FG_BACKEND` | `ngx`, `streamline` | `ngx` | Backend of DLSS frame generation. `ngx` is larp's own path (Windows and Wine alike). `streamline` is opt-in: NVIDIA Streamline (`sl.interposer.dll` + `sl.dlss_g`/`sl.reflex`/`sl.pcl`/`sl.common`, `nvngx_dlssg.dll`) is loaded before the device, the direct queue and swap chain are made through its proxies, and DLSS-G generates and paces frames at each present; Reflex then goes through Streamline. Without it, nothing of Streamline is loaded. Anything missing: a warning and the plain present. |
| `LARP_STREAMLINE_DIR` | `<path>` | first holding `sl.interposer.dll` of `<exe>\streamline`, `<exe>\dlss`, `LARP_DLSS_PATH` | Streamline's folder (`LARP_FG_BACKEND=streamline` only). |
| `LARP_STREAMLINE_VERIFY` | `0` to skip | on | Authenticode signature check of `sl.interposer.dll` before it is loaded (`LARP_FG_BACKEND=streamline` only). |
| `LARP_STREAMLINE_LOG` | `<folder>` | unset | Streamline's own verbose log in that folder (`LARP_FG_BACKEND=streamline` only). |
| `LARP_SL_BUFFERS` | `2..8` | `4` | Back buffers of the swap chain while Streamline owns it (`LARP_FG_BACKEND=streamline` only). |
| `LARP_DITTOSR_PATH` | `<folder>` | `dittosr\` beside `larp.exe` | Folder holding DittoSR's `amd_fidelityfx_dx12.dll` (and its `dittosr.ini`): the upscaler `dittosr` and the frame generator `ditto` in the `F10` menu. DittoSR's frame generation is given the frame without the interface and the interface is put back over its frames unmoved (off with `LARP_FG_HUDLESS=0`). |
| `LARP_MAP_MOUSE` | `0` to disable | on (mouse & keyboard) | Mouse on the world map: click = waypoint, drag = pan, wheel = zoom, right click = back. |
| `LARP_FIRST_PERSON` | `0`, `1` | `0` | The title's own first-person view (also the `F10` `first_person` row and `F7` in game). Game build 1.0.2.1 only. |
| `LARP_DEPTH_OF_FIELD` | `0`, `1`, `off`, `on` | `1` (`on`) | *Experimental.* `0` turns the title's depth of field off, so everything stays in focus (also the `F10` `depth_of_field` row). Applies at the next start, when the programs it changes are translated again once. Ported from Darner. |
| `LARP_VIGNETTE` | `0`, `1`, `off`, `on` | `1` (`on`) | *Experimental.* `0` turns the vignette of the final picture off; that pass then uses its translation instead of the faster replacement shader (also the `F10` `vignette` row). Applies at the next start. Ported from Darner. |
| `LARP_AIM_VIGNETTE` | `0`, `1`, `off`, `on` | `1` (`on`) | *Experimental.* `0` turns off the darker vignette, and the exposure shift, when aiming or moving fast (also the `F10` `aim_vignette` row). Applies at the next start. Game build 1.0.2.1 only. Ported from Darner. |
| `LARP_DARK_EDGES` | `0`, `1`, `off`, `on` | `1` (`on`) | *Experimental, partial.* `0` turns off the darker top, bottom and sides of the picture; as with `LARP_VIGNETTE=0`, the final pass then uses its translation instead of the faster replacement shader (also the `F10` `dark_edges` row). Applies at the next start. About half of the composite variants keep them, so square blocks can show; set it back to `1` if they do. Ported from Darner. |

### Audio
| Variable | Values | Default | Description |
|---|---|---|---|
| `LARP_DSP_REVERB` | `0`, `1` | `1` | Set `0` to bypass the CPU convolution reverb. Convolution streams pass their dry input through with the DSP command's gain ramp; useful for comparing audio stutter, but changes the sound. |

### Mods, AMD Workarounds, Performance & Diagnostics
| Variable | Values | Default | Description |
|---|---|---|---|
| `LARP_NO_MODS` | `0`, `1` | `0` | Skips loading `.dll`/`.asi` files from `mods\` when `1`. |
| `LARP_LOAD_DLLS` | `<path>;<path>` | unset | More host DLLs to load, by full path. Each one, and each mod in `mods\`, that exports `victory_on_title_mapped` gets the mapped game image before game code runs. ScriptHook VI uses this ([modding guide](modding.md)). `VICTORY_LOAD_DLLS` is read too. |
| `LARP_HOST_NAME` | `<file name>` (e.g. `host.exe`) | unset | From the start of `run --execute` until the mods are loaded (a `winmm.dll` proxy beside `larp.exe`, MFG Unlocker, `mods\`; a library loaded early, such as NVIDIA's, can pull the proxy in on its own), the process' main module goes by this file name, in the same folder, for mods that only start in a host program they know (`GetModuleFileNameW(NULL)` in their `DllMain`). Put back right after, so larp's own path is unchanged. `winmm.dll` is delay-loaded, so a proxy beside `larp.exe` is loaded by full path at that point instead of at process start; the log and the run summary name the `winmm.dll` in use. |
| `LARP_AGILITY` | `0` | unset (Agility SDK 1.620 from `bin\D3D12\`) | `0` runs on Windows' own D3D12 runtime instead of the bundled Agility SDK; buffer views then fall back to by-element. Without a `bin\D3D12\D3D12Core.dll`, or with one of another version, larp also asks Windows for that runtime or version. For bisecting `0x887A0005`. |
| `LARP_TRAINER` | `0`, `1` | `0` | Maps Z-ROX shared controller-hold page at `0x5A52_4F58_0000`. |
| `LARP_COPY_SLAB` | `0`, `1` | `0` | Opt-in. Host copies of uploaded buffer objects are placed in shared 64 MiB heaps (first-fit, 64 KiB aligned) instead of one committed buffer each. A committed buffer took 330 to 1300 µs to create on AMD (native D3D12 driver), on the thread that runs the buffer-view pass; thousands at a heap's first pass took about a second, and a hundred in one frame of play gave hitches of 30 to 190 ms. A placed buffer is not zeroed (a committed one is), which is safe because title memory's bytes up to the copy's length go up before the copy is first read; ranges return to the heap only when the host destroys the buffer. Heap memory is counted into the copies' pool whole. If a heap or placement fails, the committed buffer is used. |
| `LARP_AMD_GLASS_PREPASS` | `0`, `1` | `0` | Keeps breakable-glass shader `cad3ecfdcdcf2a7d` on AMD GPUs when `1` (skipped by default on AMD to prevent `amdxc64` crash). |
| `LARP_LOW_WINDOW_MB` | `<MiB>`, `0` | `256` | Address space below 4 GiB kept from the start of a run for the title's 32-bit graphics heap (about 185 MB in one piece). Without it, what the process loads before the title asks can leave no stretch that big and the title stops at boot (`0x80000003` at `+0x19f4f58`, #385). `0` = none kept. |
| `LARP_LEAVE_OUT` | `<hash1>,<hash2>` | unset | Comma-separated 16-hex-char shader hashes whose pipelines should be skipped. |
| `LARP_PRELOAD_THREADS` | `low`, `medium`, `high`, `max`, `<1..32>` | `high` (75%; at most 8 on AMD) | Worker thread count for background shader/pipeline compilation. Unset on an AMD GPU the count is capped at 8 (the driver's compiler crashes under parallel load, #208); a value set here wins. |
| `LARP_COMPILER_GUARD` | `0` | on | A crash of the driver's shader compiler on a pipeline worker (an access of the first pages, `amdxc64.dll`, #208) is caught: the worker is replaced, the pipeline is left out and listed in `warm-bad.txt` beside the pipeline blobs, and the next runs pass over it until the translator, the build or the driver changes. If no pipeline is made for 120 s after such a crash the run ends with a message instead of freezing. `0` = not caught. |
| `LARP_WARM_BAD` | `0` | on | `0` leaves `warm-bad.txt` unread: pipelines the driver's compiler crashed on are tried again. |
| `LARP_PRELOAD` | `0`, `1` | `0` | Pipeline preload run: makes the pipelines earlier runs listed, saves the list and blobs, then exits before any input, so the next start's menu hold is short. `LARP_PRELOAD_FLUSH_S` (default `10`) is the wait for the blob writer before exiting. |
| `LARP_WORKER_STACK_MB` | `0`, `<1..1024>` | `64` under Wine, Rust default elsewhere | Stack size of the pipeline worker threads. Under Wine, vkd3d-proton's DXIL to SPIR-V translation can recurse past the 2 MiB default. Reserved, not committed. `0` = Rust default (2 MiB). |
| `LARP_GUARD_HOT` | `<ms>`, `0` | `20` under Wine, `0` elsewhere | A guarded memory block the title writes again within this time of its guarding stays unguarded that long and is re-copied at each refresh instead. Fewer write faults and protection changes, which are far more costly under Wine. `0` = off. |
| `LARP_WINE_NO_SPARSE` | `0`, `1` | `1` under Wine, `0` elsewhere | No reserved (tiled) buffers: ray tracing structure memory, the positions pool and streamed geometry buffers are made whole. Works around an NVIDIA driver GPU VA mapping failure under Proton + vkd3d-proton (`intermapRegisterDmaMapping: Failed to insert new mapping node`) that took the whole PC down. `0` = keep reserved buffers. |
| `LARP_PIPELINE_STARTUP_WAIT` | `0`, `1` | `1` | Set `0` to let a previous-run pipeline cache finish warming in the background instead of holding the menu/world start. Applies only when a prior-run pipeline list exists; a cold first run keeps the normal wait. First use of a pipeline may still hitch; combine with `LARP_PIPELINE_WAIT_MS=8` to cap per-frame waits for non-lasting graphics pipelines. |
| `LARP_PIPELINE_WAIT_MS` | `<ms>` (e.g. `8`) | `0` (off) | Opt-in per-frame wait budget (ms) for non-lasting graphics pipelines to eliminate shader-compilation hitches while driving. |
| `LARP_PIPELINE_WAIT_MULTI_DROP` | `0`, `1` | `0` (off) | When `LARP_PIPELINE_WAIT_MS` is set, `1` keeps applying the per-frame wait budget across subsequent frames for non-lasting graphics pipelines instead of falling back to a full blocking wait after the first drop (`Pending::lasting` pipelines still wait in full). |
| `LARP_PERF_OVERLAY` | `0`, `1` | `0` | Shows the performance panel (frame rate/frame time, GPU busy, memory, pipeline counts) in the output's top-left corner from the start. `F9` toggles it; also the `perf_overlay` row in the `F10` menu. |
| `LARP_LANGUAGE` | `auto`, `en`, `de`, `fr`, `es`, `pl`, `pt-BR`, `tr`, `zh-CN`, `zh-TW` | `auto` (OS UI) | UI/overlay/CLI language (also switchable live in the `F10` menu or via `--lang`). |
| `LARP_SOUND_THREADS` | `0`, `1` | `1` | The title's sound threads (its mixer, the thread queueing APU commands, up to three threads that pace them with 1-2 ms sleeps) and the XMA decoder run in Windows' "Pro Audio" multimedia class (MMCSS), so a CPU whose cores are all busy no longer delays the mixer and makes the sound stutter. `0` leaves every thread at its own priority. With `LARP_XMA_PRIORITY` set, the decoder keeps that priority instead. |
| `LARP_DSTORAGE_WORKERS` | `<1..64>` | logical cores | Worker thread count for DirectStorage decompression. |
| `LARP_DSTORAGE_STAGING_MB` | `<16..512>` | `32` | DirectStorage staging buffer size in MiB for fast NVMe drives. |
| `LARP_STACKS_AT_KILL` | `0`, `1` | `0` | `1` prints every thread's stack when the title's 30 s watchdog kills the run (write to address 0, `+0x23cf683`), to name what the frame loop was stuck in. |
| `LARP_TITLE_WATCHDOG` | `0` | unset (left alone) | `0` tells the title's 30 s watchdog to quit (1.0.2.1 only), so a long stall is not ended as a crash at `+0x23cf683`. A real hang then stays a hang. |
| `LARP_TITLE_MINIDUMP` | `1` | unset (no dump) | `1` lets the title's crash handler (Breakpad) write its minidump of the process (some 70 MB, with the host's modules, the user's paths and name) into `data\<title>\temp`. Its `.crash.log` is written either way; the send to the publisher's crash service never leaves the PC (`modules::net`). |
| `LARP_RT` | `off`, `hardware` | `hardware` | `off`: no ray-tracing structure is built and every ray the title traces misses (the empty top level is bound, the positions' pool is 1 MiB). Frees the structures' card memory (some 130-230 MB) and their build time. Ported from Darner's `DARNER_RT`. |
| `LARP_NO_ADVISOR` | `0`, `1` | `0` | Silences startup NVIDIA shader heap and XMP/EXPO RAM speed warnings. |
| `LARP_NO_AUTO_NVPROFILE` | `0`, `1` | `0` | Set `1` to skip the silent best-effort Windows startup NVIDIA driver profile update that sets the per-app shader heap (`0x001ABC0F`) to at least 1024 MiB. |
| `LARP_LICENSES` | `all`, `*`, or comma-separated store IDs | unset (none owned) | Grants XStore durable add-on licenses offline (e.g., `all` for the Ultimate Edition Upgrade and Vice City Pack, or specific store IDs). |
| `LARP_D3D12_DEBUG` | `0`, `1` | `0` | Enables the Windows D3D12 debug layer (requires Graphics Tools optional feature). |
| `LARP_ANTILAG2` | `0`, `1` | `0` | AMD Radeon Anti-Lag 2 (AMD driver only): the driver paces each frame's start just before the title reads input. Off while frame generation runs. |
| `LARP_D3D12_ADAPTER` | `<index>`, `<part of the name>`, `default` | unset | The GPU the device is made on: a DXGI adapter index or part of its name (case ignored), or `default` for DXGI's default adapter (which follows Windows' per-program graphics preference). Unset: the highest-performance adapter that runs shader model 6.6 (the discrete GPU of a laptop), else DXGI's default. A value that names no adapter is said in the log and ignored. |
| `LARP_PROCESS_PRIORITY` | `normal` (or `0`, `off`) | above normal | The process runs above normal priority, so a busy background program does not starve the title's loading thread. `normal` = as started. |
| `LARP_CASTABLE_FORMATS` | `0`, `1` | `0` | Experimental (AMD RDNA4 DCC): sRGB textures that shaders also write are made typed linear with the sRGB format castable, instead of typeless. Needs enhanced barriers and relaxed format casting; once the driver refuses one, every texture is made as before. |
| `LARP_D3D12_DRED` | set / unset | unset | Device-removed data: on a device removal the log names the command each list stopped at and the faulting GPU address. Small CPU cost. |
| `LARP_D3D12_DEBUG` | set / unset | unset | Enables the Windows D3D12 debug layer (requires Graphics Tools optional feature). Any value turns it on, `0` included: unset it to turn it off. |
| `LARP_D3D12_GBV` | set / unset | unset | GPU-based validation, with `LARP_D3D12_DEBUG` only: out-of-range descriptor indices and the like become debug-layer messages naming the command instead of page faults. Without state tracking. Very slow. |
| `LARP_D3D12_DRED` | set / unset | unset | Device-removed data: on a device removal the log names the command each list stopped at and the faulting GPU address. Small CPU cost. With `LARP_GPU_MARKERS` the breadcrumbs also hold the named range each list was in. |
| `LARP_NAME_OBJECTS` | set / unset | unset (on with DRED or Aftermath) | Names the host's D3D12 objects (`SetName`), as PIX, Nsight Graphics, RenderDoc and DRED show them. |
| `LARP_GPU_MARKERS` | `0`, `1` | `0` (`1` with `LARP_PIX`) | Named ranges (`BeginEvent`/`EndEvent`) on the host's command lists where the work changes kind or the title's render phase changes: the passes PIX, Nsight Graphics, Nsight Systems and RenderDoc show. Small CPU cost per range. See [GPU tools](gpu-tools.md). |
| `LARP_PIX` | set / unset | unset | Loads PIX's GPU and timing capture libraries from the newest `%ProgramFiles%\Microsoft PIX\<version>` before the device, so PIX can attach to the running process. Also turns `LARP_GPU_MARKERS` on unless it is `0`. |
| `LARP_AFTERMATH` | `<folder>` | unset | NVIDIA Aftermath GPU crash dumps (`.nv-gpudmp` and decoded `.json`, shader debug info `.nvdbg`) into that folder. Builds with `--features aftermath` only; off under Wine. |
| `LARP_AFTERMATH_PATH` | `<folder>` | beside `larp.exe` | Folder holding `GFSDK_Aftermath_Lib.x64.dll` (the Aftermath SDK's `lib\x64`). |
| `LARP_BYTE_VIEWS` | `0` | unset (on where supported) | `0` makes every buffer view by element instead of `ID3D12Device15::TryCreateShaderResourceView` byte-offset views. For bisecting `0x887A0005`. |
| `LARP_SHADER_REPLACE` | `<folder>`, `0` | `bin\shader-replace` | Folder of replacement shaders; `0` runs every shader as translated (no folder needed). For bisecting `0x887A0005`. From a source build: `target\shader-replace` (the compiled `.dxil`), not `shaders\replace` (the HLSL sources, all refused). |
| `LARP_FAST_HEAP_TABLES` | `0`/`off` to disable (takes effect on restart) | on | Fast-path `(list.id(), heaps)` cache check in `draw::State::heap_buffers` and `view_shifts`. |
| `LARP_OPT_COPY_BATCH` | `0`/`off` to disable (takes effect on restart) | on | Unifies disjoint `pieces_send` + `small_send` + `heapfeed` copies into one `copy_send`, sorts/coalesces contiguous copies, and orders overlapping runs on one `ID3D12GraphicsCommandList7` with a `COPY_DEST` global enhanced barrier. |
| `LARP_OPT_VIEW_MIRROR` | `0`/`off` to disable (takes effect on restart) | on | Skips redundant `null_for` D3D12 calls via per-slot `null_kind`, shadows `strides` to avoid no-op WC GPU memory flushes, and uses a lock-free `is_buffer` bitset in `HostHeap::note_buffer` (on top of 64-stripe `HostHeap::made`). |
| `LARP_OPT_LIST_REUSE` | `0`/`off` to disable (takes effect on restart) | on | Skips redundant `HostList::clear()` in `HostList::reset()` on already-released lists, guards empty `own_back()`, and batches `SPARE_STATES`/`IDLE` locks in `list::recycle()`. |
| `LARP_OPT_RELEASE_HELD` | `0`/`off` to disable (takes effect on restart) | on | Skips contending on `RELEASING` during speculative `queue::release_held` calls (`try_lock` + `RECHECK` handoff), and drops completed release-only COM uploads/shadows on a bounded low-priority `larp-reaper` thread. |
| `LARP_LOOP_EXIT` | `0`, `1` | `1` on Windows, `0` under Wine | Shader translation: a loop that reaches its iteration limit leaves through its own exit instead of returning from inside the loop. The AMD compiler kept the whole program's values live through such loops (for example 256 VGPRs with spills down to 144). A lane stopped by the limit then goes on after the loop (a pixel is no longer discarded there). Measured on an RX 7900 XT under Windows only, never under vkd3d-proton. Part of the shader cache key. |
| `LARP_JOIN_EDGES` | `0`, `1` | `1` on Windows, `0` under Wine | Shader translation: empty edge blocks are left out, so a loop whose exits all lead to one place has one exit block as DXC writes it. Fewer registers on AMD (for example 144 to 72 VGPRs). Exact: no instruction moves. Measured on an RX 7900 XT under Windows only, never under vkd3d-proton. Part of the shader cache key. |
| `LARP_KEEP_GAME_TAA` | `1` / `true` / `on` / `yes` | off | Keeps the title's built-in TAA pass enabled when DLSS, FSR, or DittoSR is active instead of bypassing it (`taa=0`) to prevent double temporal filtering. |

### Memory, Threading, Shaders & Caching
| Option / Variable | Values | Default | Description |
|---|---|---|---|
| `--card-budget <MB>` *(CLI flag on `larp.exe run`)* | `<MB>` | system VRAM budget | Caps the VRAM budget (in MiB) the layer targets, using the lower of this value and the system's reported budget (also configurable as `card_budget` in the `F10` menu). |
| `LARP_ALIAS_SHARE` | `0`, `1` | auto (`1` if budget < 10 GiB) | Forces alias pool host copies to share memory (`1`) or stay separate per resource (`0`), overriding the automatic 10 GiB budget threshold. |
| `LARP_CORES` | `fast`, `title`, `free` | `fast` | Thread CPU affinity policy: `fast` binds title/frame threads to the fastest core class / largest L3 cache while leaving background workers unbound; `title` maps the 14 console processors onto host cores; `free` leaves all threads unbound. |
| `LARP_DSTORAGE_CACHE_GB` | `<GB>` | `256` | Size limit in GiB for the persistent DirectStorage decoded-result cache (`dstorage\data.bin` in the cache directory). |
| `LARP_RT_WHOLE` | set / unset | unset | Allocates ray-tracing acceleration structure memory and the positions pool as whole buffers instead of reserved (tiled) buffers even when tiled resources are supported (useful for frame captures/replays). |
| `LARP_SHADER_OPT` | `0` or decimal/`0x` hex bitmask | `0x7f` (all passes) | Bitmask of DXIL clean-up passes run during shader translation (`1` dead code, `2` constants/identities, `4` value reuse, `8` branch facts, `16` local loads, `32` wave-half first-lane, `64` cross-block read-only loads); part of the shader cache key. |
| `LARP_SKIP_PIPELINES` | `<hash1>,<hash2>` | unset | Comma-separated 16-hex-char shader hashes whose pipelines are not queued and whose draws/dispatches are skipped. |
| `LARP_DXC_JOBS` | `<1..16>` | `min(cores, 4)` | Build-time worker cap for parallel `dxc` replacement shader compilation in `apps/larp/build.rs`; large shaders (`>150 KiB`, e.g. `191ecaed66eea3b1`) remain serialized to bound peak compiler memory. |
