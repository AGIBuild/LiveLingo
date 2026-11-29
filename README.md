<div align="center">

# LiveLingo

**Speak messy, write sharp — anywhere on your desktop.**

Press a hotkey in any app, think out loud in Chinese, English, or mixed developer speech, and drop **fact-verified AI specs, clean prose, checklists, or live translations** straight back into the input box you came from.

**English** · [简体中文](./README.zh-CN.md) · [Latest Release](https://github.com/AGIBuild/LiveLingo/releases/latest) · [Changelog](./CHANGELOG.md) · [Contributing](./CONTRIBUTING.md)

[![Release](https://img.shields.io/github/v/release/AGIBuild/LiveLingo?label=Release&color=4358d8)](https://github.com/AGIBuild/LiveLingo/releases/latest)
[![Platform](https://img.shields.io/badge/Platform-macOS%20Apple%20Silicon%20%7C%20Windows%20x64-136f47)](#installation)
[![Privacy](https://img.shields.io/badge/Privacy-100%25%20Local%20by%20Default-2648b0)](#privacy--security-by-design)

</div>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/composer-hero-en-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="docs/assets/composer-hero-en-light.png">
  <img alt="LiveLingo Composer floating above Cursor in side-by-side AI task spec mode" src="docs/assets/composer-hero-en-light.png">
</picture>

> **Above:** Summoned over **Cursor** with `Ctrl+Alt+T`. A messy spoken thought with a mid-sentence self-retraction (*"set retries to 3… wait no, turn off client auto-retry"*) and unit contrast (*"30 seconds, not 30 minutes"*) is structured into a clean **AI task spec**, verified by `FactAnchorGate`, and ready to insert on `Enter`.

---

## Why You'll Want to Try It Today

Most voice tools stop at raw transcription — or run your words through an unchecked LLM prompt that invents facts, drops negations, or wraps a 15-word nudge in corporate boilerplate. **LiveLingo 2.6** is built around one quiet floating window — **the Composer** — engineered for how developers and bilingual knowledge workers actually think out loud:

- **Turns stream-of-consciousness into executable AI specs.** When speaking to Coding Agents (`Cursor`, `VS Code`, `Claude Code`, `Copilot`) or office AI, people naturally bury the real instruction at the end and revise numbers mid-sentence. **AI task spec (`⌘1`)** hoists your goal to the top, prunes retracted ideas (*"3 retries"* disappears cleanly), isolates hard guardrails, wraps code symbols in backticks, and outputs 1–3 crisp lines for short steering instead of rigid empty headings.
- **Knows which app you're in — with zero extra UI clutter.** Summon in **Cursor / VS Code / Terminal** and it starts on *AI task spec*; in **Linear / Jira** on *Action items*; in **Notion / Feishu Docs / Word** on *Briefing & minutes*; in **Mail / Outlook** on *Formal prose*; in **Slack / WeChat** on *Natural cleanup*. Pick anything else once and LiveLingo remembers it per app.
- **Deterministic safety gates block hallucinations before you hit Enter.** Every polished sentence or document is audited by `VerbatimGate` or `FactAnchorGate`: active numbers, negations, glossary terms, and code identifiers are locked; unrequested code blocks (*execution hijack*) and *"You are a senior architect…"* roleplay slop are intercepted automatically. Your raw transcript always stays intact for side-by-side comparison or instant mode switching.
- **Bilingual Chinese ↔ English speech that speaks developer.** Combines 480 ms live streaming preview with `Qwen3-ASR 1.7B` settled recognition, 48 built-in AI & engineering hotwords (`Agent`, `Skill`, `MCP`, `Prompt`, `PR`, `API`, `SDK`, `CLI`…), custom translation glossaries, and one-click inline accent learning (*Save & remember: `Scale → Skill`*).
- **100% local offline, zero-RAM shared local hosts, or opt-in cloud.** Run SHA256-pinned built-in models on Metal / GPU, **reuse models already loaded in LM Studio, Ollama, Bionic, or Llama.app** over loopback with zero duplicate downloads or extra memory, or connect your own **Microsoft Foundry / OpenAI / Alibaba Bailian `Qwen-Audio-3.1-ASR`** endpoints per stage.

---

## Tour the Latest Interface

### One Pill, Five Orthogonal Polish Modes & Live Bilingual Translation

| Multi-Scenario Output Menu (`⌘1`–`⌘5`, `⌘T`, `⌘0`) | Side-by-Side Live Translation (`中文 ↔ English`) |
|---|---|
| ![Composer multi-scenario output menu](docs/assets/composer-modes-en.png) | ![Composer side-by-side live translation](docs/assets/composer-translate-en.png) |

Switch freely between modes even *after* stopping the microphone — `Draft` caches each mode without touching your raw transcript:

| Mode | Shortcut | Smart-Matched Host Apps | What It Does | Safety Gate |
|---|---|---|---|---|
| **AI task spec** | `⌘1` / `Ctrl+1` | Cursor, VS Code, Windsurf, Claude, ChatGPT, Terminals, JetBrains | Hoists buried goals, prunes mid-speech retractions, isolates positive/negative guardrails, preserves `` `code` `` identifiers; short steering outputs plain lines without header bloat | `FactAnchorGate` + no-execution guard |
| **Natural cleanup** | `⌘2` / `Ctrl+2` | Slack, WeChat, Teams *(global default)* | Joins pause-broken clauses, strips fillers (`um`, `uh`, `呃`, `那个`) and stutters, repairs homophones while keeping your natural voice | `VerbatimGate` |
| **Formal prose** | `⌘3` / `Ctrl+3` | Apple Mail, Outlook, Thunderbird, Superhuman | Concise, polite paragraphs for email and PR reviews — explicitly bans corporate buzzwords | `FactAnchorGate` |
| **Action items** | `⌘4` / `Ctrl+4` | Linear, Jira, Reminders, Todoist, Things, OmniFocus | Filters chatter and rejected ideas into verb-first `- [ ]` Markdown tasks; keeps stated owners/conditions and never invents deadlines | `FactAnchorGate` |
| **Briefing & minutes** | `⌘5` / `Ctrl+5` | Notion, Obsidian, Feishu/Lark Docs, Confluence, Word, Pages | Bottom-Line-Up-Front (`BLUF`) summary followed by key decisions, metrics, and next steps | `FactAnchorGate` |
| **Translate (`→ EN / 中文`)** | `⌘T` / `Ctrl+T` | Any app (`⌘L` swaps target language) | Incremental Chinese ↔ English translation with protected code spans, URLs, and locked glossary terms | Literal & glossary preservation |
| **Original** | `⌘0` / `Ctrl+0` | Any app | Inserts your raw recognized or typed wording untouched | Raw passthrough |

> Need team-specific formats? Open **Settings → Polish modes** to create custom modes from one-click starter templates (**Bug & Repro Steps**, **Spec / Acceptance Criteria**, **Commit Message**) with full safety-gate protection.

### Redesigned 6-Section Settings & 3-Way Model Routing

| Models & Services (`Built-in · Local Host · Cloud`) | Polish Modes & Smart Host Matching |
|---|---|
| ![Settings Models and Services](docs/assets/settings-models-en.png) | ![Settings Polish Modes](docs/assets/settings-polish-en.png) |

The `1090×768` Settings window organizes every control into **3 groups and 6 focused sections** with instant **`⌘K` / `Ctrl+K` search**:

1. **General** — Summon hotkey, write-back key (`Enter` vs `Ctrl+Enter`), visual theme cards (*Follow system* / *Light* / *Dark*), interface language (`English` / `中文`), per-app remembered choices, and in-memory draft cleanup.
2. **Speech & translation** — Microphone selector, auto-dictate on summon, startup speech preloading, default output cards, and `中文 ↔ English` translation direction.
3. **Polish modes** — Default polish mode, smart host-app matching toggle, 2-column preset cards (inspect, tune, toggle, or add custom presets), and collapsible advanced base prompt.
4. **Glossary & corrections** — Built-in 48-term developer hotword preview plus dedicated tabs for **Accent corrections (`spoken ⇒ canonical`)** and **Glossary terms (`source → target` or keep-as-written)**.
5. **Models & services** — Live hardware & concurrent memory residency gauge, one-click **Hot Local Host** banner, 4 pipeline tabs (*Speech recognition*, *Cleanup & polish*, *Translation*, *Local storage*), and a clean **`Built-in local | Local host | Cloud service`** source switcher per stage.
6. **About & diagnostics** — Version badge, background auto-update status, and a one-click privacy-safe diagnostic snapshot (never includes anything you said or typed).

---

## Installation

Download the latest installer from [**GitHub Releases**](https://github.com/AGIBuild/LiveLingo/releases/latest).

### macOS (Apple Silicon `osx-arm64`, macOS 12+)

Download `LiveLingo-<version>-osx-arm64.pkg`.

Because the `.pkg` installer is not signed with an Apple Developer ID certificate yet, macOS Gatekeeper blocks opening it directly. Install it in one command from Terminal:

```bash
sudo installer -pkg ~/Downloads/LiveLingo-*-osx-arm64.pkg -target /
```

*(Alternatively, double-click the `.pkg` in Finder, dismiss the Gatekeeper dialog, and click **Open Anyway** in **System Settings → Privacy & Security**.)*

If macOS blocks `/Applications/LiveLingo.app` on first launch, clear any quarantine attribute or allow it under **System Settings → Privacy & Security → Open Anyway**:

```bash
xattr -dr com.apple.quarantine /Applications/LiveLingo.app 2>/dev/null || true
```

On first run, grant **Microphone**, **Accessibility**, and **Input Monitoring** permissions in **System Settings → Privacy & Security** so LiveLingo can capture audio, listen for the global hotkey, and paste text back into your active app.

### Windows (`win-x64`, Windows 10 / 11)

1. Download `LiveLingo-<version>-win-x64.msi` and double-click to install (per-user install — no administrator privileges required).
2. If Windows SmartScreen warns about an unrecognized app, click **More info → Run anyway**.
3. Windows 11 includes **WebView2** out of the box. On Windows 10, install the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/) if it is not already present.
4. Allow **Microphone** access in **Settings → Privacy & security → Microphone** when prompted.

> Both macOS and Windows installers support seamless automatic background updates via [Velopack](https://velopack.io/) from GitHub Releases.

---

## How It Works & Keyboard Shortcuts

1. **Summon anywhere** with `Ctrl+Alt+T` (customizable). The Composer floats right above the input box you were using.
2. **Speak, type, paste, or import audio.** Press `⌘D` (`Ctrl+D` on Windows) — or enable *Start dictating when summoned* to talk immediately with nothing to hold down. While you speak in a polish mode, local KV cache is pre-warmed; the moment you stop, tokens stream live into the result pane with non-destructive Markdown highlighting. You can also import a `.wav` recording (`⌘O`) for a timestamped transcript timeline and export `.txt`, `.md`, or `.srt` subtitles (`⌘S`).
3. **Compare, switch, or refine.** Toggle **Side by side** in the `⋯` menu (or drag the window edges / press `⌘E`) to compare Original and Result with independent pane scrolling. Switch between `⌘1`–`⌘5`, `⌘T`, and `⌘0` at any time without losing your spoken transcript, or click **Edit** on any sentence to save an inline accent rule.
4. **Press `Enter` to write back.** LiveLingo injects the finished text into the exact input box you came from without auto-submitting it. If the target window closed while you were dictating, LiveLingo safely holds your draft instead of typing into the wrong window.

| Action | macOS | Windows |
|---|---|---|
| Summon Composer in any app | `Ctrl+Option+T` *(default)* | `Ctrl+Alt+T` *(default)* |
| Start / stop dictation | `⌘D` | `Ctrl+D` |
| Write back to target app / New line / Hide | `Enter` / `Shift+Enter` / `Esc` | `Enter` / `Shift+Enter` / `Esc` |
| Polish modes: AI task · Natural · Formal · To-dos · Briefing | `⌘1` · `⌘2` · `⌘3` · `⌘4` · `⌘5` | `Ctrl+1` · `Ctrl+2` · `Ctrl+3` · `Ctrl+4` · `Ctrl+5` |
| Translate / Swap target language (`English` ↔ `中文`) | `⌘T` / `⌘L` | `Ctrl+T` / `Ctrl+L` |
| Original wording (no cleanup) | `⌘0` | `Ctrl+0` |
| Copy result / Clear & new draft / Recent drafts | `⇧⌘C` / `⌘N` / `⌘R` | `Ctrl+Shift+C` / `Ctrl+N` / `Ctrl+R` |
| Import WAV recording / Export (`TXT`, `MD`, `SRT`) | `⌘O` / `⌘S` | `Ctrl+O` / `Ctrl+S` |
| Enlarge or restore window / Open Settings | `⌘E` / `⌘,` | `Ctrl+E` / `Ctrl+,` |
| Search inside Settings | `⌘K` | `Ctrl+K` |

---

## Model Lineup & 3-Way Engine Architecture

Click the **Local / Cloud** chip in the Composer header at any time to inspect the exact model used for every stage, or watch the quiet status line in the footer.

### 1. Built-in Local Models (Offline, SHA256-Pinned)

On the **32 GB recommended hardware baseline** (Apple M2+ or 32 GB Windows 11 PC), `ModelAdvisor` keeps speech, cleanup, and translation co-resident for zero-wait switching — while offering a shared 35B MoE flagship and lightweight fallbacks (`0.6B` / `2B` / `1.8B`) for heavier background workloads:

| Stage | Model | Download Size | Notes |
|---|---|---|---|
| **Live speech preview** | `X-ASR` 480 ms streaming (`zh-en`) + `Silero VAD` | ~135 MB | Instant append-only text while speaking |
| **Settled speech & WAV import** | `Qwen3-ASR 1.7B` *(default)* / `0.6B` / `X-ASR Offline` | ~2.4 GB / ~880 MB / ~136 MB | High-accuracy bilingual second pass with repetition guards |
| **Unified polish & translation** | `Qwen3.6 35B-A3B` MoE (`IQ4_XS`, ~3B active/token) | ~17.7 GB | Single shared `llama-server` instance for both roles |
| **Cleanup & scenario polish** | `Qwen3.5 9B` *(default)* / `4B` / `2B` (`Q4_K_M`) | ~5.7 GB / ~2.7 GB / ~1.3 GB | Streaming document polish, KV pre-warm, 1x gate self-repair |
| **Translation (`中文 ↔ EN`)** | `Index-Translate 9B` *(default)* / `Hy-MT2 7B` / `Index-Translate 2B` / `Hy-MT2 1.8B` | ~5.8 GB / ~4.6 GB / ~1.3 GB / ~1.1 GB | Dedicated translation models with code & glossary preservation |
| **Local LLM runtime** | `llama.cpp` (`b11980`) | ~16–24 MB | Downloaded on demand, verified by SHA256 |

Third-party model and library licenses are inventoried in [THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md).

### 2. Shared Local Model Hosts (Zero Extra RAM, Zero Duplicate Downloads)

Already running local LLMs on your workstation? **Settings → Models & services → Local host** automatically discovers running loopback servers in parallel:

- **Bionic** (`127.0.0.1:1235`), **LM Studio** (`127.0.0.1:1234`), **Ollama** (`127.0.0.1:11434`), **Llama.app** (`127.0.0.1:9931`), plus OpenAI-compatible local servers (`:8080`, `:1337`, `:8000`, or custom loopback ports).
- Reuses models already warm in VRAM/unified memory with native reasoning-off control, supports delegated downloads into your host's library, and enforces **strict loopback-only routing** so data never leaves your machine.

### 3. Opt-in Cloud Endpoints (Off by Default)

- **Text cleanup & translation**: Connect Microsoft Foundry or any OpenAI-compatible `https://` endpoint per stage. Microphone audio is never uploaded for text stages.
- **Cloud speech**: Optional support for Alibaba Bailian **`Qwen-Audio-3.1-ASR`** (`qwen-audio-3.1-asr-flash-message` over WebSocket or `flash` over HTTPS) with P0/P1 tiered hotwords and native polish.

---

## Privacy & Security by Design

- **Local by default.** Speech recognition, cleanup, and translation run offline on your machine unless you explicitly enable a cloud stage in **Settings → Models & services**.
- **Explicit cloud boundaries, zero silent fallbacks.** Save multiple cloud endpoints with API keys stored exclusively in the OS secret store (macOS Keychain / Windows Credential Manager), never in `settings.json`. Enabling or switching a cloud endpoint asks for confirmation first; deleting an endpoint or changing its host turns cloud routing off. Cloud errors are surfaced clearly and **never silently retried on another service**.
- **Consent-gated, hash-verified downloads.** Built-in models download only after you agree, directly from their pinned upstream revisions, and are verified against hardcoded SHA256 hashes before use.
- **Clean user-data isolation.** Settings, models, and logs live in `~/Library/Application Support/LiveLingo` (macOS) or `%LocalAppData%\AGIBuild\LiveLingo` (Windows) — outside the application bundle so updates preserve them, and deleting that single folder removes everything LiveLingo ever stored.
- **Zero content logging.** Recent drafts (last 5) live in RAM only and vanish on exit. Remembered per-app preferences store only the app identifier, output mode, and translation direction in `preferences.json` — never window titles, text, or audio. Window geometry logs (`logs/livelingo-*.log`, searchable via `PROBLEM=`) record sizes and process names only, never what you said or typed.
- **Transparent updates.** Installed builds check this repository's GitHub Releases feed periodically. Set `Update.UpdateUrl` to `""` in `settings.json` to disable update checks completely.

---

## Requirements & Current Status

- **Recommended hardware:** Apple Silicon Mac (**M2 or newer** with **32 GB+ unified memory**) on macOS 12+, or an x64 Windows 10/11 PC with **32 GB+ RAM** and a discrete GPU (lighter fallback models and shared local hosts remain selectable for constrained workloads).
- **System web view:** Rendered via native system WebView (`WKWebView` on macOS, `WebView2` on Windows) using an embedded, zero-network CSP-nonced Preact + htm bundle.
- **Audio import:** Recording import currently reads uncompressed `.wav` files; `.m4a` / `.mp3` platform decoding is planned.
- **Validation status:** Developed and benchmarked on Apple Silicon (36 GB). Broader Windows hardware matrix and live production cloud endpoint soak tests are ongoing. Project license selection is pending (no `LICENSE` file yet; see [THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md)).

---

## Build & Test from Source

Requires [.NET 10 SDK](https://dotnet.microsoft.com/download). Build automation uses [Fallout](https://github.com/Fallout-build/Fallout):

```bash
dotnet tool restore
dotnet run --project src/LiveLingo.Desktop                        # Run in development mode
./build.sh Test                                                   # Unit + Web UI Playwright tests, coverage & mutation gates
./build.sh ProbeTranslation                                       # Real-model translation probe (downloads pinned GGUF)
./build.sh ProbeVoice --ProbeCorpus poc/voice-dictation/corpus    # End-to-end voice + polish probe
```

See [CONTRIBUTING.md](./CONTRIBUTING.md) for architecture rules, ViewModel/Web bridge contracts, packaging targets, and testing gates.

---

## Architecture & Design Specs

- [Composer Architecture & Rewrite Spec](docs/superpowers/specs/2026-10-31-livelingo-composer-design.md)
- [Multi-Scenario Streaming Polish & `FactAnchorGate` Design](docs/superpowers/specs/2026-11-27-multi-scenario-polish-design.md) · [Interactive Prototype v5](docs/superpowers/prototypes/livelingo-ux-v5/README.md)
- [Local Model Host Integration & 6-Section Settings Design](docs/superpowers/specs/2026-11-28-local-model-host-integration-design.md) · [Interactive Prototype v6](docs/superpowers/prototypes/livelingo-ux-v6/README.md)
- [Bilingual Dictation, Hotwords & Accent Glossary Design](docs/superpowers/specs/2026-11-13-bilingual-dictation-polish-and-glossary-design.md)
- [Qwen-Audio-3.1-ASR Cloud Speech & Per-Model Speech Strategies](docs/superpowers/specs/2026-11-22-qwen-audio-3.1-asr-integration-design.md)
- [Benchmarks & Evidence: Voice Dictation Spec](docs/superpowers/specs/2026-10-29-voice-dictation-design.md) · [Translation POC Report](poc/text-translation/REPORT.md)
