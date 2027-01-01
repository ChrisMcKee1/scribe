# AGENTS.md: Scribe

> Context for AI coding agents working on **Scribe**. Read this first when you pick up
> fresh work; it captures the durable facts, commands, architecture, and hard‑won gotchas
> so you don't relearn them every session. Human‑facing docs live in
> [`README.md`](README.md) and [`CONTRIBUTING.md`](CONTRIBUTING.md).

## What Scribe is

Private, **offline by default** push‑to‑talk voice dictation for **Windows 11**. Hold a key,
speak, release: punctuated text is typed into whatever app has focus. Audio is captured,
transcribed in memory on the CPU, and discarded when a local speech model is selected.
The optional MAI-Transcribe-2 cloud speech model sends audio and up to 500 dictionary and
AI-permitted word pack phrases to Microsoft Foundry when explicitly selected, independently
of AI cleanup. Another optional online feature is AI cleanup against a user‑configured Azure/Foundry/OpenAI‑compatible
endpoint or GitHub Copilot (strictly opt‑in, never audio). Each cleanup request carries the recognized
text, the cleanup instructions and the vocabulary glossary (the terms from your dictionary and the word packs
you let AI cleanup use that the dictation appears to mention, within its budget); see
[What cleanup sends](#what-cleanup-sends-keep-the-disclosure-true).

Cloud speech uses `TranscriptionAdmission`, captured from the recording's settings and vocabulary.
The ordinary transcription overloads stay local. Each cloud send, including the enhanced-mode retry,
rechecks the admitted word pack scope with `TryHandOff`; a refusal uses local Parakeet instead.
Credentials, sends and body reads share one 25-second deadline, redirects are disabled, and an
unsupported success-response shape falls back locally rather than discarding the dictation.

**Feature surface (so you don't reinvent what's shipped):** overlay pill with a 9‑anchor
position picker + on‑screen preview; user **dictionary** (CSV import/export, history‑mined
suggestions); **word packs** (the dictionary libraries, renamed: eleven built-in packs plus your own and imported CSVs,
edited on the Dictionary page's Word packs tab and shown as one A to Z list; see the word pack sections below); **voice
snippets** (spoken trigger → saved template); **per‑app profiles**
(writing style + newline mode by focused process); **AI cleanup** across four providers
(Foundry Local on‑device, Microsoft Foundry via `az login` **or an Entra service principal**, GitHub Copilot, or
any OpenAI‑compatible endpoint like Ollama/LM Studio/OpenRouter), with **Test connection** for the remote ones;
**silence auto‑stop** for toggle mode;
**Try dictation** (the Playground until 0.4.4) for testing normal push-to-talk with raw recognition,
dictionary/library/snippet replacement highlights, and per-step timings across the full pipeline;
**Find a setting** (a search box over every page); Settings and the recording indicator follow Windows text size;
**diagnostics** panel (P50/P95 decode latency + RTF from local history, per speech model); **usage insights**
(local totals/trend chart/top apps/recurring terms with one-click dictionary add; opt-in AI
insight sends aggregate totals + dictionary-covered term labels ONLY, and withholds a label whose
replacement is multi-line or over 100 characters as written; novel mined terms never
leave the machine); **space after each dictation** (on by default, Settings > Dictation > Typing; only the
target gets it, so history, the tray's recent dictations, the recovery copy and quick add keep the text as dictated;
see [Text insertion](#text-insertion-the-space-after-a-dictation-read-before-touching-dictationinsertion));
**dictation recovery** (last 5 transcripts in a tray submenu, injection
failure raises a recovery notification); **tray quick add to dictionary** (chip-style word picker
over a recent dictation that saves the fix and repairs that transcript in place); **dictionary
cleanup** (finds terms whose spoken and written forms have both never appeared in history, and
disables them by default rather than deleting); tray quick toggles (AI cleanup on/off, pause), a tray Microphone
submenu (the Windows default or a specific device, plus Sound settings) and a
first-run **welcome**; push-to-talk on any key, two-key chord, key with Ctrl, Alt or Shift, or a spare **mouse
button** (middle, back or forward, alone or in a chord with a key; any other button through the key its software
sends, such as F13; see the hook section); an **About** page links privacy, support, source, and
the GitHub star path.
The default writing style ships
editorial number/date/time/acronym + self‑correction + redundancy rules and is the
benchmark‑validated optimum (see `docs/model-leaderboard.md`; a stricter A/B regressed it).

**The model is multilingual already.** The bundled `parakeet-tdt-0.6b-v3-int8` handles ~25
European languages out of the box. It is a **transducer** with the vocabulary baked in, so
there is **no runtime language parameter**, so do NOT build a "language picker" setting; the
model auto‑handles whatever is spoken. (Whisper takes a language hint; this does not.)

## Mono-repo note: native macOS port (`macos/Scribe`, PR #61)

`macos/Scribe` is a real, hand-maintained macOS reimplementation, not a shared-code port of
`Scribe.Core`. It is a separate Swift Package Manager app: `macos/Scribe/Package.swift` declares
package `ScribeMac` (Swift tools 6.0, so Swift 6 language mode with strict concurrency checking,
macOS 13 or later), the executable target `Scribe`, and two test targets: `ScribeTests`, the unit
tests, many ported 1:1 from the C# xUnit suites, and `ScribeScenarioTests`, headless scenarios on the
committed speech fixtures in `tests/fixtures/speech`. No macOS build path references any C# project in
this repo. If you change Windows-side behavior in `Scribe.Core`, such as dictionary matching,
snippets, cleanup prompt composition, diagnostics percentile math, usage-insight aggregation, or CSV
import/export, assume a parallel Swift copy under `macos/Scribe/Sources/Scribe/` and its tests may
need the same edit, then check `macos/PORTING-PLAN.md` before you claim parity still holds.

Where the macOS port lives: sources in `macos/Scribe/Sources/Scribe/`, tests in
`macos/Scribe/Tests/ScribeTests/` and `macos/Scribe/Tests/ScribeScenarioTests/`, packaging scripts in
`macos/Scribe/scripts/` (`build-app.sh`, `make-dmg.sh`, `notarize.sh`, `setup-dev-signing.sh`). Count
files and tests rather than trusting a number written down. The docs are `macos/README.md`, the
build, run and test guide and the current feature list; `macos/PORTING-PLAN.md`, whose "Parity at a
glance" table says area by area what is present, partial, missing or not applicable, and whose
row-by-row checklist says how each feature is built and what of it is verified only by tests; and
`macos/CLEANUP-MODEL-BENCHMARK.md` plus `macos/benchmark_cleanup.py`, the separate macOS local-model
cleanup benchmark whose heuristic scores are explicitly not directly comparable to Windows'
`docs/model-leaderboard.md`.

Key macOS architecture facts before you edit it:

- **Lifecycle.** `main.swift` is a thin entry point. `DictationController`, on the main actor, owns
  every recording, the pipeline, what the tray and the pill show, and shutdown, and reaches
  everything else through the protocols in `DictationServices.swift`, so its tests run on fakes and
  gates. Quit answers `.terminateLater` (`ApplicationTermination`) and replies only once a paste in
  progress has put the pasteboard back, recognizers and `az` or `foundry` children have been stopped
  and reaped, and history has drained within its bound.
- **Pipeline.** With AI cleanup off: snippets, then the dictionary and libraries, as on Windows. With
  cleanup on, every replacement is decided once on the raw transcript, exactly as cleanup off decides it
  (`TextPostProcessor.correctVocabulary`): the vocabulary rules' replacements (one line of at most 100
  characters, no em or en dash, already in the reply's normal form, which keeps a space before ".NET") are made
  in the text the provider is sent and its reply is checked against, and the snippets' and every template-like
  replacement, plus every rule from a word pack kept from AI cleanup, are held back and made on the reply where it kept the words that set them off and had not written
  the whole replacement around them already (`finishAfterCleanup`). No rule is ever matched against the model's
  text, so a model that returns what it was sent gets exactly the cleanup-off text from the rules
  (`TextPostProcessorPropertyTests`; the response guard still rewrites dashes in the reply). No glossary is sent
  (porting Windows' is an open decision). Never let a snippet body or a template-like replacement reach a
  provider. The rules are compiled off the main actor (`DictationRuleSnapshot`) and installed in one step.
- **Speech recognition.** Foundry Local `parakeet-tdt-0.6b-v2` (English only), its port found with
  `foundry status -o json`. The app bundles no runtime or model: users install Foundry Local, and
  Ollama if they want it for cleanup.
- **Silence auto-stop.** `SilenceAutoStopTracker`, a port of Windows' adaptive tracker, applied per
  recording through `CaptureStopPolicy`: the tray's test dictation always, Caps Lock (the default key,
  a toggle) only when the user opts in (off by default, as on Windows), a held key never. Every
  recording also stops at ten minutes. Scribe only listens to Caps Lock and never changes its lock
  state: a Caps Lock recording starts only when the lock turns on and ends at its next change, so a light
  left on with nothing recording comes back in step after one tap.
- **Child processes.** Every `az` and `foundry` run goes through `ProcessRunner` (`posix_spawn` into a
  process group of its own, a deadline, cancellation that terminates, escalates and reaps the group).
  Do not start a child process any other way.
- **Logging.** Only through `ScribeLog`, which is shape-only by construction: a message is a
  `StaticString` and values are typed fields (counts, integers, durations, enum case names, flags, and
  `.failure(error)`, which logs a `FailureShape`); `.sensitive` is only for a device or profile name
  or a path, and is redacted. Never log a transcript, rule, snippet, prompt, endpoint or key. Events go
  to the unified log (subsystem `com.scribe.macos`) and, above debug, standard error; there is no log
  file. Tests pin this with `recordScribeLog` and `PrivacyCanary`.
- **Persistence and secrets.** A SQLite store of its own, `scribe.db` in
  `~/Library/Application Support/Scribe/` in WAL mode (`PersistenceStore`), not Windows' database, with
  non-destructive probe-then-`ALTER TABLE` migrations; API keys and client secrets in the Keychain.
  AI cleanup mirrors the Windows provider categories: Foundry Local, managed Ollama, any
  OpenAI-compatible endpoint, and Microsoft Foundry cloud (Azure CLI or service principal). Verify the
  current configuration surface in `macos/PORTING-PLAN.md` and `macos/README.md` before editing setup
  guidance.
- **Overlay.** In-process: `OverlayPanelController` hosts a borderless, non-activating `NSPanel` with
  SwiftUI content, no separate overlay process or IPC.
- **Packaging.** Still dev-focused: `build-app.sh` produces an ad-hoc signed `.app`, and
  `macos/README.md` is the source of truth for the gaps around notarization and auto-update.

Building and testing: there is no Swift toolchain on a Windows dev box, so
`.github/workflows/macos.yml` is the compiler and test runner. A push to `macos/**` builds debug and
release on macOS 15 and 26 and fails on any compiler warning, builds `Scribe.app` with `build-app.sh`
and checks its Info.plist, signature and bundled libraries, runs `swift test --parallel` over both
test targets, runs the thread and address sanitizer jobs, fails on
an em or en dash under `macos/`, and lints with `swift format lint --strict` using the Swift 6.1
formatter (Xcode 16.4) and `macos/Scribe/.swift-format` (4-space indent, 120 columns), where any
finding fails the job. On a Mac, `swift test --package-path macos/Scribe --parallel` runs the same
tests. The runners cannot grant Microphone, Accessibility or Input Monitoring access and have no
screen to look at, so the event tap, a real microphone, insertion into real apps, the overlay and
login item approval still need a real Mac.

If your Windows PR changes behavior that the Swift port mirrors, call out in your PR description or
commit message that the matching row in `macos/PORTING-PLAN.md` may now be stale. There is no
automation keeping the C# and Swift implementations in sync.

An earlier, separate macOS prototype branch (`feat/macos-apple-silicon`) was never merged, and it is
not the current macOS effort described here.

## Tech stack (be specific, versions matter)

- **Language / runtime:** C# / **.NET 10**, targeting **Windows 11** (`net10.0-windows10.0.22000.0`),
  **.NET 10 SDK 10.0.301+**. Scribe optimizes for current Windows and does not carry a Windows 10
  compatibility story: the Store package refuses to install below 19041 and the product is Windows 11
  only, so do not lower `SupportedOSPlatformVersion` to "widen support". It buys nothing real and
  blocks Windows 11 APIs and WinML hardware acceleration.
- **App shell:** **WPF** tray app (`src/Scribe.App`), **`win-x64` and `win-arm64`**, self-contained.
- **Recording overlay:** **WinUI 3 / Windows App SDK** (the WinUI, Foundation, InteractiveExperiences
  and Base component packages at the 2.7.2 servicing level) as a *separate* unpackaged,
  self-contained process (`src/Scribe.Overlay`, `Scribe.Overlay.exe`), built for the same
  architecture as the app. See
  [Overlay architecture](#overlay-architecture-read-before-touching-the-pill); it is not
  a normal window.
- **ASR:** NVIDIA **Parakeet TDT 0.6b v3** (CC‑BY‑4.0) via **sherpa‑onnx 2.0.4**
  (Apache‑2.0) on CPU, running on the ONNX Runtime 1.30.0 that Foundry Local brings (it outranks the 1.28.2
  sherpa-onnx bundles; see the dependency rules). **VAD:** Silero (MIT). Native runtime is
  per-architecture; see [Architecture support](#architecture-support-x64-and-arm64). Since 0.5.17 the
  English-only **Parakeet Unified 0.6B** (NVIDIA Open Model License) ships beside it as a choice; see
  [Speech models that ship with the app](#speech-models-that-ship-with-the-app-read-before-adding-one).
- **AI cleanup:** Microsoft **Agent Framework** (`AIAgent`), one code path for on‑device
  **Foundry Local** (`Microsoft.AI.Foundry.Local` 2.x, WinML built in) and cloud **Microsoft Foundry**.
- **Persistence:** SQLite via `Microsoft.Data.Sqlite`. **Packaging/updates:** Velopack.
- **Hosting and platform libraries:** the .NET 11.0.1 builds of `Microsoft.Extensions.*`,
  `Microsoft.Data.Sqlite` and `System.Security.Cryptography.ProtectedData`. They carry .NET 10 assets; the app still
  targets and ships the .NET 10 runtime.
- **Build system:** central package management (`Directory.Packages.props`), shared version
  in `Directory.Build.props`. Read `<VersionPrefix>` from that file rather than trusting a
  number quoted here; a version pinned in prose is stale the next time anyone ships.

### Dependency rules learned the hard way

- **Do not wrap an SDK capability that already exists.** If Foundry Local, Agent Framework or
  Extensions.AI exposes something, call it. Helper types that re-derive information the SDK already
  states (parsing model aliases, guessing hardware) are how correctness bugs get built.
- **Query the NuGet feed for versions, never a web search.** `dotnet package search <id>
  --exact-match --format json` is authoritative; a search result claimed 1.17.0 when the feed had
  1.18.0.
- **`OpenAI` moves in lockstep with the AI packages.**
  `Microsoft.Extensions.AI.OpenAI` and `Microsoft.Agents.AI.OpenAI` are compiled against one `OpenAI`
  build and bind to its members at runtime, so an `OpenAI` that merely satisfies a declared range can
  still compile cleanly and throw `MissingMethodException`: `ProjectResponsesClient` (from
  `Azure.AI.Projects`, removed in 0.4.3 together with `Microsoft.Agents.AI.Foundry`) did exactly that on
  2.12.0. `Microsoft.Extensions.AI.OpenAI` 10.9.0 also constrains `OpenAI` to `[2.12.0, 2.13.0)`, so
  2.13.0 alone breaks restore with NU1608. Move `OpenAI`, `Microsoft.Extensions.AI.*` and
  `Microsoft.Agents.AI.*` together, to a set built against each other. The 0.5.6 set was OpenAI 2.14.0,
  Extensions.AI 10.10.0 with Extensions.AI.OpenAI 10.10.1, and Agent Framework 1.24.0; the current set is
  OpenAI 2.15.0, Extensions.AI and .OpenAI 11.1.0 (.Evaluation 11.0.1, the version Agent Framework 1.29.0
  asks for and the app ships), Agent Framework 1.29.0 and OllamaSharp 5.5.7, on the 11.x Extensions libraries.
  `Microsoft.Agents.AI.GitHub.Copilot` ends at 1.28.0 (1.29.0 replaced it with `Microsoft.Agents.AI.Copilot` on
  `Microsoft.Copilot.SDK`), so it stays there until that move is decided. OpenAI 2.14.0 must not use Extensions.AI.OpenAI 10.10.0,
  which references an experimental type 2.14.0 renamed; 10.10.1 fixed that binary mismatch.
- **AI SDK updates change privacy and lifetime too.** The maintainer approved the newer stack for 0.5.6.
  OpenAI adds six `X-Stainless-*` headers (client language/version, OS, architecture, runtime name/version)
  to requests, now disclosed in Settings, README and PRIVACY. They go to the request's service, not a
  separate telemetry service. GitHub Copilot SDK session disposal now detaches rather than deletes a
  session; keep explicit bounded best-effort deletion and the client lifetime separate. A fake runtime
  proves the protocol, not the installed tool's behavior or GitHub's retention. Native speech and
  Foundry pins remain unchanged.
- **Copilot SDK 1.0.15 to 1.0.17 are held despite binary compatibility.** They force
  `COPILOT_RUNTIME_PROCESS_FILE_LOGGING=1` for their default runtime mode after copying Scribe's child
  environment, overriding an inherited 0. Their packages do not establish the logs' contents or
  retention, and deleting a session does not prove process-level logs are gone. This was not part
  of the approved header/session-cleanup change. Keep the 1.0.14 that `Microsoft.Agents.AI.GitHub.Copilot` 1.28.0 resolves until
  that new behavior is understood and approved. The newer patches still provide no overall
  detach/StopAsync deadline, so they do not replace the bounded owner.
- **Run `AsrCheck --scenarios` for any NAudio move.** On 3.4.0 every unit test passed and the scenarios failed with
  "Unsupported source encoding", and NAudio was held back for it. The fault was AsrCheck's: `WaveFileReader` had begun
  to return a `WaveFormatExtensible`, which its own conversion then dropped the subformat from. The capture path never
  reads a WAV, so microphones were not affected. When the scenarios fail, find out whose code threw before blaming a package.
  3.4.0 also changed the default of `WdlResamplingSampleProvider` to a 64-tap sinc, which no test noticed: it would have
  changed every sample the recognizer hears. The capture conversion names `WdlResamplerQuality.Linear`, what every release
  used, and a test pins it. The sinc is the better filter on paper, so try it, but with word error rates measured first.
- **The overlay references Windows App SDK component packages, not the metapackage.** A
  self-contained build ships every referenced component's runtime, and the pill needs only WinUI and
  what WinUI depends on, so `Scribe.Overlay.csproj` references `Microsoft.WindowsAppSDK.WinUI`,
  `.Foundation`, `.InteractiveExperiences` and `.Base` at the versions the 2.7.2 metapackage lists.
  Dropping the AI, ML, Search, Widgets and DWriteCore components made the overlay payload about a
  quarter smaller. Move the four together to the set the next metapackage lists. **Adding a Windows
  App SDK feature means adding its component package**, or the feature is missing at runtime while
  the build stays green.
- **The sherpa-onnx packages move together, and one `onnxruntime.dll` serves speech and on-device cleanup.** The
  managed wrapper and both natives come from one release. Speech recognition and Foundry Local's GenAI runtime load the
  same `onnxruntime.dll` in-process, and the build keeps whichever copy has the higher file version: since Foundry Local
  2.x (0.5.2) that is `Microsoft.ML.OnnxRuntime` 1.30.0 from Foundry Local, not the 1.28.2 sherpa-onnx bundles, so a
  Foundry Local bump changes the ONNX Runtime speech runs on, and a sherpa-onnx bump that brings a newer one changes
  cleanup's. Either move needs `tools/Scribe.AsrCheck`, the scenario suite and a Foundry Local cleanup on both
  architectures, and the scenario report read scenario by scenario. sherpa-onnx 2.x was accepted with two known
  differences, which 2.0.4 still has: `B-48k-stereo-float-foreign-right` decodes to empty text (a knife edge of 2.x with ONNX Runtime 1.30.0,
  which the suite only reports, so its exit code does not show it) and `F-long-120s` loses words at one seam (2.0.2's
  VAD flush keeps 32 ms more audio, which moves the chunk cuts); `Directory.Packages.props` has the evidence.
  Foundry Local 2.3.0 and later (2.5.0 is the newest checked) are held too: they no longer bundle CUDA and bring a newer
  ONNX Runtime (see
  `Directory.Packages.props`).
- **`Azure.Core`, not `Azure.Identity`, decides how the credentials behave.** `Azure.Identity`
  type-forwards `AzureCliCredential` and `ClientSecretCredential` to `Azure.Core`, whose version the
  `Azure.ResourceManager` packages lift transitively.
- **OllamaSharp (MIT) moves with the `Microsoft.Extensions.AI` set.** It is the `IChatClient` for Ollama's own API
  (Ollama with a context size chosen, 0.5.3), and the `Microsoft.Extensions.AI` version it depends on has to be satisfied by the set's version (both are in `Directory.Packages.props`).
  After a bump of either, check that `ChatOptions.MaxOutputTokens` still maps to `num_predict`,
  `ReasoningEffort.None` to `think: false`, and the `num_ctx` and `keep_alive` additional properties to the request,
  and that an error answer is still an `HttpRequestException` with a status code; `LocalContextServiceTests` pins the
  wire against a scripted Ollama.

### Cloud cleanup's current response-storage guarantee

The Azure **Responses API defaults to `store=true`**, which retains every cleaned dictation
server-side. `TextCleanupService.WithStoredOutputDisabled` applies the control through
`ChatOptions.RawRepresentationFactory`, and it is chosen **per surface**, by the client that asks
(`IChatClient.GetService`), never by what an upstream factory returned:

- **Responses**, the path for every Microsoft Foundry request (a project URL and an account URL both
  go to the account's `/openai/v1/` inference endpoint), always gets `CreateResponseOptions` with
  `StoredOutputEnabled = false`, even when an upstream factory asked for true.
- **Chat Completions**, the fallback for deployments that reject Responses, never sets `store` and
  never lets it be true. Azure stores a chat completion only when `store` is true
  (<https://learn.microsoft.com/azure/foundry-classic/openai/how-to/stored-completions>), so leaving it
  out is already the non-storing default, and some non-OpenAI deployments reject parameters they do
  not know.
- A client that names neither surface keeps the flag off on whatever options it was given, and an
  object nobody recognizes **fails closed** to Responses options with the flag off.

This is the current request guarantee, not something an optimization may silently drop. A future
disclosed user choice can change storage policy, but until such a choice exists and is selected,
Scribe must keep the behavior it promised. `CleanupStoredOutputWireTests` pins both surfaces from the actual request JSON over a fake
transport; `StoredOutputWireContractTests` pins that the packages do not send `store=false` on their
own, which is what makes those wire tests measure Scribe's control; and the fail-closed tests stay. Do
not relax any of them. The Azure agents carry the control, and so does another AI service reached
through Responses (0.5.3, below): OpenAI's Responses stores what it answers unless told not to, so its
agent is built with the same wrapper (`DisableStoredOutput`, prompt caching left alone), and
`CustomApiStyleTests` pins `store: false` on every request there. Another AI service on Chat Completions
and Foundry Local send no `store` field.

**Another AI service is reached through Chat Completions or Responses** (`AppSettings.AiCleanupCustomApiStyle`, the
"API" box under its address; Chat Completions as the property initializer, so an older document reads as unchanged).
The OpenAI SDK adds the API's path to the address it is given, so an address pasted with `/chat/completions` on it was
sent to `.../chat/completions/chat/completions`: `CustomServiceAddress` takes an address that ends in `/chat/completions`
or `/responses` (any case, a final slash allowed, the query kept) as that API with the path taken off, and that wins over
the box, which then shows it and cannot be changed. Ollama and LM Studio at their own addresses always take Chat
Completions, the API Scribe manages them through (`CustomServiceAddress.Effective`, which the service, the session banner's
`api=`, the remote-activity fingerprint and Save all use; Save stores the API the boxes reach the service with). An address
ending in the older `/completions` is refused, at Save and by the service, with why. There is no fallback between the two
APIs, and a 404 from Responses names both possible causes (a wrong model name, or a service without Responses). An older
build ignores the setting and adds `/chat/completions` to whatever address is saved, so an address that ends in an API's
path does not work there. The macOS port has no such setting; its `PORTING-PLAN.md` row for another AI service may be
stale.

**`store=false` does not cover Microsoft Foundry's prompt cache; `AppSettings.AiCleanupPromptCaching` does.** On (the
property initializer, so every install reads as on) keeps the request Scribe has always sent, and the service's own
caching applies. Off makes the same wrapper (`WithStoredOutputDisabled(options, promptCaching: false)`) add
`prompt_cache_options` `{"mode":"explicit"}` through the options' JSON patch (`PromptCachePolicy.TurnOff`) to every
options object it hands either surface, the fail-closed branches included, with no breakpoint anywhere in the request.
Microsoft documents that mode as "Azure OpenAI uses only explicit breakpoints for cache reads and writes. If the request
contains no explicit breakpoints, it doesn't use prompt caching or incur cache-write charges", for GPT-5.6 and later on
standard deployments (<https://learn.microsoft.com/azure/foundry/openai/how-to/prompt-caching>). The choice is bound
when the agent is built (`CreateAzureResponsesAgent` and `CreateAzureChatCompletionsAgent` take it), so the probe, Test
connection, the Chat Completions fallback, every dictation and every one-off completion of a configuration carry the
same answer; `CleanupOptions.PromptCaching` is a connection field, so a change reconnects, probes again and changes the
`CleanupRecipient`. The same page's FAQ ("Can I disable prompt caching?") says earlier models and PTU-M deployments
"don't support this option; prompt caching remains enabled by default", and that models before GPT-5.6 answer the field
with a 400. A 400 that names the field fails cleanly: the reason says this deployment can't turn caching off
(`PromptCachePolicy.DescribeRejection`), the Chat Completions fallback is not tried for it, cleanup stays unavailable and
Scribe types what it hears. **Never drop the field and send again**: that would be the request with caching on, under a setting that
says off. Custom endpoints, Foundry Local and GitHub Copilot never get the field; their own policy applies, and Settings
says so. `PromptCacheWireTests` pins the wire on both surfaces in both states, and `PromptCacheServiceTests` the probe,
the refusal and the fallback through the production service.

### What cleanup sends (keep the disclosure true)

Settings, `PRIVACY.md` and the README make promises about what AI cleanup sends, and the code has to keep
them. Until this was fixed the AI cleanup page said remote providers get only the terms that matter to a
dictation, while every request carried the whole glossary and the readiness probe carried it too, before
anything was dictated.

- **Every cleanup request carries the glossary of the terms its dictation appears to mention** (0.5.2,
  `CleanupVocabularyMode.Mentioned`, which `DictationController.BuildCleanupOptions` sets for every provider):
  `VocabularyMentions.Select` picks, from every enabled dictionary term and every term of the word packs AI cleanup
  may receive, merged personal first, the ones whose spoken or written words appear in the recognized text, exactly
  or heard slightly differently (sound keys and small slips, see the class), then the usual budget applies: up to
  5,000 terms and 24,000 characters (80 terms under the Local prompt style). Measured on the frozen 25 cases
  (evidence `docs/benchmarks/cleanup-tuning-2026-09-29.json`): the blind judge's score did not drop, the right word pack term reached the output
  in 97% of uses on Gemma 4 E4B against 67% with the whole list (whose first 80 terms under the Local style often
  left out the one a dictation needed), and a cloud request's input fell from about 7,500 to 1,400 tokens. It comes
  from the vocabulary generation the
  dictation was admitted with (`VocabularyGeneration.GlossaryEntries`, `CleanupPrompt.ComposeVocabulary` of the
  personal dictionary and the committed `LibraryVocabulary.AiEntries`), never from a fresh read of the stored
  document (see "The library vocabulary is the committed one" below, and "Library vocabulary admission"). A word
  pack kept from AI cleanup still applies on this PC and never reaches it. A template (a written
  form spanning lines or past 100 characters, judged before trimming) is not vocabulary and stays out,
  by `CleanupPrompt.IsVocabularyReplacement`, the one rule the usage insight's labels follow too
  (`GlossaryVocabularyTests`, which also pins that no shipped term is a template, so the eval harness's
  glossaries are unchanged). `CleanupVocabularyMode.All`, every release before 0.5.2, stays for the harness
  (`--vocabulary all`); change the selector only with the harness's vocabulary accuracy (`p2\vocab_accuracy.py` in
  the benchmark evidence) and judge showing it does not hurt cleanup. **A model on this PC** (Foundry Local, or Ollama or
  LM Studio at its own address, `FitsLocalContext`) gets that glossary fitted into its context instead of the fixed budget, the dictation
  and its answer first (`GlossaryForLocked`, see "Context size and the whole vocabulary on this PC"); with that app's
  **Send your whole vocabulary when it fits** on (`CleanupOptions.SendWholeVocabulary`), the whole vocabulary when it
  fits, otherwise the mentioned terms first and then the leading run of the rest that fits (`CleanupPrompt.FitGlossary`).
  A cloud service, a server elsewhere or any other server on this PC keeps the budgets above whatever the settings say.
- **The readiness probe carries no vocabulary.** `ProbeAgentAsync` builds its own agent from the factory
  the initialization connected, with `BuildProbeSystemPrompt` (the real guardrails and writing style,
  without the glossary), so it still reasons like a cleanup call. Never hand it the serving agent.
  `CleanupProbeVocabularyTests` pins this from the wire for custom endpoints, Foundry Local, Azure
  Responses and the Chat Completions fallback, and through the factory for Copilot.
- **The readying request carries no vocabulary unless the whole vocabulary was chosen, and goes only to a server on
  this PC.** When a recording
  starts, `AdmittedCleanup.Prewarm` sends a server at a loopback address (`LocalAiServer.Serves`) the
  dictation's own instructions and writing style with an empty
  transcript and a one-token limit, through the
  dictation's admission (`CleanupRequestKind.Prewarm`), unless the model answered in the last
  `LocalAiServer.PrewarmAfterIdleSeconds`. They are exactly the start of every dictation's prompt
  (`PromptParts.Build` appends the glossary after them), so the server's cached prefix is the part each dictation
  shares. With that app's whole-vocabulary switch on, it also carries the leading run of the whole vocabulary that
  fits beside a typical dictation (`ContextBudget.ReadyingVocabularyTokens`), which every dictation's request then
  starts with, so the app has read it by the time the dictation arrives; off, no vocabulary at all.
  `CleanupDisclosure.ReadiesALocalServer` and PRIVACY.md say so, and
  `LocalAiServerTests` pins both the wire and that no other destination is readied. Never extend it to a remote
  service. For Ollama or LM Studio at its own address (`LocalAiServer.AppAt`), every recording first asks the app
  whether it holds the model (`LocalServerClient.ReadAsync`), even when it answered moments ago, which is what the
  recording indicator's "Starting local model" means; a model the app still holds at the size the dictation is fitted
  into, and that answered within that time, gets no readying request. `CleanupDisclosure.ManagesALocalApp` and
  PRIVACY.md disclose those requests.
- **The wording lives in Core.** `CleanupDisclosure` holds the AI cleanup page card and the dictionary
  suggestion consent, and `GlossaryHint` builds the dictionary page's count the way dictation builds the
  glossary: the rows in the order the saved dictionary comes back (`ORDER BY pattern`, SQLite's BINARY
  collation, `SqliteBinaryCollation`), the enabled libraries' entries as the page composes them
  (`DictionaryLibraryComposer.ComposeLibraries`, precedence order), which it counts as given and never reorders, then
  the shared `CleanupPrompt.ComposeVocabulary`, `GlossaryTermBudget` and `CountGlossary` (the same selection loop as
  `CleanupPrompt.BuildGlossary`). Dictation takes the committed `LibraryVocabulary.AiEntries` in composition's tiers
  instead, and the old page's count is not an account of them: it composes the page's committed selection (the stored
  projection, see Word packs), which lists only libraries both on and permitted for AI cleanup and withholds a shared
  legacy id when not every library under it is (a built-in and a hand-placed twin with its id, one of them adopted off,
  while `AiEntries` still carries the permitted one), so its word packs, its order and its count can differ from what
  cleanup sends even below either budget; the Word packs page hands the hint the committed AI list (W2-1). Every control
  it reads (the AI switch, provider, prompt style, post-processing switch and the libraries) refreshes it. Both quote
  their limits from the constants that enforce them.
  `CleanupDisclosureTests` fails if a limit moves without the text, if `PRIVACY.md` loses a fact, or if a
  retired claim (that cleanup sends only the transcript, or only the terms that matter to a dictation)
  comes back in `PRIVACY.md`, the README, this file, the privacy review lens, the Foundry,
  service-principal or Store docs, or the window's XAML; the phrases it looks for are listed in
  `No_user_facing_text_claims_cleanup_sends_only_the_transcript_or_only_relevant_terms`.
- **The suggestion consent is bound to its recipient.** The window captures `ITextCleanupService.Recipient`
  before it asks, asks unless both that recipient and the saved-provider snapshot (`_savedAiProvider`,
  which changes only once `SaveBundle` has stored the document) run on this PC (`AiRequestConsent`), and
  hands the recipient to `CompleteAsync`, which refuses under the service's lock, with
  `CompletionOutcome.RecipientChanged`, unless it is still serving exactly that configuration. A Save that
  failed, or one made during the history read, can no longer send the sample somewhere unasked
  (`CleanupRecipientTests`).
- **Cleanup goes only where a save sent it.** A change the window stores outside a Save applies the
  settings as stored (`StoredSettingsReapply`), never the window's editing document, which after a failed
  Save still names the provider that was picked (see "Settings document" below).
- **What a remote service may keep is disclosed with the setting that limits it.** `store=false` does not cover
  Microsoft Foundry's prompt cache, so the card's third paragraph (`CleanupDisclosure.WhatTheServiceMayCache`), the
  setting's name and trade-off (`PromptCachingTitle`, `PromptCachingTradeOff`), `PRIVACY.md` and the README say what the
  cache may keep (derived from the dictation, the instructions and the vocabulary), for how long as Microsoft documents it
  (at least 30 minutes on newer models, up to 24 hours on some), that Scribe cannot clear it, what turning the setting off
  asks for (Microsoft Foundry not to use its prompt cache for new cleanup requests, never that nothing is kept), that it
  works on GPT-5.6 and later models on Standard deployments, and that earlier models and provisioned deployments can't
  turn caching off. Another AI service and GitHub Copilot follow their own policy, and their panels say so. `CleanupDisclosureTests` holds the texts to those facts.
- **Agent Framework's feature-usage token never leaves; its name and version do.** `AsAIAgent` registers User-Agent
  policies (`OpenAIUserAgentPolicies`, unchanged 1.24.0 to 1.29.0) that, on HTTPS requests to `openai.azure.com`,
  `cognitiveservices.azure.com` and `services.ai.azure.com` hosts, append `agent-framework-dotnet/<version>` and a
  `(feat=v1.<hex>)` bitmask of the framework features the process used, usage telemetry per the framework's ADR 0033. Its
  only switch is the process-wide `AGENT_FRAMEWORK_FEATURE_MASK_DISABLED`, read once and inherited by every child, so
  `FeatureUsageTokenHandler`, in front of the hand-off in `VocabularyHandOffHandler.CreateTransport`, removes the token
  with the framework's own `FeatureUsage.ApplyToUserAgent(ua, includeFeatureToken: false)`. The rest of the User-Agent
  (OpenAI client, .NET and Windows versions, `MEAI/<version>`, Agent Framework's name and version) is disclosed in
  `AiClientRequestMetadata`; `FeatureUsageTokenWireTests` reads it on the wire and pins that the packages add the token
  on their own.
- **Foundry Local's optional telemetry is off, and its startup event is disclosed.** The first `Configuration`
  (`CreateFoundryConfiguration`) sets `DisableNonessentialTelemetry`. Foundry Local 2.1.0's native core then still uploads
  one ProcessInfo event per process to Microsoft (sdk_v2/cpp/src/telemetry at tag v2.1.0): app name, version and exe name,
  Foundry Local's version, OS, architecture, CPU count, memory, VM/container/emulator, a per-session GUID, and the 1DS
  SDK's common context: device maker and model, and as device id the first network adapter's GUID, which 2.1.0 replaces
  with its hashed id only while full telemetry is on (2.2.1 always hashes it). `CleanupDisclosure.FoundryLocalStartupEvent`,
  `PRIVACY.md` and the README say so, and `FoundryLocalTelemetryTests` fails on any other Foundry Local version until
  someone rereads that source.
- If you change what a request carries (a new field, a relevance filter, a new provider), change
  `CleanupDisclosure`, `PRIVACY.md` and the tests in the same change, and note that the matching macOS
  disclosure may be stale.

### GitHub Copilot provider (the parent environment is never touched)

- **The model travels in `SessionConfig.Model`**, and Scribe runs the session itself (`GitHubCopilotCleanupAgent`, built
  by `GitHubCopilotAgentFactory`) rather than through Agent Framework's `GitHubCopilotAgent`, whose run creates the
  session and sends to it with no step in between: Scribe hands the session's creation and its send over separately
  through the library vocabulary's admission point. The configuration is what Agent Framework built (instructions as an
  appended system message, no tools, no permission handler, streaming on, and file hooks off, so no script in a
  repository's `.github/hooks` runs), so nothing in the Copilot runtime's
  coding-agent toolset is approved. A blank model stays null and leaves the choice to the CLI. The agent never owns the
  client: the client is released with the service. `GitHubCopilotCleanupAgentTests` pins wire and answer parity with
  Agent Framework's agent against a loopback fake runtime.
- **Session disposal is not disk deletion.** The SDK's detach preserves local state. Every run assigns
  a fresh id before creation and attempts detach then `DeleteSessionAsync`, after success, failure
  or cancellation, each bounded to two seconds. Failure logs carry shapes and do not replace the
  answer or admission refusal. The shared client has its own lazy `GitHubCopilotClientLifetime`
  owner, never an agent's owner: close admission, drain, graceful stop, force fallback and final
  disposal. The drain and each later step wait at most two seconds. Pending tasks are observed;
  those eight seconds bound Scribe's wait, not runtime exit
  or data erasure. Initialization cancellation and failed/rejected startup release that owner too.
  Start, create, send, detach and delete all pass through the owner: SDK deletion can reconnect a
  stopped client, so a late cleanup or queued old agent must not touch it after admission closes.
  A drain that does not finish leaves its client for process exit rather than stopping beneath
  reconnect-capable work. Model listing uses the same bounded owner.
  `GitHubCopilotSessionLifetimeTests` and `GitHubCopilotClientLifetimeTests` pin the protocol and bounds.
  `DelegatingAIAgent` cannot replace this agent: the official Copilot agent creates and sends inside
  its Run, while its framework CreateSession only allocates metadata, so a decorator has no
  checkpoint between the two SDK requests.
- **The runtime's child process gets its own environment.** `GitHubCopilotCli.BuildRuntimeEnvironment`
  copies this process's environment, minus `GITHUB_COPILOT_MODEL`, plus the selected model when there
  is one, into `CopilotClientOptions.Environment`, which replaces the child's environment wholesale. The
  parent process is never mutated; the old approach set and restored a process-wide variable around
  startup, which a concurrent reader could observe and a cancelled startup skipped restoring.
- On any bump of `GitHub.Copilot.SDK` or `Microsoft.Agents.AI.GitHub.Copilot`, re-check in their source that a non-null
  `Environment` still replaces the child environment, that `SessionConfig.Model` is still forwarded to the
  create-session request, and that the session events `GitHubCopilotCleanupAgent` maps still carry the answer (the
  parity test compares against Agent Framework's agent, so run it after the bump). Production no longer calls into
  `Microsoft.Agents.AI.GitHub.Copilot`; it stays referenced because `GitHub.Copilot.SDK` arrives through it.

## Commands (run these, including the flags)

```powershell
# One-time: download ASR + VAD models (about 1.2 GB) into src/Scribe.App/models (gitignored)
pwsh ./scripts/Download-Models.ps1

# Build the whole solution (9 projects: Core, App, Overlay, the tests and their log-append child, and four tools)
dotnet build Scribe.slnx -c Debug

# Run the app (Scribe appears in the system tray)
dotnet run --project src/Scribe.App

# Jump straight to the settings window (handy while iterating on UI)
dotnet run --project src/Scribe.App -- --settings

# Run the unit tests (must stay green; about 11,360 with the filter below as of January 2027).
# Win32ClipboardTests and HotkeyServiceTests.Start_ need an interactive desktop; on a locked or remote
# session add --filter "FullyQualifiedName!~Win32ClipboardTests&FullyQualifiedName!~HotkeyServiceTests.Start_".
# The speech tests load the real sherpa-onnx and Silero engines when models are found (SCRIBE_MODELS_DIR,
# or src/Scribe.App/models found from the test output); without models they pass vacuously. CI sets
# SCRIBE_MODELS_DIR, so they run there.
# The Start_ tests that inject mouse clicks and keys into the real hooks (HotkeyServiceMouseTests.cs) run only on CI
# (GITHUB_ACTIONS) or with SCRIBE_INPUT_INJECTION_TESTS=1, and then require the input desktop: injected input lands
# under the pointer, so never opt in on a desktop someone is using. Elsewhere they return at once.
dotnet test tests/Scribe.Core.Tests/Scribe.Core.Tests.csproj

# Build the overlay alone. WinUI has no AnyCPU story, so Platform is REQUIRED and must match
# the architecture you intend to ship (x64 or ARM64).
dotnet build src/Scribe.Overlay/Scribe.Overlay.csproj -c Debug -p:Platform=x64
dotnet build src/Scribe.Overlay/Scribe.Overlay.csproj -c Debug -p:Platform=ARM64

# Cross-build the whole app for the other architecture from either machine
dotnet publish src/Scribe.App/Scribe.App.csproj -c Release -r win-arm64 --self-contained true

# Prove the NATIVE speech engine actually decodes on this machine, through the production service.
# Generates real speech with the Windows TTS engine, then runs it through TranscriptionService.
pwsh ./scripts/New-SpeechFixtures.ps1
dotnet run --project tools/Scribe.AsrCheck

# Characterise the recogniser rather than just smoke-test it. See "What the recogniser is not".
dotnet run --project tools/Scribe.AsrCheck -- --long-audio    # duration sweep, 5 s to 90 s
dotnet run --project tools/Scribe.AsrCheck -- --channel-mix   # what the multi-channel downmix costs
dotnet run --project tools/Scribe.AsrCheck -- --degraded      # SNR and reverb against duration
dotnet run --project tools/Scribe.AsrCheck -- --threads 1,2,4,6,8,0   # decode time per thread count (0 = auto)

# The WAV scenario suite: device formats, levels, noise, long dictations and their chunk seams,
# silence auto-stop, post-processing, engine lifecycle races and history storage, through the
# production code paths. Exits non-zero on any failed check. --quick is the CI subset.
dotnet run --project tools/Scribe.AsrCheck -c Release -- --scenarios [--quick] [--report <file.json>]
# Regenerates the scenario WAVs and scenario-fixtures.json locally (commit both); CI never runs it.
pwsh ./scripts/New-ScenarioFixtures.ps1

# BenchmarkDotNet hot paths (Release is required; run from inside the repository, and pass
# --artifacts <folder> to put the output elsewhere). BenchmarkDotNet raises every benchmark process to
# High priority, so these are not Normal-priority measurements, and this job leaves the machine's power
# plan alone (DontEnforcePowerPlan). The default is the quick ShortRun job, for a first look: its error
# bars can be wider than the difference being measured, so any number you quote comes from a run with
# --scribe-default-job (BenchmarkDotNet's default job), with Mean, Error, StdDev and Allocated. --soak
# repeats real capture, post-processing and history writes at the priority it was started with.
dotnet run -c Release --project tools/Scribe.Benchmarks
dotnet run -c Release --project tools/Scribe.Benchmarks -- --scribe-default-job --filter *TextInjection*
dotnet run -c Release --project tools/Scribe.Benchmarks -- --soak
# Cold starts, which BenchmarkDotNet cannot show: fresh child processes build the host App.StartAsync builds (Core
# services, telemetry, a temp data folder, never yours) and make the banner's first settings load. warmup
# (DataLayerWarmUp), trace (LightTraceBridge) or integrity (OverlappedIntegrityCheck, with --mb of recordings).
dotnet run -c Release --project tools/Scribe.Benchmarks -- --startup-probe warmup --runs 15 [--affinity 2]

# Offline AI-cleanup quality eval (no network, no judge model)
dotnet run --project tools/Scribe.Evals
dotnet run --project tools/Scribe.Evals -- --models qwen3-1.7b,phi-3.5-mini

# Local model benchmark (docs/local-model-benchmark.md): the frozen 25 dictations through the real cleanup service,
# on Ollama, LM Studio, TensorSharp or Foundry Local (runtime prefix ollama:, lmstudio:, tensorsharp:, foundry:, or openai:<url>|<model>), then a
# blind grade through the GitHub Copilot command-line tool (default judge claude-opus-5.5) with cloud answers as anchors.
# Set SCRIBE_DATA_DIR to a scratch folder first, as for any dev instance.
dotnet run -c Release --project tools/Scribe.Evals -- --benchmark --no-cloud --runs 3 --no-judge --local-models "ollama:gemma4:e2b,lmstudio:google/gemma-4-e2b,foundry:qwen2.5-1.5b" --cases-from docs/benchmarks/gpt6-astra-2026-09-04.json --glossary-libraries default --out <dir>
dotnet run -c Release --project tools/Scribe.Evals -- --blind-judge --judge-results <dir>/results.json --judge-anchors docs/benchmarks/gpt6-astra-2026-09-04.json:gpt-5.6-terra@1 --out <judge dir>
# After changing TextCleanupService.TrySanitize: apply it to recorded answers (writes <dir>-resanitized, lists every change)
dotnet run -c Release --project tools/Scribe.Evals -- --resanitize <dir>/results.json
# A shipping-policy local check must name 0: the harness otherwise overrides the cleanup deadline with 180 seconds.
# --admitted uses production vocabulary admission without changing context or whole-vocabulary choices.
dotnet run -c Release --project tools\Scribe.Evals -- --benchmark --no-cloud --runs 3 --no-judge --no-wav --local-models "ollama:deepseek-r1,ollama:VicRodger27/Writex:4b,ollama:gemma4:12b" --cases-from docs\benchmarks\gpt6-astra-2026-09-04.json --glossary-libraries default --vocabulary mentioned --admitted --context-size 32768 --clean-timeout 0 --out <dir>
# Auxiliary prompt evals (UsageInsight + AiDictionarySuggester, deterministic checks)
dotnet run --project tools/Scribe.Evals -- --suite auxiliary

# Build the Velopack installer locally (version comes from Directory.Build.props)
./build/pack.ps1                        # x64 only (default)
./build/pack.ps1 -Architecture arm64    # Arm64 only
./build/pack.ps1 -Architecture all      # both, one channel each

# Build the Microsoft Store package (MSIX, needs the Windows SDK; never build an MSI).
# Defaults to -Architecture all, which emits a single .msixbundle covering both.
./build/pack-msix.ps1
```

**Always run `dotnet build Scribe.slnx -c Debug` and the tests before declaring work done.**
Target 0 warnings / 0 errors; warnings are treated seriously.

### A green build proves very little here

Three separate defects in one release compiled warning-clean and only appeared at runtime: a
`MissingMethodException` from a package version conflict, a probe token limit Azure rejects, and a
theme watcher that threw and silently forced the wrong theme. For anything touching a provider SDK,
a settings window, or startup:

1. **Run the app and read the log** at `%LOCALAPPDATA%\ScribeData\logs\scribe-<date>.log`. A XAML
   parse error, a runtime binding failure, and a swallowed exception are all invisible to the
   compiler.
2. **Verifying a string is present in a shipped DLL requires decoding UTF-16 at BOTH byte
   alignments** (offset 0 and 1). A single-alignment scan misses roughly half of .NET's metadata
   strings and will tell you a fix is missing when it is right there.
3. **Arm64 cannot be validated on an x64 box.** Cross-build and assert payload purity locally, then
   let the `windows-11-arm` CI runner exercise it on real hardware. Opening a PR is the cheapest way
   to get that.

### Performance flags (switched-off changes)

A performance change that could alter behaviour ships off, behind a `Scribe.Core.Diagnostics.PerfFlags` name, and is
turned on per process with the `SCRIBE_PERF_FLAGS` environment variable (names separated by commas, semicolons or
spaces, any case), read once at startup and registered in `AddScribeCore`. Off is the old path, so an install without
the variable runs what the previous release ran; a default flips only in a later release, on field evidence. A change
the maintainer approved as the new default ships on instead, and its flag, named for the old behaviour, brings the old
path back for one release, for comparison; remove the name, and the old path with it, after that release (none is left:
the last three went after 0.6.0). Add the name to `PerfFlags`' known list and a constant, take `PerfFlags` from the container, and test both paths. A
name lands with the code that reads it and goes with it: `PerfFlagsTests` fails for a known name that nothing in `src` reads.
The app reads the flags once, at the top of `StartAsync`, because the log writer and the data layer's warm-up start
before the host exists, and hands the container that same instance in place of `AddScribeCore`'s registration, so every
reader in the process sees one answer. The session
banner's `perf:` line lists the names that are on and counts unknown ones, never echoing the value. A change proven
equivalent exhaustively (or by a fuzz corpus with the old code deciding every result) needs no flag; name that test.

```powershell
$env:SCRIBE_PERF_FLAGS = "FlagOne,FlagTwo"; $env:SCRIBE_DATA_DIR = "C:\scratch\data"; dotnet run --project src/Scribe.App
```

The input experiments use that same snapshot, never per-call environment reads:

- `InputTimings` measures each native send, retry sleep and inter-batch settle separately. The child span starts inside
  the fresh STA worker; the numeric completion line also reports caller and worker time. Clipboard acquisition retries
  and other preflight work stay in `OtherWorkerMs`, not native-send time. Attempt counts include cleanup sends and count
  repeated requests separately from accepted events. No text, key values or clipboard content is recorded.
- `HookRecoveryObservations` records only the current registration's removal outcome after the existing bounded join:
  `PresentAtRemoval`, `InvalidOrAbsent`, `OtherFailure` or `Incomplete`. The observation belongs to that installation,
  and a late teardown cannot revise an already reported incomplete result. A GC-pause interval is context, not a cause.
  No measurement, logging or allocation is added to either hook callback.
- `ServiceLocalHookProbe` gives independent services separate watchdog identities, created before hooks exist. The
  ordinary dictation and repair marker is unchanged; current and retired registrations of a service share its probe.
  With it on, the probe passes another Scribe service's hook and stops only at its own service's registration. If a
  remote client is between those services, the probe can reach it until its owning service moves ahead of that client.
  Off retains the legacy shared probe, including its known interference between two legacy services. Mixed-mode models
  and callback allocation tests must stay green; this does not authorize launching a second app or hook on a used desktop.
- `HookPriorityAboveNormal` requests AboveNormal only for the hook thread before it starts. Off leaves Windows' default,
  and a refused change is logged by shape. The injector, consumer and process priorities are unchanged.
- `DeduplicateOverlayMeter` runs only after the existing helper-health and lifetime decisions. It resets on a recording,
  state/preview write, writer or helper replacement. An equal level becomes due again after 250 ms and is written on the
  next meter delivery opportunity, so a broken silent pipe is not hidden indefinitely. `PillLevelMeter` is unchanged.
- `SnapshotInjectionLayout` reads the foreground layout once for an insertion's four mapped keys, never across insertions.
  IN1's one independently owned buffer per insertion and IN2's bounded clipboard copies remain the baseline.
- `PreciseLocalTypingSettle` uses a private per-insertion timer for local inter-batch waits only. Remote, retry and
  clipboard waits still use the old Sleep path. Creation or waiting failure logs a shape and falls back for that insertion.
  Timer disposal cannot fail an already delivered insertion. Neither a precise timer nor a successful SendInput count is
  proof that the target consumed the text.

The fresh STA thread per insertion stays required. The retired `ExactInputArray` and `ReuseInjectionWorker` names are
not registered: IN1 already supplies the buffer optimization, and worker reuse was dropped. A stale environment value
containing either name is counted as unknown and enables neither experiment.

InjectionLab's `--strict-validation` is a tool option, not a product flag. It keeps terminal newlines, checks the typed
Enter modifiers, and reports producer return and observed target consumption separately. Its `--target-process` option
simulates a pacing choice, not that target's implementation. Build this tool during headless work, never run it on a
desktop in use. The strict classifier tests have no window or clipboard; real-target validation remains a separate gate.

The language and matching flags (0.5.1), each off by default, the old path kept beside it and tested against it:

- `MatcherPrefilter`: the dictionary pass skips a rule whose ASCII spoken form an ordinal ignore-case search does not find
  in the text, without running its regex. That is sound only in a text without the characters the regex engine equates
  with ASCII that `OrdinalIgnoreCase` does not (U+212A KELVIN SIGN on .NET 10): `OrdinalPrefilter` reads that set from
  the engine at run time, never from a list, `OrdinalPrefilterTests` fails if a runtime changes it, and a text holding one
  runs every regex. The regex still decides every match (`MatcherFlagEquivalenceTests`, and every matcher suite runs under
  both settings).
- `SparseUsageAggregation` and `UsageTermIndex`, independent of each other: the Usage page's counting. The first reaches
  a dictation's terms through a form-to-term index instead of looking every form of every known term up in every
  dictation; the second runs an ASCII phrase's regex only on the dictations where the same search finds the phrase, and
  builds it only when it first has to run (the phrase regexes use the matcher's options for that reason).
  `UsageEquivalenceCorpus` runs the old path against all four combinations.

An output oracle passes with a skip gone as well as with it, so each of these flags also has a test of the work it saves,
counted through a test seam on the route production takes and worked out by hand: the rule regexes each pass of the
post-processor runs (`TextPostProcessor.RegexRuns`, `The_post_processor_runs_only_the_rule_regexes_the_prefilter_cannot_rule_out`),
and the form lookups, owners reached and phrase regexes run by one Usage page load, `UsageReport.Build` with the flags,
observed through `UsageAnalyzer.ObserveWork` (an AsyncLocal, so tests running in parallel never see each other's counts;
`The_usage_page_s_report_does_the_counting_work_its_flags_choose`). Switching an optimization off in the code, or dropping
the flags on the way to it, fails a work test. The seams run on the shipping path whatever the flags and are not free: in
the dictionary pass, no added per-call allocation in the measured workloads; one increment per rule run and one interlocked
add per call. In the usage counts, no allocation with the flags off; each page load does one add per known term, one check
per phrase, one increment per phrase regex run, one add per dictation or owner list, and one AsyncLocal read.

`CompactLocalGlossary` is an off-by-default local-model experiment. With a recognized local model and its
whole-vocabulary switch on, it groups selected glossary lines by the exact normalized written spelling
(`StringComparer.Ordinal`), retaining every normalized spoken form and keeping different written casing separate.
It compacts only after the existing selection, so terms, precedence, permission admission and context fitting stay
unchanged. The whole compact rendering is cached by its vocabulary content, never a
generation number. No saved setting or `num_ctx`/`keep_alive` field changes, and unrecognized and remote servers keep
their original glossary. `LocalGlossaryCompactionTests` pins both flag states, both Ollama routes, exact mappings,
preparation bounds and Never. The 25-case paired local comparison found repeatable instruction/vocabulary losses,
including LLM-as-judge and Qwen4-30B, so this representation stays opt-in. A prompt
that fits a 131,072-token context can still take longer than preparation allows to read; compacting it does not
reduce the native runtime's allocation for that context or cure a crashed model loader.

The preparation budget is independent of that experiment. From 0.5.7, the readying request with whole vocabulary
selected carries only a leading run up to `ContextBudget.MaxPreparationVocabularyTokens` (4,096 estimated tokens,
header included), in the original format by default. Actual dictations keep the same selected vocabulary and
original request text. The maintainer approved this default after the quality gate rejected compact formatting.
It does not change context allocation or retention. `BoundedLocalPreparationTests` checks both routes, exact actual
glossary text, prefix bounds and Never.

`KeepIdleCleanupConnections` (off by default) keeps a remote cleanup's connection between dictations. Every OpenAI
client shares one transport (`VocabularyHandOffHandler.SharedTransportFor`) over `HttpClientHandler`, whose pool closes a
connection idle for .NET's default of one minute, so a dictation after a pause paid a new connection and TLS handshake:
in 670 Microsoft Foundry cleanups (October 26 to November 1, 2026, the attempt line), the median request took 1,258 ms
within 60 s of the previous one and about 1,600 ms at 60 to 120 s, with the same cached tokens. With the flag the
transport sends through a `SocketsHttpHandler` (what `HttpClientHandler` runs on, every other setting the same, redirects
still refused) with `PooledConnectionIdleTimeout` 5 minutes and `PooledConnectionLifetime` 15 minutes
(`KeptIdleTimeout`, `KeptConnectionLifetime`); the old handler has no lifetime bound. The hand-off stays just in front of
the network, nothing is added to or removed from any request, `store=false` and the prompt cache options are untouched,
and no request is sent to keep a connection open (a readying request never goes to a remote service). Measured against a
Microsoft Foundry resource on November 1, 2026: its front end closes an idle connection itself after about 130 s, HTTP/1.1
and HTTP/2 alike, with a FIN the pool sees (the next request opens a new connection, about 300 ms slower, and fails
nothing), and a reused connection answered an unauthenticated request in about 80 ms against 340 to 430 ms on a new one.
So there the flag helps only a dictation 60 to about 130 s after the previous one (about one in six of those 670); past
that the front end has closed the connection, and past about 30 minutes the prompt cache has expired too. It applies to
every client of the shared transport (Foundry Local's loopback client and another AI service as well); Ollama's own API
keeps its own handler. `CleanupConnectionPoolTests` pins both flag states: the handler and its settings, the service's
choice, and, over a loopback server, the hand-off in front, no redirect followed and one connection reused. To judge it,
bucket the single-request attempt lines by the time since the previous attempt ended (the line's time less its request
time, against the previous line's time) and compare the 60 to 130 s bucket's median with and without the flag; with
`CleanupPhaseTelemetry` on as well, its `headers N ms` holds the connection setup.

The changes proven by an oracle need no flag: the phrase regexes built without `Compiled`
(`UsageAnalyzerTests.Cheap_path_matches_legacy_terms_for_seeded_histories`,
`UsageReportTests.Cheap_path_preserves_snapshot_and_scope`), the dictionary cleanup counting an ASCII term the same search
does not find as 0 without building its regex (`DictionaryUsageAnalyzerTests.Term_counts_match_legacy_regex_for_seeded_corpora`),
the letter-digit shape's one digit where it had a run
(`DictionarySuggestionMinerSpanTests.Every_token_of_up_to_six_characters_is_judged_as_the_previous_pattern_judged_it`), the
case relations' staged buckets (`SpokenFormFoldTests.Case_relations_equal_the_reference_builder_for_every_code_unit`), the
adoption plan folding the shipped values only when a custom library needs its upgrade markers
(`LibraryAdoptionLazyShippedTests.Lazy_and_eager_plans_match_for_seeded_catalogs_and_all_reasons`), `Regex.Count`
(`Word_count_matches_legacy_regex_for_seeded_unicode`, `Evidence_count_matches_legacy_regex_for_seeded_unicode`), and two
of the memory work's word pack changes: the kept previews, each read against a fresh composition of its inputs over seeded
draft sequences (`LibraryPreviewMemoOracleTests.Every_kept_preview_reads_as_a_fresh_composition_of_its_inputs_over_seeded_draft_sequences`),
and the status index's first holder inline, every status held to 0.5.0's composition, copied
(`LibraryCompositionStatusOracleTests.Every_status_and_answer_is_what_10c9a0b_s_composition_gives_for_seeded_catalogs`).

## Project structure

```
Scribe.slnx                         solution (Core, App, Overlay, tests and the log-append child, 4 tools)
  src/Scribe.Core/                  services + domain (UNIT-TESTABLE, no UI)
    Audio/ Vad/ Transcription/      capture → 16 kHz mono (pooled capture buffer and conversion scratch, bounded reads),
                                    Silero VAD, Parakeet ASR
                                    (TranscriptionChunker plans long-capture seams)
    PostProcessing/ Cleanup/        dictionary + snippets; optional AI cleanup (Agent Framework), Foundry
                                    Local storage policy and janitor; the admission point every outbound
                                    request is handed over through (VocabularyHandOff, GitHubCopilotCleanupAgent)
    Vocabulary/                     VocabularyPublisher (one builder, every generation off the dispatcher),
                                    VocabularyGeneration, DictationPostProcessor, VocabularyRefresh, and the
                                    Settings save's draft (StoredChangeAcknowledgement, DraftSnapshot)
    Libraries/                      LibraryOrdering (the Libraries list's A to Z order), LibraryPrecedence
                                    (which library wins a spoken form: frozen built-in ids, then file names),
                                    LibraryTermKey (one key per spoken form), LibraryMetadata (names 0.4.3 reads
                                    back), the library model's shared types (the committed LibraryCatalog, the
                                    editor's LibraryDraft, LibraryChangeSet, the save payload, LibraryVocabulary),
                                    and the parts behind them: the CSV codec and lint (LibraryCsvCodec), the
                                    built-in overlay and its edits documents (BuiltInLibraryOverlay), composition
                                    and policy (LibraryComposition, AiVocabularyPolicy, LibraryComposer,
                                    LibraryDecisions), and storage (LibraryJournal, LibraryInstaller, the custom
                                    and Recently deleted stores, the janitor and LibraryRecoveryRetry); see Word packs
    Lifecycle/                      DictationLifecycle (phase, epoch, admission, timers, shutdown order),
                                    ClosableTimer, IdleModelRelease, InFlightWork, StagedTeardown,
                                    PresentationRelay, UiThreadDispatch, RecordingCapture,
                                    CaptureTriggerBinding
    Overlay/                        OverlayHelperLifetime (every overlay helper lifetime decision: keep, trim,
                                    suspend, relaunch), OverlayWarmup (when the shell warms the helper, and
                                    when it keeps it resident),
                                    OverlayPreviewGate, PillOutcome (what a finished dictation shows on the
                                    pill), PillTiming, OverlayPipeProtocol (every pipe verb and line),
                                    PillGeometry and PillTextScale (the pill's text-scaled size and place, and
                                    when a new text scale applies), PillLevelMeter and PillLevelBars (the
                                    listening bars' level and heights); the overlay compiles PillGeometry,
                                    PillTextScale and PillLevelBars itself
    Appearance/                     AccentContrastPlanner, AccentForegroundChooser, ContrastShade, WcagContrast,
                                    SrgbColor: the foreground on every accent and palette fill, and the lightness
                                    of accent text, links and switch tracks (see Accent contrast); AccentResolver
                                    (which accent to apply); ScribeBrand (every brand colour); PillPalette,
                                    the recording pill's colours over ScribeBrand
    Settings/                       pure builders extracted from the UI: DictionaryEntryBuilder,
                                    SnippetBuilder, ProfileBuilder, DictionaryImportMerger (tested), and
                                    SettingsWriteLane (the tray's ordered settings writes), ExternalSwitchSync;
                                    the word pack editor's deciders (LibraryWorkspace, LibraryEditor,
                                    LibraryImportPlanner, LibraryNaming, LibraryLayoutPlanner, SettingsCloseGuard,
                                    LibrarySearch, LibraryTermSort)
    Diagnostics/                    DictationStats (P50/P95 latency + RTF percentiles), the background log
                                    writer, TraceTagPolicy, HistoricalLogRedaction, FailureShape
    TextInjection/ Hotkeys/         Unicode/clipboard injection (ClipboardBorrower; DictationInsertion adds the
                                    space after a dictation; RemoteClientProcesses, TypingPace and KeyScanCodes for
                                    Remote Desktop and virtual machine targets); push-to-talk hotkeys
                                    (HotkeyEngine, HotkeyCommandRouter, KeyboardHookPrecedence; KeyNames and
                                    HotkeyText name the keys)
    Persistence/                    SQLite store, HistoryWriter + OrderedHistoryRepository, StorageMaintenance
    Security/ Infrastructure/ Models/ DependencyInjection/
  src/Scribe.App/                   WPF tray shell: bootstrap + DI, thin adapters over Core
    Settings/                       the nav-rail settings window (adapters call Core builders)
    Onboarding/                     WelcomeWindow (one-time first-run intro)
    Tray/ History/ Overlay/         tray menu + quick actions; history data/UI; OverlayProcessClient
    Infrastructure/                 FileLoggerProvider (shared daily log; see Logging mandate),
                                    AccentContrastResources (writes the accent colours), ButtonLabelContrast
    models/                         downloaded ASR/VAD models (gitignored)
  src/Scribe.Overlay/               standalone WinUI 3 transparent pill (Scribe.Overlay.exe)
    OverlayWindow.xaml(.cs)         the pill's visuals (its 264 x 110 DIP layout in a Viewbox), states, motion
    App.xaml                        the pill's theme brushes (Default, Light, HighContrast)
    Ipc/ Logging/ Interop/          named-pipe server, OverlayLog (same log file), Win32 interop
  tests/Scribe.Core.Tests/          xUnit tests for Core (Concurrency/ holds the lifecycle race harness;
                                    Libraries/Integration/ the word pack parts together, over real files)
  tests/Scribe.LogAppendChild/      headless child writer for AppendOnlyLogTests: two of them append to one daily
                                    log at once, through DailyLogFile and the overlay's OverlayLog
  tests/fixtures/speech/            TTS fixtures + scenario phrases (fixtures.json, scenario-fixtures.json)
  tests/fixtures/libraries/         built-in-precedence.json (the frozen built-in order, which the macOS port
                                    will read in stream M1), term-keys.json (the library term key's answers, for
                                    the same port), slugs.json (the id rule), csv/ and edits/ (the CSV and edits
                                    document formats) and composition-golden.txt (what the libraries decide,
                                    captured from 0.4.3)
  tools/Scribe.Evals/               offline cleanup eval harness + the golden benchmark
    Benchmark/                      6-case golden suite -> docs/model-leaderboard.md (52 models)
  tools/Scribe.AsrCheck/            decodes real speech through the NATIVE engine (see below); ThreadSweep
    Scenarios/                      the WAV scenario suite (--scenarios), production code reached by reflection
  tools/Scribe.Benchmarks/          BenchmarkDotNet hot paths (capture, cleanup, post-processing, logging)
                                    plus the --soak harness
  tools/Scribe.InjectionLab/        times each injection path into a real focused Win32 control
  scripts/Download-Models.ps1       fetches ASR + VAD models
  scripts/New-ScenarioFixtures.ps1  regenerates the scenario WAVs (local only)
  scripts/New-TrayIcons.ps1         generates the tray state icons from ScribeBrand (commit its output)
  scripts/New-WelcomeMark.ps1       makes the Welcome window's brand mark without its bars
  scripts/Velopack-Cli.ps1          keeps vpk at the Velopack package version (used by pack.ps1)
  build/pack.ps1                    Velopack installer + GitHub-release publisher
  build/pack-msix.ps1               Microsoft Store MSIX package (Store path; no MSI is built)
  Directory.Build.props             single source of version truth (<VersionPrefix>)
  Directory.Packages.props          central NuGet version management; add versions HERE
```

**Architectural rule:** most logic lives in **Scribe.Core** so it is testable without a UI.
New behavior lands in Core *with a test*; `Scribe.App` is a thin shell that binds it to the UI.
Settings-page validation/build logic belongs in `Scribe.Core/Settings/` (pure, tested); the
WPF row types are thin adapters that map to/from those Core inputs. Do not let logic drift
back into the code-behind; that is a recurring smell.

## Code style

- Honor `.editorconfig`. Keep the build warning‑clean.
- **Comment the *why*, not the *what*.** Only annotate genuinely non‑obvious decisions.
- **No em dashes or en dashes anywhere in the repo**, including code comments: rewrite with
  commas, colons, periods, or "to" for ranges. Ordinary ASCII hyphens are fine. Enforced in three
  layers, because a prompt instruction alone is advisory and models ignore it:
    1. Source prose and UI strings are dash-free (swept as of 0.3.5; the only deliberate exceptions
     are `Win32ClipboardTests` and `Scribe.InjectionLab`, which round-trip an em dash on purpose to
     prove Unicode survives the clipboard and injection paths).
    2. `CleanupPrompt.DefaultWritingStyle` / `DefaultFrontierPrompt` contain no dashes themselves.
     This matters more than it looks: the prompt is *shown to the model on every dictation*, so
     dashes in it were teaching the model to imitate the style straight into the user's text.
    3. `Scribe.Core/Cleanup/DashNormalizer` deterministically rewrites U+2014/U+2013 out of model
     output in `TextCleanupService.TrySanitize` and `CompleteAsync`. This is the only actual
     guarantee. It runs **after** the ramble/refusal guards (they compare the model's answer to the
     raw transcript, so mutating first could flip a borderline detection) and **only** on model
     output, never on dictionary entries or snippet templates, which are user-authored.
- Add NuGet versions to `Directory.Packages.props` (central management is on). Prefer
  current **stable** releases; justify any prerelease in the PR.
- **Prefer `[GeneratedRegex]` over `RegexOptions.Compiled` for a static pattern.** It is generated at
  build time, so no dictation pays a compile and first match at runtime, and a pattern without a culture
  name matches in the invariant culture, which is what fixed the AI cleanup guards' case-insensitive
  matching under Turkish and Azeri. A pattern built at runtime from user data (such as one per phrase)
  cannot be generated, and is built without `Compiled` when it is made again on every load (the Usage
  page's phrase regexes: emitting and jitting a thousand per load cost more than it saved). Count matches with
  `Regex.Count`, never `Matches(...).Count`. `src\.editorconfig` makes both rules (SYSLIB1045, CA1875) warnings for
  product code only; tests and tools keep the defaults (`AnalyzerPolicyTests`).
- **Tests never call `SqliteConnection.ClearAllPools()`.** xUnit runs test classes in parallel, and the
  process-wide clear can dispose a pooled connection another class is using. To release a database file
  before moving, damaging, copying or deleting it, call `DatabasePools.Release(new AppPaths(root))` (or
  `TempDatabaseFolder.ReleasePooledConnections()`) from `StorageTestSupport`, which clears only the pool
  keyed by `ScribeDatabase.BuildFileConnectionString` for that file.
- **Never put a lone surrogate in a theory's string row:** xUnit hands rows through UTF-8 and the test receives U+FFFD.
  Build such strings in the test body, or pass an index into a table.
- **An exact allocation count can fail while dynamic PGO's instrumented tier runs;** warm across tier-up, and assert a
  bound or `AllocationMeasurement.AssertZero` on a difference.
- **Every string a person reads uses the Settings glossary's words.** `GlossarySourceTests` reads every
  C# string literal in `src` (regular, verbatim, interpolated and raw, with interpolation holes dropped as
  code) and every XAML text attribute and element text. It fails on a word the glossary retires: hotkey
  or chord for a shortcut, pill or overlay for the recording indicator, library for a word pack,
  provider for where AI cleanup runs, post-processing, transcribing, polish, endpoint URL, on-device, and
  the rest of the "Don't say" column. Log calls and logging helpers, exceptions, regexes, `nameof`,
  telemetry tags, test-seam step names, SQL and single-token keys are exempt, and so are product names
  (Azure CLI, MIT License). Reword a new string, or add it to the allowlist with its reason; a stale
  allowlist entry fails the test too. Code, logs and wire tokens keep their internal names.
- Example of the expected style (descriptive names, real error handling, `why` comment):

```csharp
// FileShare.ReadWrite + retry: the overlay process appends to this SAME daily log
// concurrently, so a plain File.AppendAllText would throw a sharing violation.
private static void Append(string path, string line)
{
    for (var attempt = 0; attempt < 12; attempt++)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            using var w = new StreamWriter(fs);
            w.WriteLine(line);
            return;
        }
        catch (IOException) { Thread.Sleep(15); } // transient lock, retry, never propagate
    }
}
```

## Logging mandate (non‑negotiable)

Logging is how we debug the hard, intermittent bugs in this app: **it must never be the
cause of one.**

- Both processes append to the **same** daily file:
  `%LOCALAPPDATA%\ScribeData\logs\scribe-<yyyyMMdd>.log` (so dictation + overlay events
  interleave on one timeline).
- All log writers open with **`FileShare.ReadWrite` + retry + swallow** and are
  **fully non‑throwing** end to end (`DailyLogFile`, behind `FileLoggerProvider`'s queued writer, on
  the app side; `OverlayLog` on the overlay side). A throwing logger once tore down a healthy overlay
  (see below).
- **Both writers can append only, one mode for the pair** (DATA-O-02, `PerfFlags.AppendOnlyLog`, off by
  default). A `FileMode.Append` stream writes at the end-of-file offset it captured when it opened, so a
  line the other process appends between that open and the write is written over (the two-process
  test's old-way control lost about 5% of 10,000 simultaneous lines); a handle with FILE_APPEND_DATA
  and without FILE_WRITE_DATA (`AppendOnlyFile.Open`, which the overlay compiles in) always appends.
  Everything else stays: one open, one write and one close per batch or line, `FileShare.ReadWrite`,
  retry and swallow. The app decides the mode for each helper it launches
  (`AppendOnlyLogMode.DecideForLaunch`: on only when the flag is on and the helper's own
  `Scribe.Overlay.dll` both declares that it follows the argument, with the `Scribe.SharedLogAppendOnly`
  assembly metadata entry the overlay build carries, and carries the app's informational version) and
  applies it to its own writer before the helper starts. The switch retires the other way first: each
  physical write of the app's writer is counted from before its open until after its close
  (`BeginWrite`, two interlocked operations, no lock, no wait), and the launcher, never the writer, the
  hook or the UI thread, waits up to 2 s for the writes of the other way to end; if one does not, the
  app keeps its way (`WriteInProgress` in the launch line). A helper the app ended writes until it has
  exited (a kill only starts its end), so the client keeps each one it ends (`RetiringHelpers`) until its
  exit is seen, and the mode changes only once every one has been: the launcher waits up to 2 s, and past
  that the app keeps its way (`PreviousHelperRunning`). The pair
  becomes append-only only at a session's first launch: once it has run the old way (a write held the
  switch back, a helper could not append, or the app moved the pair back) it stays so until the app
  starts again (`StaysOldWay`). While the app appends only, a helper that does not qualify (another build,
  no capability entry, or a payload that cannot be read) moves both back. Every launch ends in one agreed
  way or in no launch (`SharedLogLaunch`): when the app keeps its way, a helper that can append that way
  starts so (any helper the old way; one that declares the capability append-only), and one that cannot
  is not started (`Refused`). The client counts a refusal as a failed launch (`LaunchOutcome.Refused`,
  logged with its decision, no process started), so the overlay's cooldown (1 s doubling to 60 s) and its
  one retry decide when the next launch decides again, reading the payload afresh. While a move back is
  held the recording indicator therefore does not show: each refused attempt holds the overlay client's
  command thread for at most 4 s (the two bounds), and once the hold ends the next attempt comes at the
  end of the cooldown then running, at most 60 s later. The helper follows only the `--append-only-log`
  launch argument, never its environment, and says so in its first line. With the flag off the app has
  no mode at all and both writers open today's way. Append-only, every overlay line, however long, is one
  encoded write; the old way, the overlay writes as before (a line of up to 1,024 characters with one strict
  UTF-8 encode into an unbuffered stream, a longer one through a `StreamWriter`; `OverlayLogSingleEncodeTests`
  has that path decided by the `StreamWriter` over fixed lines and a seeded corpus). Unchanged in both modes: the
  overlay makes its logs folder only when its day changes, so a folder deleted mid-day loses its lines until the
  next day. `AppendOnlyLogTests`
  (two real processes through `tests/Scribe.LogAppendChild`, mixed pairs both ways, the switch while a
  write of the other way is held open, both directions, an ended helper still running with a write in
  flight, the same payload relaunched after a fallback, a launch refused while an ended helper runs, an
  app write holds the move back or the payload cannot be read, each retried once the hold ends, capable
  and legacy helper payloads of one version, renamed and replaced day files, faults) and
  `DailyLogFileAppendOnlyTests` (every `DailyLogFileTests` case again, appended only) pin it.
- **Never** let a logging/diagnostics failure reach a destructive code path (e.g. a catch
  that kills a process). Route diagnostics in catch blocks through non‑throwing helpers
  (`TryLog`). When in doubt, log *more* lifecycle/state detail, not less.
- **The app-side writer is queued.** `FileLoggerProvider` formats each entry into one string on the
  caller's thread and hands it to `Scribe.Core.Diagnostics.BackgroundLogWriter`, a bounded queue
  (8192 entries or 2M characters) drained by one writer thread into `DailyLogFile`, which appends
  batches. Debug and Information calls never wait for the disk. Warning and above and the session
  start and end markers wait to be written, and first for room when the queue is full, each for up to
  250 ms (500 ms worst case). Overflow drops the newest entry; one "N log line(s) dropped" warning
  marks the gap once space returns, or at the next flush or dispose. The queue drains when the host
  disposes the provider (registered through a factory so the container disposes it; 2 s bound), at
  ProcessExit and on an unhandled exception (1 s each); after disposal entries are written on the
  caller's thread. The day file is chosen from the clock at write time, exactly as `OverlayLog` does.
- **Trace tags are allowlisted.** `LogTraceProcessor` and, before any OTLP exporter,
  `TraceTagScrubProcessor` apply `TraceTagPolicy`: only `ScribeTelemetry` tags with the expected value
  shape (a number, a flag, a code of ASCII letters, digits, hyphen and underscore up to 48 characters,
  or an app name) are shown, a wrong-shaped value shows as `(omitted)`, and unknown tags are counted as
  `omitted_tags=N`, never rendered. Every `SetTag`/`AddTag` key must be a `ScribeTelemetry` constant
  with a policy entry; `TelemetrySourceContractTests` scans the source and fails otherwise.
- **Spans can reach the log without the OpenTelemetry SDK** (DATA-O-03, `PerfFlags.LightTraceBridge`,
  off by default). With the flag on and nothing configuring OpenTelemetry (no setting named `OTEL_*` in
  the environment or the host's configuration, no `OTEL_DIAGNOSTICS.json` in the working or app folder),
  `AddScribeTelemetry` registers `TraceLogListener` instead of the SDK: an `ActivityListener` that
  decides exactly as OpenTelemetry 1.18.0 does with its default ParentBased(AlwaysOn) sampler
  (`TraceLogBridge.Sample`, which reads `options.TraceId` as the SDK does, because that read gives a
  root its trace id) and writes the same lines through the same `TraceLogBridge.Write` (the source-generated
  `TraceLogMessages`, with the event ids and templates `LogTraceProcessor` had) that `LogTraceProcessor` now calls. It
  also skips the SDK's self-diagnostics worker, which polls for that
  file every 10 s for the whole session. Any `OTEL_*` setting keeps the SDK, so the exporter, its
  configuration and `TraceTagScrubProcessor` never change. `TraceLogBridgeTests` holds the listener to
  the real SDK scenario by scenario, which is why the test project references the `OpenTelemetry`
  package at its central version.
- **Historical leak redaction.** `HistoricalLogRedaction` and `LogLineRedactor` replace sensitive
  values in exactly the templates listed in `HistoricalLogRedaction.KnownFormats`, each anchored to its
  category and message template: in the diagnostics bundle copy, once in place in past days' files
  (never the day being written or the day just left; `redaction-ledger.txt` records files already
  checked, by name, length and write time only), and in the live sink as defense in depth. Where a
  template carried provider free text the whole value goes, and exception messages attached to those
  entries go too; stack frames and type names stay. Never widen it into generic URL, host or name
  scrubbing; bump `RulesVersion` when adding a format. `RulesVersion` 2 added the `SettingsWindow`
  category: the messages of exceptions attached to the Settings warnings about Azure sign-in, listing
  subscriptions and deployments, installing Azure CLI, and verifying a service principal or an API key
  and its endpoint (0.2.4 to 0.4.2), and the one attached to the warning when no mail client could open
  an AI result report, which quoted the report (0.3.14 to 0.4.2). New log lines must log shapes and not
  rely on this.
- **Failures are logged by their shape, never their text.** Exception messages are not safe near a
  provider or the user's words: .NET 10 appends `(host:port)` to a connection failure, Azure and Entra
  errors quote accounts, tenants and resource names, and a failed shell launch quotes the whole command
  it was given. So a failure reaches the log as `FailureShape.Describe` (built on `CleanupFailureShape`):
  the exception types, HTTP status, a sanitized service or Entra error code, and the codes .NET, Windows
  and SQLite attach (socket and HTTP request errors, Win32 and COM codes, SQLite result codes).
  `FailureShape.DescribeWithStack` adds the stack frames, frame lines only, for failures that point at
  a defect, such as crashes, unhandled exceptions and handlers that threw.
  `LogPrivacyGuardTests` runs `LogCallScanner`, a source-level guard, over all of `src/Scribe.App`, the
  Core folders `Cleanup`, `Diagnostics`, `Feedback`, `Libraries`, `Settings` and `Vocabulary`, the library
  service family (`PostProcessing/DictionaryLibrary*.cs`), and `PostProcessing/AiDictionarySuggester.cs`,
  `PostProcessing/TextPostProcessor.cs` and `Transcription/TranscriptionModelInstaller.cs`. It fails on
  a log call that passes an exception object (cast or not), reads an exception's `.Message`,
  `.StackTrace`, inner exceptions or `.Data`, renders an object with `.ToString()`, interpolates an
  exception, or does not start with a literal message template, and on a logging helper handed an
  exception's text or `.Data`, or forwarding an exception as a value. `CleanupDiagnosticsPrivacyTests`
  keeps its own scan of `Cleanup`. The rest of Core is not scanned, so keep to the same rule there by
  hand. The one pass-through is `FoundrySdkLogger`, which relays the on-device Foundry Local SDK's own
  diagnostics with the user-profile path folded to `%USERPROFILE%`, because they are the evidence for its
  GPU and execution-provider failures.

### What the log has to contain (added 0.3.11)

The file sink runs at **`Debug`**, with `Microsoft`/`System`/`Azure` filtered to `Warning`. Detail
is the point: this is a tray app with no console, reports arrive days later, and the failures that
matter are intermittent and hardware‑specific.

- **Every session opens with a banner** (`SessionBanner`, written from `SessionDiagnostics`):
  session id, pid, version, install channel, package family, OS/arch/runtime, cores/RAM, resolved
  paths, model and whether its files are actually on disk, audio devices, and the hotkey/pipeline/
  cleanup/injection settings. For Microsoft Foundry the cleanup part names the sign-in (`auth=`), whether a saved API
  key is configured (`apiKey=`), because a saved key wins over either sign-in, so `auth=` alone does not say how a
  dictation authenticates, and whether its prompt cache may be used (`promptCache=on|off`). A daily file rolls at midnight, so without this the file a user hands
  over frequently has no record of how the process started. `OnExit` writes the matching
  `session end` line; its absence before the next banner means the process died.
- **Every dictation is stamped `#<n>`** and logs its start (trigger, mode, key, device, target app, and how long
  the microphone took to open, `opened in N ms`: the pill shows only once the microphone records, so a report can
  show the whole wait from a press to the pill; 4 of 472 opens in Chris's logs took over 400 ms, 3 of them on the
  first press after launch),
  its stop (**with a reason**: `HotkeyReleased`, `SilenceAutoStop`, `MicrophoneFault`, `Paused`,
  `DurationLimit`, `DesktopSwitch`)
  and the hold duration. `DictationController` warns when the captured audio is shorter
  than the hold, because WASAPI ends a stream cleanly with **no exception** when the endpoint is
  reconfigured mid‑capture and nothing else in the pipeline can see it.
- **Timing lines, shapes only.** The decode line is `Decoded {AudioMs} ms of audio in {DecodeMs} ms
  (RTF {Rtf:F2}, {Chunks} chunk(s), {Chars} characters); model load {LoadMs} ms, waited {WaitMs} ms for
  the engine.`, with no transcript text. Under `#<n>`, the controller logs `accepting the next dictation
  N ms after insertion` with the count of activations rejected while it processed, and the history
  writer logs `history committed N ms after it was queued`. With `PerfFlags.HistoryStageTiming`
  (DATA-O-08, off by default) a Debug line follows it for each write through the concrete repository:
  `history write stages (us)` with the wait for room and in the queue, then the write's gate, open,
  begin, blob columns, encode, blob insert (and its bytes), columns, insert, commit and close, and the
  collections that ran meanwhile; numbers only, from one `HistoryWriteStages` per write, with no WAL
  hook, no checkpoint and no file read. Silence auto-stop lines carry the tracker's
  `NoiseFloor` and `VoiceThreshold` as numbers. AI cleanup skip and failure lines carry the provider
  and status names, codes the live redaction and `TraceTagPolicy` leave visible; the reasons stay out.
  Each AI cleanup attempt logs one Debug line, `AI cleanup attempt: N request(s) in N ms, after N ms of
  selection; Azure CLI gate N ms over N wait(s), N ended before admission; Azure CLI token N ms over N call(s), N
  unfinished; shared token wait N ms over N wait(s), N without the token; tokens in N, cached N, out N, reasoning N.`,
  from a timing record the operation's admission carries (`CleanupPhaseTimings`). Each phase is recorded when it ends,
  however it ends (a wait for the Azure CLI gate by admission or by cancellation, a call with a token or not, a wait on
  another request's token acquisition under the Azure CLI access-token cache), and counted, so a phase that never ran reads `over
  0`, never as a measured 0 ms; a count the service did not report is `unset`, never 0. Under
  `PerfFlags.CleanupPhaseTelemetry` the line adds the send path's `headers N ms over N response(s); last body bytes read
  at N ms over N body(ies), N empty, N unfinished`, through a read-through response content that buffers and keeps
  nothing: a body is timed to its last read that returned bytes, once a read with room in its buffer returns nothing
  (an empty read request is no evidence of the end), and a body that ended empty, or was released before its end, is
  counted and given no time. Off, the transport path is untouched. The line is written in the attempt's finally behind a
  non-throwing boundary: a logger that fails at `IsEnabled` or while writing changes nothing the caller gets
  (`CleanupAttemptLogResilienceTests`). With Microsoft Foundry's prompt cache off, a response that reports cached
  input tokens logs a Warning with the count, since that deployment may not honor the setting. The idle release logs `Idle release collection (Trigger): GC
  committed N -> N MB, heap N MB, pause N ms, call N ms.` whenever its collection ran, a raced release included, and
  the release line says whether the idle countdown or a pause asked for it.
- **Capture timing is a flag, and never on the start line** (`PerfFlags.CaptureTimingDiagnostics`, off by
  default, AUDIO-O-10). With it on, every stop logs, at Debug and in numbers only, `#<n> capture timing:` the
  device open, the stream start, the first packet (timed from the stream-start request, like the stream start, so a
  packet that came before `StartRecording` returned reads as the smaller number), the packet count, when the stop
  saw the stream end after the stop request (from `RequestStop` at the release), the signal analysis and the
  conversion; a stop without audio has a template of its own that says no packet came, never a zero. The VAD logs
  its windows, audio and time the same way. One `CaptureTiming` per capture is bound under the service's lock before
  the stream starts, since NAudio's capture thread can deliver the first packet before `StartRecording` returns and
  before the owner is assigned, and the capture thread only stamps it (no lock, no log, no allocation;
  `CaptureTimingDiagnosticsTests` measures the callback). The start line is written before the first packet can be
  known, so it never carries it. Off, no record is made and nothing is timed or logged.
- **Stage lines, with `StartupStageTiming` on** (0.5.1, off by default). After `Scribe started` the start logs
  `Startup stages in ms since the process was created: main=N velopack=N app=N ... started=N.` (or `since Main` when
  Windows' creation time cannot be read), and each Settings window, once its content first renders,
  `Settings window open N stages in ms since it was asked for: xaml=N ... rendered=N.`: the fixed codes of the marks in
  `Program.Main`, `App.StartAsync`, `App.OpenSettings` and the Settings constructor, each with whole milliseconds from one
  anchor (`StageTimeline`, Core), nothing else. The startup marks are taken with the flag off too (one timestamp read
  each, nothing written); only the flag logs them. A new mark's code must be 1 to 16 lowercase ASCII letters or digits,
  used once per timeline (`StartupStageTimingSourceTests`).
- **Retention is bounded and enforced** (`LogRetentionPolicy`): 7 days, 16 MB per day, 64 MB total
  (soft budgets: past its day budget a file takes only warnings and errors, and the total is enforced
  by the sweep). Swept at startup and at each midnight rollover. Today's file is never swept.
- **Privacy is a contract, not a habit.** No transcripts, dictionary entries, snippet bodies,
  custom dictionary library names, prompts, endpoints or keys. Report shapes instead: counts, enum
  names, `configured`/`unset`. Azure deployment, account and subscription names count as
  configuration: report presence, never the name. `SessionBannerTests.Banner_never_contains_a_secret`
  asserts it; keep it passing.
- **Users export logs from Settings > Diagnostics > "Save diagnostics..."** (also offered on About) (`DiagnosticsBundle`), which
  writes the retained logs, redacted as described above, plus `report.txt` (what is inside, and the
  recognized formats with their version ranges and replacement counts) to a zip wherever they choose.
  Never add `scribe.db` to that bundle: it holds every dictation and the saved API keys. With
  `PerfFlags.BackgroundDiagnosticsExport` (DATA-O-09, off by default) the window still shows the dialog
  and builds the report on the dispatcher, then `DiagnosticsExport` writes the same zip through
  `DiagnosticsBundle.Create` on a worker, one at a time (a second request is refused, never joined), and
  logs its outcome by shape itself, so a result that lands after the window closed reaches only the log.
  Both "Save diagnostics..." buttons stay disabled while it runs, and quit waits up to 10 s for it.

## What the recogniser is NOT (measured, 0.3.11)

A user on 0.3.10 reported that dictation "cut out after seven to ten seconds". Their log showed the
opposite of what that sounds like: **audio captured fine, all 37 seconds of it**, and the recogniser
then returned an **empty string**. Three of their six dictations were lost that way, every capture
over ~13 s failed, and everything under ~11 s decoded. It is tempting to conclude Parakeet cannot
handle long audio. It can. Three hypotheses were tested against the real engine with
`tools/Scribe.AsrCheck`, and **all three were wrong**:

| Hypothesis | Test | Result |
|---|---|---|
| Long single-shot decodes collapse | `--long-audio`, 5 s to 90 s | 13.2-13.9 chars/s at **every** length, including 90 s |
| The channel downmix ruins the signal | `--channel-mix` | silent 2nd channel: **100 %** of baseline; foreign 2nd channel: **95 %** |
| Low SNR or room reverb breaks it | `--degraded`, SNR x duration | **0 dB SNR + heavy reverb at 40 s still decodes at ~13 chars/s** |

So: do not "fix" long-audio decoding, do not rewrite the downmix, and do not assume a noisy room is
the problem. sherpa-onnx does document VAD-segmented decoding for long audio
(`sherpa-onnx-vad-with-offline-asr`) and moving to it would make a collapse cost one segment instead
of the whole dictation, but the measurements above say it is not the cause here.

**The cause is still unknown**, and that is the point: the log could not distinguish the candidates,
because the only thing it said about the audio was "peak audio was present", which means nothing
more than "not digital silence" (a -60 dBFS bar). `CaptureSignalAnalyzer` now records the measurable
shape of every capture (peak/RMS in dBFS, clipping, DC offset, and **per-channel levels taken before
the downmix**) so the next report of this arrives answerable. Statistics only, never audio.

One and two channels of 32-bit float or 16-bit PCM, nearly every capture, run loops of their own (AUDIO-O-06): every
accumulator in a local, no delegate and no modulo per sample, the samples visited in the same order with the same
float and double operations, so every statistic is the general loop's, bit for bit. That is the whole justification
for having no flag: `CaptureSignalAnalyzerDifferentialTests` keeps the 0.5.0 loop as the oracle and compares every field
by bit pattern and `Describe()`, on x64 and on the windows-11-arm runner, except that any NaN matches any NaN: which NaN
payload an addition passes on depends on the operand order the JIT picks, which can differ between two compilations of
the same source. 0.5.1 backed these loops out over exactly that (an Arm64 failure on a NaN-payload input) and fixed the
test; they returned once it passed on both architectures. SIMD, a reordered or parallel reduction, or pooling would
change the sums and needs a decision (and probably a flag) of its own.

## Speech models that ship with the app (read before adding one)

- **The default sits at the root of `models`, every other bundled model in a folder of its own.** Parakeet Unified 0.6B
  (English, `TranscriptionModelCatalog.ParakeetUnifiedEnglishId`, 0.5.17) has the default's file names and model type,
  so it lives in `models\parakeet-unified-en-0.6b-int8\`. Its catalog entry names that folder (`BundledDirectory`), and
  `ModelLocator.Resolve(model)` looks for it in every candidate models directory, exactly as it looks for the default,
  before the download folder (`%LOCALAPPDATA%\ScribeData\models\<id>`). It keeps a pinned download, so a source tree
  without the folder can still download it from Settings; that is why it is not `IsBundled`, which means "cannot
  download". The VAD always comes from the default's folder.
- **`scripts/Model-Manifest.ps1` is the payload's single list.** Each file names its size and SHA-256, and
  `Download-Models.ps1` fetches it from a Hugging Face repository at a fixed commit. Never point it at a sherpa-onnx
  release archive: upstream replaces those in place (Parakeet Unified's on 2026-12-25, with a re-exported encoder), and
  the check then stops every build without a cached copy. The downloads Settings offers still use release archives.
  `pack.ps1` and `pack-msix.ps1` refuse a payload that lacks one. CI's model cache is keyed on the manifest, so changing
  it downloads afresh. `TranscriptionModelCatalogTests` holds the catalog's folder, files and size to the manifest.
- **A model's license travels with it.** The NVIDIA Open Model License (section 3.1) requires every copy of Parakeet
  Unified to carry the agreement and a Notice text file reading "Licensed by NVIDIA Corporation under the NVIDIA Open
  Model License". Both are committed under `src/Scribe.App/ModelLicenses\<folder>\` (`models\` is gitignored), the app
  project copies them into the model's folder, and the published-payload check (`Test-ScribeRuntimeModels
  -RequireLicenses`) fails a release without them. The maintainer accepted that license for the publisher on
  2026-11-02, indemnity (section 8) and Delaware law and Santa Clara County venue (section 10) included; bundling
  another model under it, or under any license other than CC-BY-4.0, MIT or Apache-2.0, is the maintainer's call
  again. README's attribution lists it.
- **What it costs.** Every installer and both MSIX packages grow by about 663 MB uncompressed, and the update to 0.5.17
  carries it once. The macOS port does not bundle it; its `PORTING-PLAN.md` speech model row may be stale.

## Transcription engine (one gate, cancellation, chunk seams)

- **Ensure-ready and decode are one step.** `TranscriptionService.Transcribe` loads the model, when an
  idle release unloaded it, and decodes under the service's gate; `Dispose` takes the same gate and
  waits out a running decode. An idle `Unload` therefore lands before a dictation (which reloads) or
  after it, never in between. Checking readiness outside the gate is what failed dictations with
  "Recognizer is not initialized." `VadService` follows the same rule for trimming, and both check
  for disposal inside the gate before any load, so a call that lost the race with `Dispose` never
  brings the engine back.
- **Cancellation is cooperative.** `Transcribe(audio, CancellationToken)` checks before the gate, after
  acquiring it and between chunks. The native `Decode` cannot be interrupted, so a chunk boundary is
  the only safe place to stop, and stopping throws `OperationCanceledException`: a partial transcript
  must never be mistaken for a complete one. The controller passes its lifetime token.
- **A long VAD trim can stop between windows, under a flag** (`PerfFlags.VadWindowCancellation`, off by default,
  AUDIO-A-08). The controller passes its lifetime token to `IVadService.Trim(audio, token)`. With the flag on the
  trim checks it before the gate, after acquiring it (before any load) and between 512-sample windows, and a canceled
  trim throws `OperationCanceledException`: never a partial trim, the detector reset, `LastSpeechSeconds` unset, and
  use and disposal still under the gate. A canceled 200 s trim on the real model threw about 10 ms after the cancel;
  an uncanceled one measured 1.7% slower with the checks, inside the run's noise. With the flag off the token is not
  looked at, and an `IVadService` that does not implement the overload gets `Trim(audio)` from its default.
- **The managed audio path can be warmed once per process, under a flag** (`PerfFlags.WarmManagedAudioPath`, off by
  default, AUDIO-O-13). The startup warm-load, once both models are loaded, calls `ManagedAudioPathWarmup.RunOnce`,
  which converts a tenth of a second of silence (48 kHz float, one channel and two, its own recording and scratch
  pool) and plans a silent capture just over the chunk limit. No decode (the recognizer's own warm-up decode at each
  load is unchanged) and no VAD trim: the first trim of a fresh process measured no slower than a warm one. It touches
  no service, never runs again (not even after an idle release reloads the models), and a failure is logged by its
  shape and changes nothing else. Measured cold, in fresh processes: the first conversion after a launch 18.4 ms
  without it and 8.6 ms with it, the first long capture's plan 5.6 and 4.0 ms, for about 15 ms of work on the
  warm-load task.
- **Long captures decode in chunks of at most 30 s** (`TranscriptionChunker`), one at a time, because
  the batch overload pads them into one encoder batch and multiplies the allocation chunking exists to
  cap. Seams are planned jointly: a dynamic program places every seam within 5 s of its even cut on the
  quietest audio the other seams allow, and one extra chunk is planned whenever the slack cannot cover
  a seam's whole search window. Without that rule a capture of exactly N x 30 s pinned every seam to a
  30 s multiple, whatever was being said there, which is how long dictations lost words at every seam.
  The scenario suite's category F checks the seams on real speech.
- **Thread defaults are unchanged in 0.4.3, on purpose.** Automatic is half the logical processors,
  clamped to 1 to 8. Measured with `AsrCheck --threads`: 8 threads use about 30% more CPU than 6, while
  capping at 6 costs nothing at push-to-talk lengths and is 11 to 14% slower at 20 to 45 s on a quiet
  machine, and more than 8 never helped. Measure on an Arm64 runner and a hybrid-core laptop before
  changing it.

## Dictation lifecycle and shutdown (read before touching the controller or OnExit)

- **`Scribe.Core.Lifecycle.DictationLifecycle` owns the controller's state.** One gate covers the
  phase, pause, closing, dictation id, activity epoch and idle-release claim, the rejected-activation
  count, the duration ceiling, the audio arrival check, processing admission, its three timers and the lifetime token, and the type
  owns the shutdown order (begin shutdown, close timers, cancel, stop input, drain processing, complete
  the history writer, and dispose the token source only when processing drained). `DictationController`
  is a thin shell with no lock of its own. A change to admission, pause, timers or shutdown needs a test
  in `DictationLifecycleTests`; the controller itself has no tests.
- **The shell never waits on the UI thread.** Everything the dictation path raises is posted, never
  invoked. `UiThreadDispatch` runs tray updates inline when the caller is already on the UI thread and
  posts them otherwise, checking again when the work runs that its owner is not disposed, and
  `PresentationRelay` carries the state changes. Only tray-menu and other UI-initiated paths still call
  `Dispatcher.Invoke`. A synchronous marshal from the dictation path could deadlock a quit during silence
  auto-stop.
- **Presentation is ordered by revision.** `DictationLifecycle` numbers every change the shell shows,
  under its gate, and `PresentationRelay` renders a change only when it is newer than the last one
  rendered, so a late notice from the previous dictation can never hide or kill a newer recording's pill.
  A warning carries its recording's revision and goes through `PublishIfCurrent`, which runs it only while
  that revision is still the last one rendered; the tray notice for it stays independent.
  `ProcessingHandOff` announces Processing before it starts the processing, and raising only posts, so
  it never blocks.
- **Each capture belongs to one recording.** `IAudioCaptureService.Start`, `RequestStop` and `Stop` take
  the recording's dictation id as owner (0 means none). The service records the highest recording whose
  stop has arrived and opens nothing for a recording at or below it, an owner-tagged stop touches only
  that recording's capture, and however many callers stop one capture, exactly one receives its samples.
  `RecordingCapture.Open` pairs the owner-tagged start with `DictationLifecycle.HandOffOpenedCapture`,
  which gives a capture that opened late to the live recording if it is still recording, otherwise to its
  processing if a stop admitted it (that processing's stop then receives every sample), and otherwise,
  which only happens when shutdown began before any stop, lets the opener reclaim it. A failed start
  returns to Idle only if it still owns the recording.
- **Silence auto-stop follows the binding that fired.** `CaptureTriggerBinding.For` picks the binding
  for the trigger that started the recording, and `StopsOnSilence` applies auto-stop only when that
  binding is a toggle, so a held key never auto-stops. `DictationLifecycle` owns the tracker, tagged
  with its dictation id: it attaches only while that recording is live, whatever ends the recording
  drops it, and a firing tracker detaches itself and its stop names its own recording. The controller
  subscribes to level updates once, for its lifetime.
- **A stop Scribe makes itself releases the hotkey press that started the recording, once admitted.**
  The controller's shared `StopAndProcess` begins with `DictationStopPolicy.BeginStop` (Core, tested):
  the lifecycle admits the stop first, and only an admitted stop for the silence auto-stop, a microphone
  fault, a pause or the duration ceiling then calls `IHotkeyService.CancelToggle` with the activation the
  recording kept (`HotkeyTriggerEventArgs.Activation`, stored in its context when it started): the hook
  still believes that press is held or its toggle on, and would swallow the next press as the toggle-off
  of a dictation that already ended (the fault path used to skip this). The engine releases that press
  only while it still owns the dictation, and forgets any latch that owns none (a press the arbiter
  refused). A press the user made meanwhile, still queued behind the consumer, keeps its latch, so the
  recording it starts is still ended by its own release; releasing whatever the hook held, before the
  admission, cleared that latch and left the microphone recording. A stop the lifecycle turns away
  releases nothing. The stops the hook sends itself, a release or second press, a desktop switch and a mouse
  hook found removed, release nothing either: the hook ended or reset that latch before sending them. A press the lifecycle
  turns away because the previous dictation is still processing releases its own latch the same way
  (`DictationStartPolicy.BeginRecording`): it started nothing, and after a stop Scribe made itself, whose
  release had just made that tap a new start, a latch left on cost the user a third tap. The other
  refusals keep the latch: a pause clears it in the hook, and while a recording is live the press the
  hook took is what can still end it. Together these give, for every stop Scribe makes itself and for a
  hold or a toggle binding: the first press after the stopped dictation has processed starts a
  dictation, an activation handled while it still processes is refused and leaves no latch behind (it is
  judged when the consumer handles it, not when the key was pressed, so a press still queued when the
  processing finishes can start the next dictation when it is handled), and no queued press can start a
  recording whose release the hook will not report. No activation is invalidated for
  it: a release never clears a latch that a queued or live press depends on. A new `DictationStopReason`
  releases by default and must be classified in `DictationStopPolicyTests` (it then joins the
  `HotkeyStopReleaseTests` matrix by itself), and a new `ActivationDecision` in
  `DictationStartPolicyTests`; `HotkeyStopReleaseTests` drives the hotkey and the lifecycle together
  through these orderings.
- **`ClosableTimer` records each schedule's due time.** A tick with nothing armed is dropped, an early
  tick re-arms for the time that remains, each schedule delivers at most one tick, and a schedule after
  close is a no-op. Platform timer ticks can arrive after their schedule was replaced, which is how a
  duration ceiling armed for one recording could end the next.
- **A microphone that opens and sends nothing is reported a second in, and the recording goes on.** Once the microphone
  has opened, the controller arms the lifecycle's audio arrival check (`ArmAudioArrivalCheck`, due
  `RecordingCapture.AudioArrivalWait`, 1 s); its tick asks `RecordingCapture.FindRecordingWithoutAudio`, which takes the
  lifecycle's one answer for the live recording, then asks the capture service outside the gate
  (`IAudioCaptureService.GetAudioArrival`, owner-tagged). A found recording gets `DictationProblem.MicrophoneNotSending`
  through the muted microphone's recording-warning path and a shape-only Warning. The capture service's flag is always on
  and lock-free on the capture thread: cleared under its lock before the stream starts, set by the first packet with bytes
  (zeros count, so a muted microphone is left to its own warning). Nothing is stopped or reopened: late audio is still
  recorded, and in the report behind this (a USB microphone unplugged and plugged back in) a fresh open after a restart
  sent nothing either. A stop admitted to processing, or an abandoned recording, disarms it; shutdown closes its timer.
- **An idle release is decided when it is claimed, by its trigger** (0.5.2). A timer callback runs outside the gate, so
  a whole dictation, or a settings change, can come between the timer's tick and the claim. So the lifecycle keeps the
  countdown's own deadline (`_idleReleaseDue`, computed before the timer's, never later) and origin
  (`_idleSinceTimestamp`: the last return to idle, or `NoteActivity`, which the controller calls when AI cleanup's model on
  this PC answered or loaded outside a dictation, `ITextCleanupService.LocalModelUsed`), and `RunIdleRelease(trigger, ...)`
  claims `IdleDeadline` only once that deadline has passed and `PauseRequest` only while still paused and still owed. A
  settings save recomputes the deadline from the origin (it never postpones the release; a shorter time already spent
  falls due at once), and after a claim nothing is armed until the loop or a model is next used (`_idleReleaseSpent`). A
  pause owes a release (`_pauseReleaseOwed`, withdrawn by a resume, paid once): one the loop could not run while a
  dictation recorded or processed is handed back by `EndProcessing` (after its lease completes), or by
  `TryAbandonRecording` (`PauseReleaseDue`), and one turned away because another release was running by `ReleaseDue()`,
  which the controller asks after every release; the controller runs it then, with the countdown off too; so is a
  deadline that fell due while a dictation was finishing. AI cleanup's release runs first after the claim (`afterClaim`,
  with the claim's `IdleReleaseTicket`, which `IsCurrent` checks), before the speech models unload.
- **The idle release makes one collection, Aggressive since 0.5.1.** `DictationController.ReleaseIdleModels` runs on the idle countdown
  (`ReleaseModelsAfterIdleMinutes`) and on a pause made while nothing records (`IdleReleaseRequests.OnPauseChange`), even
  with the countdown off. `RunIdleRelease` refuses it while a dictation records, processes or finishes, while another
  release runs and once closing; `IdleModelRelease` unloads, releases the capture service's retained buffers and scratch
  pool (`ReleaseRetainedBuffers`), re-checks the claim, and only then calls `IdleCollection.Compact`:
  `GCCollectionMode.Aggressive` (decommit as much as possible; the maintainer approved it as the default after the
  Forced collection left 263.9 MB committed for a 44.6 MB heap at idle). The collection runs
  outside the lifecycle's gate, so a recording that starts after the last check meets it, and like any blocking
  collection it suspends the hook threads; Aggressive's pause is longer (about 18 against 7 ms in the platform pair's
  surrogate). Never add a second collection, a timer or a process-wide GC setting, and never collect in a unit test:
  tests go through the fake collector seam (`IdleCollectionTests`).
- **History is written behind the dictation.** The controller returns to Idle the moment text is
  inserted and hands the entry to the ordered `HistoryWriter`: one entry committing plus one pending.
  When both are taken, the next dictation's processing thread waits up to 5 s
  (`HistoryWriter.ProducerWaitBound`), then drops only its own entry with a shape-only Warning.
  `IHistoryRepository` resolves to `OrderedHistoryRepository`, whose `GetRecent` waits up to 1 s and
  whose `Delete`, `Clear` and `PruneOlderThan` wait up to 10 s for writes accepted before the call.
  Never call the decorator from inside `HistoryRepository.Add`: that runs on the writer thread and
  would wait on itself.
- **`App.OnExit` runs every step through `StagedTeardown`**, each guarded on its own, so one failure no
  longer skips the rest. The first step disposes the settings application owner (`SettingsApplicationDebt`, see
  Settings document): it only cancels its wait and never waits for an attempt, so it costs nothing. `BeginShutdown` is
  the first step of the controller's: from there the controller starts nothing new
  and raises no more state. `StorageMaintenance.Stop(3 s)` comes right after it, before anything is
  disposed. Host disposal comes after the controller, the tray and the settings-write drain.
- **Exit has no overall deadline; its worst case is the sum of bounded waits:** 3 s for storage
  maintenance, 3 s for the overlay's command thread, 5 s for processing and 5 s for the history writer
  in the controller, 2 s for tray settings writes, 2 s for host stop, then host disposal (the history
  writer's 5 s disposal, the AI cleanup drain of 5 s, the log writer's 2 s, the database's 3 s write
  gate plus its final checkpoint, and up to 10 s for a device open still in progress when the capture
  service is disposed), plus a native decode chunk or model load already running. After that open wait,
  stopping the capture it opened ends in NAudio's disposal, which joins the capture thread with no bound.
  With `PerfFlags.BackgroundDiagnosticsExport` on, a diagnostics zip still being written adds up to 10 s,
  before the settings-write drain.

## Hotkey hook threading (read before touching the hook)

- **Nothing on the hook path may block, lock or log.** Windows removes a low-level keyboard or mouse hook
  that answers too slowly. The callbacks take no lock, log nothing, queue nothing to the thread pool and
  use no `BlockingCollection`, `ConcurrentQueue`, `SemaphoreSlim` or `ManualResetEventSlim`: each of
  those can take a lock shared with another thread. One hook thread owns all key and button state. The
  only allocations on the callbacks' path are the node `LockFreeInbox` pushes for a transition (a press or
  release that starts or ends a dictation, or a state clear a command makes) and a new machine when a
  command adds a dictation-only binding; the mouse callback's move and wheel fast path, an unbound
  button, the owed-release decision and a key no binding uses allocate nothing (`MouseButtonHotkeyTests`
  measures it warm, and `MouseButtonRound8Tests` measures the first call of each cold, in a load context
  of its own with fresh copies of Scribe.Core and the tests, so no other test can have warmed it;
  `RemoteDesktopHookPathTests` does the same for what stream RD added to the keyboard callback: the
  field reads, the echo check, the route through either registration, an uncertain key-down's route right after a
  move, and the foreground notice's hop). The
  runtime's one-time work for the two P/Invokes the callbacks call, `CallNextHookEx` and
  `GetAsyncKeyState`, is done before either hook exists (`NativeMethods.PrelinkHookCalls`,
  `Marshal.Prelink`: "Executes one-time method setup tasks without calling the method"); on a first
  call inside a callback it allocated 48 bytes each. None of those calls is promised a time:
  `CallNextHookEx` "calls the next hook in the chain" and returns that hook's result, so it lasts as
  long as that hook does, and `GetAsyncKeyState` and `SetEvent` do not wait for another thread, but
  Learn gives neither a time bound. The chord machine tests modifiers with bit
  tests, because `Enum.HasFlag` boxes both enums whenever the JIT does not optimize it (a Debug build).
- **Each hook installation gets its own `HotkeyEngine`**, so a hook thread that outlives its 2 s join
  during a reinstall never shares key state, or the desktop-switch activation epoch, with its
  replacement. A replaced engine is retired: it passes every key through, requests no leak check,
  applies no queued command, and exactly one side sends the stop for a trigger it interrupted. A
  call its thread was already inside when the retirement came (a key event, or a desktop switch,
  which applies the pending commands first) still runs to its end, but against the retired engine's
  own state: whatever it queues was decided before the retirement, a stop the retirement then does
  not repeat or an Activated the replacement's generation rejects.
- **Configuration reaches the hook through `HotkeyCommandRouter`.** `UpdateBindings`, `SetCaptureMode`,
  `CancelToggle` and `SetPaused` go into a lock-free inbox applied at the start of the next key event,
  plus one coalesced `PostThreadMessage` wake. The router's lock is taken only by requesting threads, to
  keep command order and epoch order in step. Other threads read published state lock-free.
  Transitions leave through a lock-free queue woken by a kernel event, and the leaked-key check runs
  through `ThreadPool.RegisterWaitForSingleObject`, so the hook thread only calls `SetEvent`, after
  interlocked writes that count the request and say which key view the pass should repair keys in, if
  any (`HotkeyReconcileSignal`, one per hook installation).
- **The hook thread creates its message queue first** (`NativeMethods.EnsureMessageQueue`, the
  `PM_NOREMOVE` peek the `PostThreadMessage` documentation prescribes) and installs the hook after:
  other threads can only post the router's wake to a thread that already has a queue, and the
  documentation is not consistent about whether `SetWindowsHookEx` creates one.
- **A Remote Desktop or virtual machine client's keyboard hook runs before Scribe's until Scribe moves ahead of it**
  (stream RD). Windows calls the newest hook first: `SetWindowsHookEx` "always installs a hook procedure at the beginning
  of a hook chain", and a procedure passes an event on only by calling `CallNextHookEx` (Hooks Overview). A Remote Desktop
  client can register a low-level keyboard hook of its own (`mstscax.dll`, the Remote Desktop control that mstsc,
  VMConnect and RDCMan host, imports `SetWindowsHookExW`, `UnhookWindowsHookEx` and `CallNextHookEx`, and its
  `KeyboardHookMode` applies Windows key combinations such as Alt+Tab in the remote session when in focus or in full
  screen; the hook itself is not documented by Microsoft, and AutoHotkey documents reinstalling a hook "has the effect of
  giving it precedence over any hooks previously installed by other processes"), and once it has registered after
  Scribe's, it sees every key first: the push-to-talk key reaches the remote session before Scribe can swallow it, or
  never reaches Scribe, and the probe goes unanswered. The user's 0.4.3 log showed the watchdog reinstalling every 1 to
  10 minutes all day in front of msrdc. So the hook thread also listens for `EVENT_SYSTEM_FOREGROUND` (a WinEvent on its
  own thread, like the desktop switch's, whose callback only hands the window to the pool through `ForegroundNotice`);
  the service hands it the window in front too as each hook installs; and `KeyboardHookPrecedence`, on the pool, looks
  the window's process up (`WindowOwners`, `RemoteClientProcesses`; never on the hook thread) and asks the hook thread to
  **move ahead** 250 ms later, after the client's own registration, again 2 s after that in case it registered late, then
  to release what the moves replaced, and for as long as the client stays in front, to move ahead again every 30 s, each
  followed by its release, in case the client registers once more without leaving the front. That keeps Scribe's hook
  ahead as a bound, not a seal: until the first move, and until the next one after a registration the client makes while
  it stays in front, the client's hook is still first, and a press in that gap can reach the session. Every step is taken
  only if a remote client is still in front when it falls due, and the same remote window noticed again, with no other
  window published since the last decision, keeps its sequence as scheduled rather than start it over (review round 2,
  item 3); a window in between, or a step that finds no remote client in front, forgets it, so its return starts over.
  Notices coalesce (the handler reads only the latest window), so the same window alone does not prove that nothing
  else was in front: `ForegroundPublication` counts each publication whose window differs from the one it replaces, and
  the count travels with the notice (review round 3, item 2). Notices and ticks are decided by revision (round 2, item
  4): `ForegroundNotice` publishes each notice with a revision (an interlocked exchange of the window, the change count
  when it differs, then the revision, then the SetEvent; the handler reads the revision, then the count, then the
  window), a notice no newer than the last one decided changes nothing (the notice's pool callbacks can overlap: a
  repeating registered wait re-arms before it runs its callback, stream MB's round 11), and each schedule records its own
  number and its due time, as `ClosableTimer` does, so neither a tick of an earlier schedule nor an early tick can take a
  newer one. A decision that keeps the step (the same window, or another window at the release, the one step it leaves
  in place) re-arms that step to run at once when its tick was taken and is still in flight, so a tick that read the
  foreground before the notice cannot apply what it judged then (round 3, item 2). And while no step is scheduled, the
  watchdog's recovery poll (`KeyboardHookPrecedence.RecoverIfIdle`, from `MaintainKeyboardHookLocked`) looks at what is
  in front once a period, so a sequence that ended while a client stayed in front (a step that read the foreground as a
  window was losing activation, when Windows has none) starts over within 30 s. It publishes no notice: a publication takes
  the notice's one window slot and advances the revision, which let a late watchdog sample cancel a real notice's sequence
  or drop a move judged on it (round 4, item 1). It reads the revision, then the window, and starts the sequence only if,
  under the gate, still no step is scheduled and no notice was published since; it then decides that revision, so a notice
  published before its look and decided late changes nothing. Each move carries the foreground
  revision and the window its step judged (`WM_HOTKEY_MOVE_AHEAD`'s wParam and lParam), and the hook thread drops it,
  right before registering, unless no notice was published since and that window is still in front (one
  `GetForegroundWindow` through the service's delegate, between messages, which also covers a change whose WinEvent the
  thread has not been handed yet; no process is looked up there): a move posted, or held back, before the user left for
  a local app is not made (round 2, item 5). Requests are posted thread messages (`WM_HOTKEY_MOVE_AHEAD`,
  `WM_HOTKEY_MOVE_RETRY`, `WM_HOTKEY_RELEASE_RETIRED`); nothing waits for the hook thread. No new setting: it is automatic,
  and `KeyboardHookPrecedenceTests` drives it on a clock the test owns. Each time a sequence starts for a remote client,
  one Information line records, by its process name, that the client is in front and a move is scheduled (not that one
  was made), and says so with "no move scheduled" when the recovery poll started it; the watchdog reports a refused move (Warning) and a move that waited or was dropped (Debug) by count.
- **A move does not strand a keystroke that a hook ahead of Scribe's may have seen begin.** Such a hook may have forwarded
  the press into a remote session; if Scribe swallowed the rest of that keystroke after moving ahead, the session would
  keep the key down, and pressing it again would not help, because Scribe swallows that key (for a push-to-talk Right
  Ctrl: every key typed in the session becomes a Ctrl shortcut, and the wheel zooms). Three rules keep such a keystroke
  whole. First, `HookInstallation.MoveAhead` waits while the engine holds a key whose press it swallowed
  (`HotkeyEngine.HoldsSwallowedKey`, from the machines' swallowed sets, keys only: a mouse button's order is the mouse
  hook's), so a keystroke Scribe swallowed ends through the same hooks it began in; the wait is counted, the move is kept
  on the hook thread with its revision and window, and the reconcile pass that follows that key's swallowed release asks
  for it again (`RetryDeferredMoveAhead`), as does the watchdog once a period, and each retry judges it afresh; a later
  move asked for meanwhile replaces it. Second, each registration has its own delegate
  (`HookInstallation.KeyboardRegistration`), so the callback knows which one an event came through, and
  `KeyboardHookFilter.Route` lets a registration the move replaced judge but never swallow an event that reaches only it
  (`HotkeyEngine.OnKeyEvent(..., mayBeSwallowed: false)`, which also leaves nothing swallowed for the rest of the
  keystroke): such an event entered the chain before the move and has passed every hook registered between the two.
  Third (review round 2, item 1), a press the hook ahead kept is one Scribe never saw, so neither the engine nor
  `GetAsyncKeyState` knows the key is held (a kept low-level event never reaches the asynchronous state), and its next
  autorepeat reaches Scribe's new registration first. So once the hook becomes the newest registration (a move, or a
  reinstall's registration; the first install replaces none and opens nothing), for a window a key-down of a key the
  engine neither holds nor has seen go up since is uncertain (`HotkeyEngine.OnRegisteredAhead`): judged, so a dictation
  still starts or ends, but never swallowed, and neither is the rest of its keystroke, so the hook that forwarded the
  press also gets the release. The engine keeps such a keystroke itself until its release (`PassesWholeKeystroke`;
  review round 3, item 1): a key-down judged uncertain, or one that reached only a replaced registration, marks its key,
  and every repeat and the release of that keystroke pass whatever clears the machines' view meanwhile (new bindings,
  capture's start and end, a desktop switch), since the machines alone would take the next repeat for a fresh press and
  swallow it with its release. The judgement is made on the view the machines then use: `OnKeyEvent` applies the pending
  commands once, first, then judges, then processes, with no second drain between (the mouse path keeps its order). The
  cost fails open: a key whose release went unseen (let go on the lock screen) stays marked, so its next press passes
  once, whole. The window is how long an autorepeat of a key held across the move can take to arrive,
  from the user's keyboard settings (`KeyRepeatTiming`: SystemParametersInfo's SPI_GETKEYBOARDDELAY, "approximately 250
  ms" to "approximately 1 second", and SPI_GETKEYBOARDSPEED, "approximately 2.5" to "approximately 30" repetitions per second, "hardware-dependent" and off a
  linear scale "by as much as 20%"; read off the hook thread and published to the engine): the longer of the delay and
  the period, a quarter more, plus 250 ms, so 875 ms for Windows' defaults and 1.5 s at most, measured on the events' own
  time stamps (the tick count, compared signed). What can still reach the session: a press inside a window, of a key
  Scribe has not seen go up since that move, passes through whole, for as long as it is held (a bound Page Down pages
  the session and keeps paging while it is held, its repeats passing with it; a bound Right Ctrl is pressed and released
  there; the dictation still starts and ends); a key held across a move whose repeat comes later than the window allows
  is judged as a fresh press; an event stamped far in the future (KEYBDINPUT.time is the caller's) closes the window
  early; a key held at the instant Scribe first installs its hook opens no window. `KeyboardHookMoveSafetyTests`,
  `KeyboardHookUncertaintyTests`, `KeyboardHookUncertaintyOrderTests` and `KeyboardHookPassingKeystrokeTests` pin the
  rules in memory; the CI tests
  `Start_lets_a_key_already_on_its_way_to_a_replaced_registration_through_and_still_judges_it` (a real press held inside
  a hook ahead of Scribe's while the move lands) and
  `Start_lets_the_rest_of_a_keystroke_a_hook_ahead_of_it_kept_through_after_a_move` (a hook that forwards and keeps a key
  held across the move must get its repeats and its release) measure them on real hooks.
- **A move ahead keeps the engine and judges each key once.** `MoveAhead` runs between messages: it registers afresh
  (so ahead of every hook registered before, the client's included) and keeps the registration it replaced
  (`RetiredHookRegistrations`) instead of releasing it, because an event already on its way to the old registration
  (inside the client's hook when the new one landed) would otherwise reach no registration of Scribe's. No key state,
  epoch, key view or latch changes. While both are registered, an event the new registration judged and passed on comes
  back through the old one, nested inside the new one's `CallNextHookEx`: the callback recognizes that echo
  (`KeyEventPassOn`, which records the vkCode, scanCode, flags and time of every event the thread is passing on right
  now, all nested passes, because injected input runs the hooks in the injecting thread's context and can hand the thread
  a different event mid-pass) and passes it untouched. Only a replaced registration is asked: an event entering the
  current registration is always judged as new, because those four fields do not name one event (KEYBDINPUT.time is the
  caller's, so a key remapper behind Scribe's hook can synthesize a press and release identical to an event Scribe is
  still passing on; review round 2, item 2). A replaced registration is released no sooner than 2 s after it was
  replaced: twice LowLevelHooksTimeout's 1 s maximum, which is each hook's timeout, not the chain's ("If the hook
  procedure times out, the system passes the message to the next hook", LowLevelKeyboardProc), so the grace covers an
  event held by up to two slow hooks between the two registrations, not a longer chain. It is released at the next move,
  at the sequence's release, or at the watchdog's next tick, and never sooner: at most four are kept, and when all four
  are still inside their grace a move registers nothing and waits, kept like a move a key holds back, until the oldest
  grace ends, when a thread timer of the hook thread's own (`SetTimer` with no window and no TimerProc, so `WM_TIMER`
  reaches its loop) retries it; later moves coalesce into it (review round 2, item 3). Five delegate slots are made with
  the installation (the current registration, four kept, and the new one while fewer than four are kept), and the grace
  is timed on the service's `TimeProvider`, so the tests drive it. One that is already gone when released means Windows
  removed it, so for a while no registration may have seen the keys: the watchdog reinstalls with a fresh engine
  (`MaintainKeyboardHookLocked`), as for a hook that stopped receiving events. A retired engine moves nothing. The CI
  tests `Start_sees_keys_first_again_once_moved_ahead_of_a_hook_that_keeps_them` and
  `Start_decides_each_key_once_while_a_replaced_registration_is_kept` measure the chain order and the echo on real hooks.
- **The watchdog's probe stops at Scribe's hook.** The keyboard callback counts every event, the probe included, and then
  with `ServiceLocalHookProbe` off swallows exactly Scribe's own marker-tagged key-up of `VK_PROBE`
  (`KeyboardHookFilter.IsProbe`), through whichever Scribe registration it reaches first. With the flag on, it passes
  other Scribe services and stops only at the first registration of its owning service. If a Remote Desktop client is
  between two services, the probe can reach that client until its owning service moves ahead of it. Passed on, a remote
  client can forward that unassigned key-up with scan code 0; the flag does not remove the existing move-ahead gap.
  Text Scribe types and every other
  marked event pass as before. Scribe's own keyboard input is its marker whole or exactly its low half
  (`KeyboardHookFilter.IsScribesOwn`): Windows keeps only the low 32 bits of a mouse event's extra information (above),
  while for a keyboard event it hands the hook the whole value, measured on both CI runners by
  `Start_measures_the_marker_windows_hands_a_keyboard_hook_for_scribe_s_own_key` (run 36188289247), so the low half is
  accepted only in case a later Windows narrows it too. The watchdog's warning no longer asserts a missed deadline: it
  says the hook stopped receiving events either because Windows removed it or because another program's keyboard hook,
  such as a Remote Desktop client's, now receives keys first, and names the process in front and whether it is a remote
  client. `Start_judges_a_key_through_a_replaced_registration_without_swallowing_it` calls each registration's own
  delegate on a private desktop, so the wiring of the rule above that a replaced registration never swallows is pinned
  without injected input.
- **The watchdog's probe is never sent while the display is off, or once the system has been idle for a period.** The
  probe is injected input: Windows resets the idle timer for it and turns a display back on. The idle gate
  (`HookLivenessProbe.ShouldWithholdProbe`, `GetLastInputInfo`) still allows one probe within a period of the last real
  input, and turning the monitor off by hand (`nircmd monitor off`) is such input, so that probe woke the display about
  30 s later (issue #91, reported again after 0.5.9). `DisplayPowerState` therefore tracks GUID_CONSOLE_DISPLAY_STATE
  through `PowerSettingRegisterNotification` with a callback (no window; "Immediately after registration, the callback
  will be invoked with the current value"), registered once per process at `Start`, and the probe is withheld and
  disarmed while it reports off. Unknown or unregistered counts as on, so liveness detection is never silently lost.
  An armed probe is still judged first, which injects nothing. A test scripts the state through the service's
  `isDisplayOff` seam.
- **The mouse hook exists only while a binding presses a mouse button.** A middle, Back or Forward
  button (`MouseButtons`, stored as VK_MBUTTON, VK_XBUTTON1 or VK_XBUTTON2 in the existing binding) is
  read by a `WH_MOUSE_LL` hook on the same hook thread, feeding the same engine
  (`HotkeyEngine.OnMouseButtonEvent`), so chords of a key and a button, suppression, pause, capture,
  the modifier rule, a desktop switch and a reinstall treat a button as one more key. The thread
  installs it, or removes it, between messages and never inside a callback, whenever it has applied a
  change (`HookInstallation.SyncMouseHook`, after `HotkeyEngine.UsesMouseButtons`), so nobody who binds
  keys alone gets a system-wide mouse hook: every pointer move on the desktop waits for this thread
  while one is installed. The one exception is drain-only: while a swallowed press still owes its
  release after the last mouse binding went (`HotkeyEngine.OwesButtonRelease`), the hook stays, to
  judge that release and nothing else (no binding can use a button then), and it is removed as soon as
  the debt is gone: any event that settles it, its release swallowed or let through or a new press
  that forgives it, asks for that sync at once (`HookDecision.RequestMouseHookSync`, a pass of
  `HotkeyService.RunReconcilePass` that syncs the mouse hook and repairs no key; review round 8, A9),
  and a renewal that finds the hook gone, which drops the debt, removes it in that same renewal (Grok's
  G5, round 7). A debt whose release went up on
  the lock screen or a secure desktop, where no hook could see it, keeps the drain-only hook until that
  button is pressed once more. Its callback's first act is the one comparison
  (`MouseHookFilter.IsButtonMessage`) that hands everything but the four button messages to the next
  hook without reading the message or touching the engine; `MouseButtonHotkeyTests` pins that with
  `lParam` zero and pins that the fast path and an unbound button allocate nothing. A keyboard event
  carrying a mouse button's code (only injected input can) is not the button. The left and right
  buttons are never bindable.
- **The mouse hook is renewed, not probed.** Windows removes a low-level hook that misses the callback
  deadline, and the mouse hook is the one called for every pointer move, so it needs recovery, but the
  keyboard probe has no safe mouse counterpart: the only input that clicks nothing is a move, and a
  move that reaches the desktop brings back a pointer hidden while typing. So every watchdog period
  (`MaintainMouseHookLocked`) the thread registers the mouse hook afresh, the new registration before
  the old one is released and both before it takes another message, so the engine keeps its state
  through the change. That is not a seal: Windows "always installs a hook procedure at the beginning of
  a hook chain", and each procedure passes an event on to the next one (Hooks Overview), so an event
  already inside a newer program's hook when the swap happens reaches neither registration; what that
  can cost an owed release is decided when the release is made (below). A registration Windows removed
  is normally back within one period, which is registration recovery only (a renewal whose new
  registration Windows refuses keeps the old one, found gone or not, and tries again next period).
  **A renewal that finds the old registration already gone is a lost hook, and the engine is told**
  (`HotkeyEngine.OnMouseHookLost`, on the hook thread between messages, before any button event
  reaches the new registration): while it was gone no hook saw the mouse, so a held button's release,
  or a toggle's second click, may be the input nobody saw, and a press may have reached Windows unseen.
  So every release still owed is dropped, and nothing is read from Windows then; both machines
  forget their mouse buttons (keys stay: the keyboard hook saw them), a binding that presses one gives
  up its latch, and if the arbiter's owner is such a binding, the engine advances its activation epoch
  and then ends that dictation, reported as `HotkeyDeactivation.MouseHookLost`
  (`DictationStopReason.MouseHookLost` in the log), so its queued Activated can never open the
  microphone; a keyboard binding's dictation and its queued start are left alone. So recording
  recovery is best effort and comes at the renewal that finds the loss, normally one watchdog period
  after it, later if a renewal's registration fails, and until then a press or release no hook saw
  reaches the app. The loss is logged. Nothing is injected and nothing is added to any event.
- **An owed release is decided when it is made, on Windows' own view, and a gap lets it through**
  (review rounds 6 and 7). The engine keeps a release owed to every button press it swallowed; a time
  no hook saw the mouse (a renewal that finds the hook gone, or a reinstall, whose new engine starts
  owing nothing) drops those debts. When a release reaches the mouse hook
  (`HotkeyEngine.OnMouseButtonEvent`), the decision is:

  | The release | What happens |
  | --- | --- |
  | Owed, and Windows shows the button down | Let through: a press reached Windows that this hook did not swallow (a second mouse, the secure desktop, an event lost in a renewal's swap), and its release is due |
  | Owed, and Windows shows it up, or the read failed and returned zero | Swallowed: no time without the hook has passed since its press, so every press since went through this hook |
  | Its debt dropped by a lost hook or a reinstall | Let through, with no read (fail-open) |
  | Not owed, and no binding holds the button | Let through, as always |

  The read is `GetAsyncKeyState`'s high bit, through a delegate `HotkeyService.CreateRouter` makes
  before either hook exists, and the service's constructor prelinks the P/Invoke behind it (the hook
  threading bullet above; round 7 made a first call for a key nobody presses instead, which round 8
  replaced with `Marshal.Prelink`). It is the only native call the decision makes; nothing on the
  mouse callback's path makes a delegate; and no process, window or token is queried inside the
  hook's deadline (review round 7: opening a process can run drivers' callbacks, which a callback
  Windows removes on timeout must not wait for). `MouseButtonRound7Tests` pins the three, and
  `MouseButtonRound8Tests` measures, cold, that the first owed release after production
  initialization allocates nothing. Why the read is current evidence: the callback runs before
  Windows applies the event it is called for (the keyboard hook's documentation: "the callback
  function is called before the asynchronous state of the key is updated"; for the mouse, a press
  the hook swallows never shows in Windows' view, measured on CI by
  `HotkeyServiceTests.Start_keeps_a_swallowed_button_press_out_of_windows_own_view`), and Windows takes
  input from the system message queue "one at a time" (About Messages and Message Queues), so the
  read shows every earlier press. Why a gap lets the release through: a press may have reached
  Windows while no hook saw the mouse, including one still inside another program's hook when a
  registration landed, and the one read the callback can make cannot tell a failed read from an up
  (UIPI makes it zero while a window of a higher integrity level is in front, and no check around the
  read can prove it did not fail), so nothing is guessed. Fail-open's cost is stated plainly: after a
  rare hook loss or reinstall while a bound button is held, its release reaches the app once, which
  for Back or Forward is one navigation; it never leaves a button down in Windows. What one read
  cannot tell for a debt no gap has touched: a zero that is a failed read while Windows does hold the
  button (a press that reached it some other way, with a higher-integrity window in front) swallows
  that release, and the button stays down in Windows until a later release of it is read as down,
  which then reaches the app (`A_release_owed_without_a_gap_gets_through_when_windows_holds_the_button`).
- **A swallowed button press owes its release.** The engine, not the machines whose resets forget,
  keeps the buttons whose press it swallowed until their release comes, and judges that release when
  it comes (above), whatever happened in between: every path that clears the machines' state while
  the hook keeps seeing the mouse (a desktop switch, capture, new bindings, a dictation-only trigger
  removed), and new bindings with no mouse button at all, which keep the drain-only hook above. A gap
  in the hook's view (a mouse hook found gone, a reinstall) drops the debts instead (above).
  DefWindowProc makes a side button's lone release a
  `WM_APPCOMMAND` (Back or Forward), so passing it on navigated the app under the pointer. A new press
  of the button retires the debt (buttons never repeat, so its release went up where no hook could
  see it) and is judged afresh; nothing is ever injected for it. The debts are one word changed by
  compare-exchange, which the retirement seals: a press is swallowed only once its debt is committed,
  so a press a reinstall overtakes while its callback is still judging it reaches the app whole, with
  its release; a debt committed before the seal is not handed on, so that release reaches the app (the
  reinstall's fail-open cost above). `MouseButtonRecoveryTests`, `MouseButtonRound3Tests` and
  `MouseButtonRound6Tests` pin each path. Keys keep the reset they had: a key's lone release does nothing
  documented (`TranslateMessage` makes characters from key-down and key-up combinations, and
  `WM_APPCOMMAND` comes from a key only when it is typed), and Windows' own state for it is already up.
  Not covered: a release made while no mouse hook exists (Windows removed it, or a reinstall is between
  the old thread's exit and the new one's install), which goes to the app, and a release the rule
  above lets through.
- **Scribe injects no mouse input, and the leaked-input check covers keys only.** No mouse button is
  ever a candidate of `SuppressedKeyReconciler`, and no production code builds mouse `INPUT`
  (`MouseButtonHotkeyTests.No_production_code_injects_mouse_input`): "the engine does not hold it" also
  means "the engine never saw it go down", as for a button held in another app since before the mouse
  hook existed, and even a claim made on better evidence was overtaken, in review, by a new press
  during capture before the injection, which then ended the user's drag. Nothing needs that repair:
  buttons do not repeat, and on Windows 7 and later a hook that misses its deadline is removed rather
  than skipped, so a leaked press is one Windows received. Its release reaches the app too, unless the
  watchdog's renewal registered the hook again before it came; that renewal dropped the debt (above),
  so the release goes through then as well; the recording that press started ends through the lost-hook
  recovery, not through an injected release. So
  no button-up, and no mouse input of any kind, is ever injected by this feature. Keys keep the older
  rule, which can still misjudge a key held since before a keyboard hook reinstall (a new engine never
  saw it go down); reinstalls are rare. **Windows hands a low-level mouse hook only
  the low 32 bits of `MOUSEINPUT.dwExtraInfo`** (measured on both CI runners: a 64-bit value arrived with
  its high half zeroed), so the mouse hook recognizes Scribe's own input by the low half of
  `SyntheticInputMarker` (`MouseHookFilter.Marker`); a full-width compare never matches there. Windows
  also adds a `WM_MOUSEMOVE` of its own, carrying the same extra information, around injected button
  events now and then, which the injection tests allow for.
- **A mouse debt never asks for the keyboard's leak repair, and the repair never runs during capture**
  (review round 8, A9). The repair judges a key leaked when Windows holds it and the engine's view does
  not, which is evidence only while that view is whole: capture tracks no key, and every state clear
  (capture's start and end, a desktop switch, new bindings, a reinstall) forgets the keys held across
  it. Round 7 had every event that settled a mouse debt ask for the repair, to remove a drain-only hook
  promptly, and Astra's sequence showed the harm: with Left Ctrl and Back bound, the chord pressed and
  released on the lock screen (the debt stays), then Set chosen and Left Ctrl held with Back pressed to
  capture a chord, Back's press forgave the debt, the repair found Left Ctrl down in Windows and not in
  the engine, and sent a Ctrl-up while the user held Ctrl. So the two requests are separate
  (`HookDecision.RequestReconcile` and `HookDecision.RequestMouseHookSync`, one interlocked word in
  `HotkeyReconcileSignal` that the pass takes): a key release the bindings swallowed and a dictation's
  release ask for the repair, exactly as before the mouse feature, and so does a button release the
  bindings themselves swallowed, their pairing of it with a press they tracked since the last state
  clear, which keeps their view of the chord's keys whole. Every other event that settles a debt (a
  release swallowed only for a debt from before a state clear, a release let through, a new press that
  forgives the debt) asks for the mouse hook's sync alone, and a renewal that finds the hook gone asks
  for nothing (it removes a drain-only hook itself). Round 6 had a release swallowed only for such a
  debt ask for the repair as well; that is the same harm (the chord held through a UAC prompt, then
  Back released while Ctrl is still held), so it asks for the sync alone too. Round 8 added
  `MouseButtonRound8Tests`, the two `Start_releases_no_key` service tests and
  `Start_removes_the_drain_only_mouse_hook_without_releasing_a_held_key`.
- **The key repair is excluded from binding capture, not just checked against it** (review round 9,
  A11). A check alone could be overtaken: a legitimate repair pass (Left Ctrl and Back bound, Back
  released while Ctrl is held) read "capture does not own input", then Set was chosen and the engine
  applied capture, clearing its key view, and the pass went on to find Left Ctrl down in Windows and
  absent from the engine and sent a Ctrl-up during the capture; and capture's end was published before
  both machines had applied it. Now capture's start and the repair's key-ups are serialized on one
  gate that only the requesting threads use (`HotkeyService._repairGate`): the repair
  (`SuppressedKeyReconciler`) judges and sends one key at a time inside it, and checks inside it,
  before the key's reads and again after them, before the key-up (`HotkeyService.KeyViewIsWhole`),
  that no capture start is being admitted, capture does not own input and a hook runs at all.
  `HotkeyService.AdmitCapture`, on the UI thread, first raises an admission count (which stops the
  repair at its next check), then takes the gate (which waits for the one key-up that may already be
  on its way) and publishes and posts the request inside it, so every key-up is sent before capture is
  requested or not at all, and the engine clears its view only after. Capture owns input from that
  request until the current engine has applied the latest capture request with both machines
  (`HotkeyEngine.AppliedCaptureGeneration`, published after the second machine;
  `HotkeyCommandRouter.CaptureOwnsInput` compares it with the router's latest capture generation, so a
  request not yet applied, start or end, counts too, and a replacement engine starts with the latest
  already applied). The wait for the gate is bounded, 250 ms: a key-up lasts as long as the low-level
  hooks Windows passes it through (for injected input the context "switches back to the process that
  installed the hook", then "back to the application that generated the event", LowLevelKeyboardProc;
  Scribe's own keyboard callback passes a marked key-up on at once; each other hook has up to
  LowLevelHooksTimeout, at most 1 second since Windows 10 1709, and is removed if it takes longer), and
  the UI thread must not wait on them unboundedly. The bound is the gate's only: the rest of the call
  (the router's lock, posting the command, the log call for the timeout's warning) is not in it. Past
  the bound capture starts anyway and logs a warning. No deadlock: the hook thread never takes the gate
  or any lock (an IL test pins it), so a key-up the gate's holder is sending never waits on a thread
  that waits for the gate; the UI thread holds the gate only while it publishes and posts the request
  (the router's lock, held by requesters for in-memory updates only, and PostThreadMessage, which does
  not wait for the hook thread); the gate is taken before the router's lock and never after it; nothing
  is logged under it; and the UI thread's wait ends at the bound even if another program's hook were
  waiting on it.
- **Every key-up the repair sends is conditional on the key view it judged** (review round 10, A12).
  The capture checks alone left an ordering: a legitimate pass held up before its reads (or behind an
  earlier key's slow SendInput, which another program's hook can stretch to its timeout, so the gate
  can be held past 250 ms), Set timing out and publishing capture, the hook applying it, the user
  cancelling and the end applied, then the pass finding Left Ctrl down in Windows and absent from the
  cleared view with no admission pending and the generations equal, and sending a Ctrl-up. So the key
  view has an epoch (`HotkeyEngine.KeyViewEpoch`): the owner takes a new one, with one interlocked add
  on a counter shared by every engine and one volatile write, no lock and no allocation, immediately
  before its machines clear or replace their keys, at every site that does: new bindings
  (`ApplyBindings`, which clears the standard machine and updates, resets, creates or removes the
  dictation-only one), capture's start and end (`ApplyCaptureMode`) and a desktop reset
  (`ApplyDesktopSwitch`); a new engine starts with one of its own (a reinstall), and `EndEngine` leaves
  no engine at all. A mouse hook found gone (`OnMouseHookLost`) forgets buttons, never keys, which the
  repair never judges, so it takes none. A repair request carries the epoch its trigger was seen at
  (the hook callbacks pass their engine's through `HotkeyReconcileSignal.Signal`, and a dictation's
  release carries it in its `QueuedTransition`). Each hook installation has its own signal (review
  round 11, A14): the signal's one word keeps the latest request, so a callback of a replaced
  installation, whose thread can outlive the reinstall's 2 s join, would otherwise replace the
  replacement's pending request with its own, which the pass then refuses, leaving a real leak for the
  next trigger. The installation makes its signal and its hook thread disposes it once its hooks are
  gone. `KeyViewIsWhole` checks, before the key's reads
  and again immediately before the key-up, together with the capture checks and a fresh read of
  whether the hook now holds the key, that the current engine's view still has that epoch. Any change
  stops the rest of the pass, and nothing replays it. That also covers a clear between the trigger and
  the pass (it waits 25 ms, longer on a busy pool) and closes the desktop reset and the reinstall that
  were not excluded the way capture is. The engine takes the new epoch before the first key is cleared,
  so reads that saw a cleared key make the check after them see the new epoch. What no check can
  close is the time between the last check and the SendInput itself: a key-up already past that check
  was decided on a view that was whole, and it is still sent if the view is cleared in that time, or if
  the user presses that very key again in that time. Then it releases a key the user holds, and
  Windows sees the key down again only when another down event for it reaches Windows: for a
  modifier such as Ctrl that can mean releasing the key and pressing it again, since a modifier does
  not dependably autorepeat into a fresh down, and a bound key's repeats stay swallowed
  (`ChordStateMachine.Process` keeps a swallowed keystroke swallowed through its repeats) (review round
  11, A15). That is also the one key-up that can arrive after capture's start
  when capture stops waiting for the gate. **A pass that is stopped is not run again**, at capture's
  end or after any other clear: the keys held across the clear are missing from the engine's view then,
  so a replay would send key-ups for keys the user still holds; a real leak is repaired at the next
  trigger (a key release the bindings swallow, or a dictation's release). A pass that reaches its check
  after Stop has no engine and releases nothing; a key-up already past its last check when Stop runs
  is still sent. `MouseButtonRound9Tests` and `MouseButtonRound10Tests` (barriers inside the scripted
  Windows view, after the reads, and inside the key-up) pin it, and so does
  `Start_runs_no_repair_again_when_capture_ends`, which counts repair requests where they are made,
  on the asking thread (the signal counts each it is asked for, the transition queue each Deactivated
  that will ask the consumer, the service each pass it schedules), and takes the hook thread's renewal as
  the acknowledgment that capture's end is applied: no sleep, and no drain through the pool, whose
  registered wait re-arms before its callback runs, so a later pass proves nothing about an earlier
  callback (review round 11, A13). `Start_serves_the_current_installation_s_repair_whatever_an_obsolete_one_asks_for`
  pins A14. In memory, `HotkeyEngineHarness` takes the passes its service schedules through the service's internal
  `scheduleReconcilePass` seam, on the thread that schedules, and a test runs them on its own thread
  (`RunReconcilePasses`), so no in-memory test waits on the pool (review round 3, item 6: a 10 s wait for the pool's pass
  failed under load) and no harness pass runs after its test; production keeps `Task.Run` and the 25 ms settle, and the
  `Start_` tests that wait for it there say whether it was never scheduled or scheduled and never finished. The mouse
  filter's tests read what it asks for on the asking thread (the signal's `RepairRequests` and `SyncRequestsForTests`, and
  the word its hold keeps), so only the signal's own tests wait for its pool delivery. Nothing a pass throws leaves the
  signal's pool callback (`HotkeyReconcileSignal.RunPass`): an exception escaping a pool callback ends the process, which a
  test's disposed recorder once did to the whole test host.
- **Pause lets the push-to-talk key through.** While paused a new press passes to the focused app and
  never activates; a key swallowed before the pause stays swallowed through autorepeat and release; a
  chord held across resume needs a fresh press; pausing cancels hold and toggle latches and starts a new
  epoch. The controller calls the numbered `SetPaused(paused, sequence)`, with the sequence taken inside
  the lifecycle gate, and the router ignores a request older than the last one applied.
- **Only a bare Page Up, Page Down or mouse button lets modified presses through.** For a binding whose
  only input is Page Up, Page Down or a middle, Back or Forward mouse button, with no modifier (the
  shipped defaults, or any of those bound in Settings), `ChordStateMachine` refuses the press that
  would complete it while any Ctrl, Alt, Shift or Win key is held, or a Narrator key (Caps Lock,
  Insert, or NonConvert on a Japanese 106 keyboard): that whole keystroke or click reaches the app and
  starts nothing, so Ctrl+Page Down still switches tabs, Narrator+Page Down still changes views, and a
  Ctrl or Shift click of a bound button still means what it means to the app. One rule for both
  (`IsBarePassThroughBinding`). Only that press is judged, so a modifier pressed during a dictation
  neither ends it nor lets the input through. No other binding changes: every other one (F9,
  Ctrl+Shift+X, Right Ctrl, Ctrl+Page Down, a chord, a key and a button together) matches exactly as
  before whatever else is held, and widening the rule would change them. An install that had already
  bound Page Up or Page Down on its own gets the pass-through too, because 0.4.3's capture stored that
  key exactly so: after the upgrade its Ctrl, Shift, Alt, Win or Narrator key plus the Page key reaches
  the app instead of dictating.
- **A modifier counts only while Windows agrees it is down.** A hook is called only for input on its
  own desktop, so a release on the lock screen or the secure desktop (Win+L, Ctrl+Alt+Del, a UAC
  prompt) never reaches it, and the hook's view alone would refuse every bare press afterwards. So
  a Ctrl, Alt, Shift or Win key the hook holds is checked with `GetAsyncKeyState`: only on such a
  press, never on a bare one, and never about the key the callback is for, whose async state Windows
  updates only after the callback returns. The only other native read the hook callbacks make besides
  `CallNextHookEx` is for the release of a mouse button whose press was swallowed (the owed-release
  bullet above): `GetAsyncKeyState` about that very button, where the state before this release is
  exactly the answer wanted.
- **A desktop switch resets the hook's key state and ends a recording.** The hook thread also sets an
  out-of-context `EVENT_SYSTEM_DESKTOPSWITCH` WinEvent hook, whose callback runs on that thread from
  its message loop and calls `HotkeyEngine.OnDesktopSwitchNotice` (which ignores a call from any other
  thread). A notice is only a reason to check again: it also arrives for the switch back, and any
  process can raise one with `NotifyWinEvent` (the wiring tests do), so the switch is applied only
  when the hook thread's own desktop has stopped receiving input,
  `GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), UOI_IO)` reporting FALSE, which
  the lock screen, Ctrl+Alt+Del and the UAC secure desktop all cause. The switch back, a stray notice
  and a check that fails apply nothing, so a notice while the desktop still has the input never cuts a
  dictation short. Every key held as the desktop switched may be released where the hook cannot see it, so
  both machines forget their key state, as a hook reinstall does (`ChordStateMachine.Reset`), whatever
  they report (one can still latch a press or a toggle the arbiter refused), and the dictation the
  arbiter says this engine started, if any (`HotkeyTriggerArbiter.TryTakeActive`, which names no
  trigger when none owns a dictation), is ended the way its release or second press would have ended
  it. The stop is an ordinary queued Deactivated marked `HotkeyDeactivation.DesktopSwitch`,
  so the controller takes its usual stop path (`DictationStopReason.DesktopSwitch` in the log, at the
  lock rather than at unlock): the
  audio is processed, and insertion, which usually fails while the PC is locked, falls back to the
  recovery notice as for any failed insertion. An Activated still waiting for the consumer never
  starts a recording after the switch: before anything it queues for the switch, the engine advances
  its own activation epoch (one interlocked add; the requesters' generation and the router's lock are
  never touched from the hook), every queued Activated carries its engine and the epoch it was
  computed in, and the consumer drops one whose engine has moved past that epoch
  (`HotkeyService.ShouldDispatch`); stops always go out. The epoch is per installation, never shared
  through the queue: a retired engine's hook thread can still be finishing a switch it noticed just
  before a reinstall, and a shared epoch let that late switch discard the replacement's first genuine
  press. Without all this a key held through Win+L or a UAC prompt
  kept the microphone recording while the PC was locked, and its stale state swallowed the next press
  as an autorepeat. A switch with nothing recording starts and stops nothing. A mouse button whose press
  was swallowed keeps its release owed through the reset (see above), so a side button held through a
  UAC prompt and let go afterwards navigates nothing, even with the elevated app in front, unless the
  mouse hook was also found gone meanwhile (the watchdog keeps renewing it while the prompt is up):
  that drops the debt, so the release reaches the app and can become `WM_APPCOMMAND` (Grok's G4 in
  round 5; since round 7 such a release goes through whoever is in front). The reset also clears a
  Narrator key released on the lock screen, which nothing else can: Narrator keeps its key from
  Windows (a single Caps Lock press does not toggle Caps Lock while Narrator runs), and a hook
  installed later runs first, so whenever Scribe's hook is newer than Narrator's, `GetAsyncKeyState`
  would report the key up while it is held, and the Narrator keys therefore go by the hook's view
  alone. If the WinEvent hook cannot be set, the service logs a warning and everything else works as
  before. `HotkeyModifierTests` and `HotkeyDesktopSwitchTests` pin the rules, and the
  `HotkeyServiceTests.Start_` desktop-switch tests (desktop filter, so CI) the wiring and the check.

## App-aware formatting (Windows, literal source plus a formatted copy)

- **On for every install, not semantic formatting.** `AppSettings.AppAwareFormattingEnabled` is on: the maintainer
  decided (2026-10-26) that it is on for everyone, after dictated lists typed into Markdown apps came out as "2. 2.".
  That overrides pattern P-7 on purpose: the property initializer is true, so a document without the key reads as on;
  the converter reads only a JSON `false` as off; and `AppAwareFormattingRollout`, at startup beside
  `FoundryDemotionReset`, turns a stored off on once (gate `HasTurnedOnAppAwareFormatting`), since every earlier build
  saved off for everyone and off cannot be told apart from a choice. After that the user's off stands. An older build
  that drops the key hands back a document that reads as on again. `DefaultTextFormat` starts Plain. Off ignores all
  new format and delivery overrides and preserves the old profile writing-style and newline behavior. On uses
  `AppProfileMatcher`'s first match; `AppProfile.TextFormat` null inherits the default, and nullable `InjectionMethod`
  and `ShiftEnterLineBreaks` inherit their legacy globals. Without a matching profile, known Markdown-aware desktop
  apps (`DictationFormatPlan.BuiltInFormat`: `MarkdownProcesses`, such as `github`, `claude`, `Code` and `Obsidian`,
  and `FormattedMarkdownProcesses`, `ms-teams`, `Teams`, `copilotapp` and `ChatGPT`) default to `MarkdownSource`, or
  `MarkdownWithFormatting` for the second list, and `ClipboardPaste` when line breaks are kept, so multi-line lists
  paste as a unit instead of triggering `Shift+Enter` list auto-continuation (`- - `, `2. 2.`); other unmatched apps
  stay Plain. Such a paste keeps
  the whole clipboard (`DictationFormatPlan.KeepsWholeClipboard`, see "Clipboard paste"), because a screenshot or
  formatted text on the clipboard used to make the borrow refuse and the dictation was typed, list markers doubled.
  This never enables AI cleanup or changes a prompt.
- **A preference is not editor certification.** No website, title, control or field snooping, no password or IME
  safety claim, and no same-window field/tab detection. Teams, Copilot and Scout composers still need manual delivery
  checks. Use `InjectionTextFormatter` for terminal decisions, not another process list. Save validation blocks known
  Markdown-source/one-line conflicts, including stock AlwaysFlatten presets. At runtime a new inherited conflict
  refuses all new preferences before selecting Plain with the legacy delivery and an explicit
  `MarkdownNewlineConflict` notice/code. It never silently changes a preset.
- **Markdown with formatting (approved by the maintainer 2026-11-04).** `DictationTextFormat.MarkdownWithFormatting`
  pastes exactly what `MarkdownSource` pastes and adds an HTML rendering of R as the clipboard's "HTML Format"
  (`DictationFormatPlan.ClipboardHtml`, `MarkdownClipboardHtml`, encoded by `ClipboardHtmlFormat`). Measured by pasting
  one test document into each app (2026-11-04): Teams showed pasted Markdown literally and turned the HTML into real
  lists, emphasis, links, code blocks and tables; Microsoft Copilot (`copilotapp`) half-converted pasted Markdown and ran
  a fenced code block into the lines after it, while the HTML lost no line; Codex (`ChatGPT`) kept Markdown literal and
  formatted the HTML; Scout ignores the HTML (its box is plain text); the GitHub Copilot app converts pasted Markdown
  fully and, given both, takes the HTML, which loses task boxes and a code block's language, so `github` stays
  `MarkdownSource`. Claude, Outlook, Word, PowerPoint and Grok Bot were not measured and stay as they were. RTF was
  ignored by Codex; none is made. The renderer is Markdig (BSD-2-Clause) with raw HTML off and the backslash-escape and
  entity parsers removed, so a dictated `C:\Users\me\.config`, `&copy;` or `<script>` reads as typed; a single newline
  is a `<br>`; text with no Markdown structure (plain prose, with or without a bare web address) or with a link
  reference definition (which renders as nothing) gets no HTML, so it pastes as before. `MarkdownClipboardHtmlTests`
  pins those rules and the parser list across a Markdig bump. The HTML is made from R before the space is added, never
  kept anywhere, and only for a paste: a typed delivery, a refused paste's fallback and a remote client type the
  Markdown. The borrow writes it in the same open session right after the text and before the privacy marks and the
  receipt, best effort (`ClipboardLease.HtmlPlaced`): a failed HTML write still pastes the text. The paste log line adds
  two booleans, formatted copy asked and placed, never the HTML. Older builds read the saved name as Plain
  (`FormattingJson`); this enum is not one of the legacy enums the next bullet warns about.
- **Excel stays on one line under Automatic.** `InjectionTextFormatter.ShouldFlatten` flattens `EXCEL` under
  `SmartFlatten` as it does terminals (`IsSingleLineCellProcess`): Excel's Shift+Enter "completes a cell entry and
  selects the cell above", so a typed multi-line dictation wrote each line over the cell above, and a pasted one filled
  the rows below. The Documents preset no longer lists Excel; profiles added from it earlier keep their list.
- **P, R and T.** `DictationFormatPlan` is immutable and captured inside the admitted recording factory, alongside the
  existing settings, target and vocabulary. P is the actual postprocessed text; every format's text is an identity
  rendering, and `MarkdownWithFormatting`'s HTML is a second rendering of R on the clipboard only. `Represent` applies only the existing target newline handling to obtain R. FinalText,
  Recorded and the recovery copy are R; history and Dictated receive R only on insertion success. T is
  `DictationInsertion.TextToType(R, AddSpaceAfterDictation)`, and only the injector receives it. Paste refusal types the
  same T, without recomputing R. Remote typing-only and the HWND focus guards are unchanged.
- **Do not reconstruct meaning.** Keep literal code, URLs, punctuation, Unicode, ASCII markers and supplied line
  boundaries, not inferred lists, renumbering, links or generated fences. Cleanup's existing fence stripping, dash
  normalization, inaccuracies and chunk-space joins still happen before P. The HTML copy renders the Markdown the text
  already holds; it infers nothing. No RTF payload, CSS mode, second LLM rewrite, voice-format commands or literal
  AI/dictionary/snippet bypass is shipped.
- **Saved fields and downgrade behavior.** Only ordinary Save/SaveBundle JSON, no schema change or library byte patch.
  The new properties have property-specific tolerant converters: unknown explicit formats become Plain, malformed
  delivery overrides inherit, and only a JSON true opts in. Old readers ignore missing/new fields; an old re-save can
  discard these choices. A reader that recognizes an enum property but not a future string name can still reject it,
  so never add new tokens to the legacy enums. Carry each new field through clones, normalization, presets, builders,
  rows, loaded/submitted snapshots, dirty tracking, DraftSnapshot, the preflight copy and vocabulary acknowledgement.
- **Plain once is a transient Core owner.** DI registers one `PlainTextOnce`, with a 60-second injectable TimeProvider
  deadline. Only the admitted capture factory consumes it; refused presses do nothing. Consumption notification is
  published after the lifecycle gate is released. The tray's native check action arms/cancels, shows an armed tooltip
  and clearing reasons, and checks revisions against Current before showing a delayed notice. Expiry, cancellation and
  shutdown clear it. Nothing is persisted or added to hotkey callbacks. Plain once still keeps existing source markers
  and runs the usual recognition, cleanup, dictionary and snippet path.
- **Validation.** `AppAwareFormattingTests` freezes df474f2a's matcher/newline oracle and compares output code units and
  delivery preferences with the master off. `LiteralFormattingDeliveryTests` compares actual production injection over
  scripted boundaries, with long/multichunk source, paste refusal, remote typing and focus/cancellation. The one-shot
  tests use a manual clock and the real lifecycle admission; UI/source/search/draft tests cover propagation without a
  live app. A Settings runtime/text-size probe, real editor delivery and Arm64 remain separate manual gates.
  The macOS port mirrors it in `macos/Scribe/Sources/Scribe/DictationFormatPlan.swift` (bundle identifiers for the
  built-in apps, Plain text once in the menu bar menu, Excel on one line), with `MarkdownPasteboardHTML.swift` in
  place of Markdig and no per-profile typing method or Shift+Enter override, since the Mac has no typing method
  setting; a change here should check that port and its `PORTING-PLAN.md` rows.

## Text insertion: the space after a dictation (read before touching DictationInsertion)

- **Only the target gets the space, and one place adds it.** With `AppSettings.AddSpaceAfterDictation` on (the default,
  issue #78), `DictationInsertion.Insert` types the dictation followed by one space, unless the text is empty or already
  ends in white space (any `char.IsWhiteSpace`: a space, a tab, a line break, a no-break space and every other Unicode
  space), so a snippet ending in a line break gets nothing. It keeps the text for recovery first, as dictated, then
  checks cancellation, then types. The controller inserts through nothing else: it hands history, the `Dictated` event
  and Try dictation's report `DictationInsertionResult.Recorded`, and the spaced text (`DictationInsertionResult.Typed`)
  is internal to Core, so the shell cannot give it to anything that keeps text. History, the tray's recent dictations,
  the recovery notice's copy, quick add, usage insights and learning from history never see the space; Try dictation's
  typing step says when one was typed (`InjectionMethodLabel.Describe`). `DictationInsertionTests` drives every insertion path (typing, the
  clipboard paste, its typing fallback, a standard edit control) through the real `TextInjector` and pins the controller
  by source.
- **The space comes after everything else.** AI cleanup and its guards, the dash normalizer, the dictionary and
  snippets, and the line-break handling for the target all run first. Flattening trims the text for a single-line
  target, so the space has to follow it: a terminal, or a profile that flattens, still gets the space. Both hotkeys,
  hold and toggle, and the silence auto-stop insert the same way, and a dictation that inserts nothing inserts no space.
  A partial insertion counts the space as due, so a stall on the final space reports the insertion incomplete and raises
  the recovery notice.
- **A paste never carries a trailing space; it is typed after the paste** (`TextInjector.SplitTrailingSpaces`). The
  injector pastes the text without its final run of U+0020 and, once the paste has settled and the user's clipboard is
  back, types those spaces with the usual focus check; a space that does not arrive leaves the insertion incomplete
  (`SpaceAfterPasteIncompleteError`). Every pasted dictation into Teams, the GitHub Copilot app and the Copilot app from
  October 29 to November 4, 2026 logged `space added after it: True`, yet the space was often missing there: an editor whose own paste
  handling inserts the text as it is leaves an ordinary space at the end of a paragraph, which Chromium neither shows
  nor keeps (measured in Chromium 152: the next insertion gave "Hello world.Next."), while a typed space goes through
  the editor's typing path. A tab or line break is never split off (typed, it would move focus or press Enter), and a
  refused paste still types the whole text, space included. The trace tag `inject.spaces_after_paste` counts them.
- **On for every install, so the default is the property initializer**, the opposite of the first-run opt-ins of
  pattern P-7: a document written before the key existed reads as on, and an older build, which ignores the key and
  leaves it out of a document it saves, hands back a document that reads as on again. It is a whole-document setting
  (Save applies it, Cancel discards it), not a tray one, so the external-intent rules do not apply. The session banner
  logs it as `spaceAfter=True|False` and the insertion line says whether a space was added; neither carries any text.

## Clipboard paste (read before touching ClipboardBorrower)

- **Every nonempty clipboard borrow probes its owner before reading.** Plain text and whole-clipboard
  snapshots use the same bounded WM_NULL check (250 ms). An owner that does not answer leaves the
  clipboard untouched and the dictation is typed instead. This can refuse text already in memory,
  and it cannot prevent an owner from hanging after the check.
- **Unconfirmed insertion is not refusal.** A standard edit control can apply EM_REPLACESEL before
  its parent notification times out. `StandardEditInsertion.Unconfirmed` therefore leaves the
  dictation copyable and reports failure, never resending the full text by typing or paste. Only a
  definite refusal permits fallback. A SendInput resend after a retry sleep checks focus again
  immediately before sending content; the key-ups that end Scribe's own Shift or Ctrl chord still
  go out even after focus moves.
  `DictationProblemReport.ForFailedInsertion` maps unconfirmed delivery to a notice asking the user
  to check the app before copying, with no copy-on-click action. `PillOutcome.Of` shows no outcome
  for it, since neither "Nothing typed" nor a successful insertion is established.
- **Only state read while Scribe holds the clipboard authorizes a paste or a restore.** OpenClipboard
  keeps other applications out only while it is open, so a sequence number read after CloseClipboard may
  already belong to another application's copy. `ClipboardBorrower` trusts the number it read while
  holding the clipboard right after its own last write, or, once that number has moved, its receipt (16
  random bytes in a registered format only Scribe writes) plus the exact text, both checked under the
  lock. `Confirm` opens the clipboard to check the receipt whenever the number has moved, so a copy
  another application makes before that check is caught: no Ctrl+V is sent and the dictation is typed
  instead. A copy made after the check and before the target reads the clipboard cannot be seen;
  closing that gap would mean holding the clipboard across Ctrl+V, which blocks the target's own read.
  The number read right after the release is only logged, as "close moved sequence".
- **Every lease has a receipt.** A borrow whose receipt cannot be written is undone in the same open
  session (the snapshot is put back) and reported as `ClipboardBorrowStatus.ReceiptFailed`; the injector
  reports `PasteDelivery.ReceiptFailed`, logged at Warning, and types the text instead. There is no
  degraded mode that trusts sequence numbers alone.
- **By default a borrow keeps plain text only; a formatting paste keeps the whole clipboard.** A clipboard holding
  more than plain text (an image, files, formatted text: `HasNonTextContent`) is refused, untouched, and the
  dictation is typed, so the user's content survives. `TryBorrow(text, keepWholeClipboard: true)`, which only
  `DictationFormatPlan.KeepsWholeClipboard` (either Markdown format, pasted) asks for, copies every format in the same
  open session instead (`TryKeepWholeClipboard`) and restores them all by the same receipt rule, in the order Windows
  listed them, marked private like a restored text. It skips what Windows synthesizes (the first of each text,
  device-independent bitmap and metafile family listed is the one placed; CF_BITMAP and CF_PALETTE come from the
  bitmap) and Scribe's own markers and receipt, copies enhanced metafiles as bits, and refuses, untouched, owner-drawn
  and CF_DSP formats, the private range, a picture metafile or bitmap handle with nothing to rebuild it from, an
  unreadable format, more than `MaxKeptBytes` (128 MB) and an owner that does not answer a WM_NULL within 250 ms:
  reading a format the owner renders on request sends WM_RENDERFORMAT and waits, with no documented bound, while
  Scribe holds everyone's clipboard. Reading such a format still makes its owner render it, and a "live" copy (an Office
  or Excel copy that keeps a link to its source) comes back as a static one. Delayed rendering of Scribe's own write,
  which would tell exactly when the target reads it, needs an owner window; the clipboard is opened with a NULL owner
  (see `Win32Clipboard`'s remarks), so the restore still waits `PasteSettleDelayMs`. `WholeClipboardBorrowTests` pins
  the rules on the fake; `Win32ClipboardTests` round-trips an image and HTML on the CI runners only (it replaces the
  clipboard). A `MarkdownWithFormatting` paste also writes its "HTML Format" copy in that session (see "App-aware
  formatting"); the receipt check and the restore never look at it, and `EmptyClipboard` in the restore frees it.
- The paste log line carries enum names, counts and booleans only: nothing of the clipboard's content,
  length or format names (for a whole-clipboard borrow, whether it was asked and how many formats it kept).
- **A Remote Desktop or virtual machine client never reaches this path**: it is always typed into (see "Typing into a
  Remote Desktop or virtual machine session" below), because a remote session reads a pasted clipboard only when it
  pastes, which can be after the restore.

## Typing into a Remote Desktop or virtual machine session (read before touching TextInjector's pace or key events)

- **Which targets are remote clients is a curated list** (`RemoteClientProcesses`, pure, by process name, like
  `InjectionTextFormatter.IsTerminalProcess`): mstsc, msrdc (the Remote Desktop client for Windows and the Windows App,
  whose session windows belong to msrdc), RDCMan and vmconnect (both host the Remote Desktop control), vmware, vmplayer,
  vmware-view and vmware-remotemks, VirtualBoxVM, wfica32 and CDViewer. Add a name only with evidence that its window
  forwards the local keyboard into another machine; `RemoteClientProcessesTests` holds the expected list by hand.
- **Every VK-based event Scribe injects carries a real scan code** (`KeyScanCodes`): text insertion's Shift, Return, Ctrl
  and V (`InjectionKeys`, read once per insertion from the foreground window's layout through
  `IInjectionPlatform.ScanCodeOf`), and the leaked-key repair's key-ups (`NativeMethods.MarkedKeyEvent`). Remote clients
  forward keys by scan code ([MS-RDPBCGR]: a keyboard event's keyCode is "the scancode of the key"), so with wScan 0 a
  remote session received scan code 0 for all of them. The code is `MapVirtualKeyEx` with `MAPVK_VK_TO_VSC_EX`; an 0xE0
  prefix sets `KEYEVENTF_EXTENDEDKEY`, as does the list of keys the repair always sent extended (the navigation keys share
  their scan codes with the keypad); an 0xE1 key (Pause) keeps none. `KEYEVENTF_SCANCODE` is never set, so Windows still
  takes the key from wVk and a local app gets the same keys as before. The watchdog's probe keeps no scan code.
- **Typing into a remote client is paced for the remote session** (`TypingPace`): at most 16 code units per SendInput
  call (`TextInjector.RemoteChunkChars`), requesting a 20 ms wait between batches (`RemoteSettleMs`), with no word-boundary
  backoff, against 50 units and a requested 5 ms wait locally. The precise-local-settle experiment changes only how
  that local wait runs. The user's 0.4.3 log showed 184 characters (368 events) typed
  into msrdc in 99 ms, in four calls of up to 100 events, and the remote input stack wedged about a second later; nothing
  documents a rate a remote session can take, so the remote pace stays far below that burst. The deterministic tests sum
  requested waits: 220 ms for 184 characters (15 ms locally) and 940 ms for 766 (75 ms). These are not measured completion
  times: Windows timer resolution, scheduling, native sends and target processing add time. The events are the same.
  `ChunkLength` never splits a CRLF pair or, for every target, a surrogate pair: a local batch ends one
  unit earlier only where a 50-unit cut would have fallen inside a pair, which it used to (`TypingPaceTests`).
- **The log says what it was, shapes only.** The recording-start line carries `remote=True|False`, and the `text.inject`
  trace carries `inject.remote`, `inject.paste_bypassed`, `inject.batch_units` and `inject.batches` (typing), and the counts
  `inject.line_breaks`, `inject.surrogate_pairs` and `inject.control_chars` (`InjectedTextShape`), all allowlisted in
  `TraceTagPolicy`. With `InputTimings` on, the span also records `inject.native_ms`, `inject.retry_sleep_ms`,
  `inject.settle_ms`, `inject.clipboard_sleep_ms`, `inject.native_calls`, `inject.requested_events`,
  `inject.accepted_events`, `inject.retries` and `inject.max_call_ms`. The separate timing line uses the same snapshot
  returned to the caller and marks `NoInsertion=True` when no worker started, so empty input and pre-worker focus loss
  are distinguishable from a worker that attempted insertion.
  Never the text, never a window title.
- **A remote client is always typed into, never pasted into, whatever the insertion setting** (review round 2, item 6).
  The Remote Desktop clipboard uses delayed rendering ([MS-RDPECLIP]: "The data associated with the Clipboard Format is
  sent only if a paste operation is executed"), so the remote app's paste reads the local clipboard over the connection,
  after its Ctrl+V has crossed it, while Scribe restores the user's clipboard 130 ms after its Ctrl+V
  (`PasteSettleDelayMs`); with real scan codes the Ctrl+V does reach the session, so it could paste what was put back,
  possibly something private, instead of the dictation. So `TextInjector` types whenever `TypingPace.For` gives the remote
  pace, never borrows the clipboard there, and the trace says so (`inject.remote=True`, `inject.paste_bypassed=True`;
  `RemoteInsertionDiagnosticsTests`, `TypingPaceTests`). Every other target keeps the setting's method exactly.
## Storage maintenance (read before touching history or the database)

- **The schema stays at `user_version` 7; never raise it for an additive change** (pattern P-11 in the
  review skill). New columns and indexes are additive and probed on every open in
  `ScribeDatabase.EnsureAdditiveSchema`; builds up to 0.4.2 refuse a higher version at startup, users
  roll back, and the two channels can share one data folder, so any build may open a file a newer one
  wrote. A build that meets a newer `user_version` throws `NewerDatabaseSchemaException`, and the app
  says so and exits instead of hanging. History also checks, and repairs, the newer columns it uses
  (a table rebuilt from a damaged file can come back without them), until it has seen each one: a
  column found, or added by a write that committed, is not probed again by that repository
  (`HistoryRepository`'s schema cache; a repair a rollback undid is not kept). Every open's
  configuration batch (`ScribeDatabase.Configure`) is built once per process (DATA-A-10, no flag:
  `ScribeDatabaseConfigureTextTests` holds both batches to the interpolation each open used to make).
- **Opt-in recordings are stored as 16-bit PCM.** A PCM16 blob opens with a 4-byte header
  (`AudioBlobCodec.Pcm16Magic`) and is marked in `audio_blobs.encoding` (0 is the legacy float32).
  Size things with `AudioBlobCodec.EncodedLength`, which includes the header.
- **Every connection sets `secure_delete=ON`** (`ScribeDatabase.Configure`). The bundled e_sqlite3 is built
  without `SQLITE_SECURE_DELETE` and reads 0, which left a deleted transcript's bytes in its page or a
  freed page. It is per connection, costs one more write of each freed page (as zeros) on delete, and
  does not reach content deleted before it, stale frames in the WAL before a `TRUNCATE` checkpoint, or
  copies outside the file. `SecureDeleteTests` pins both the setting and the bytes on disk. Deleting
  costs about 6.5 ms and one more write per MB freed (measured on the dev box), which is why every bulk
  delete goes in slices: maintenance's retention slices and Clear history's recordings are at most
  `BlobBatchBytes` (8 MB) per transaction, so the WAL needs about one slice of room at a time. One
  recording larger than a slice is still one transaction of its own size (up to the 250 MB cap, about
  1.6 s), since a row cannot be split.
- **A deletion owes a `TRUNCATE` checkpoint.** Deleting or clearing history, deleting a recording, and
  clearing or retiring cleanup failure samples each count a deletion (`StorageMaintenance.NoteDeletion`),
  and the next pass that reaches reclamation truncates the WAL even with nothing worth reclaiming, so
  PRIVACY.md's "at the end of its next pass: normally within a minute" holds. It is heavy work: a pass
  that yields skips it and the pass after the backoff pays it, and a busy checkpoint stays owed.
  PRIVACY.md quotes the trigger delay, the backoff, `MaxQuickReclaimRetries` and the hourly interval,
  and `CleanupDisclosureTests` pins them, so change the text with the numbers. Dictionary, snippet and
  profile deletions owe nothing, and PRIVACY.md says so. `StorageMaintenanceWalTests` reads the WAL
  after real passes. `HistoryRepository.PruneOlderThan` counts no deletion either: production retention
  never calls it (maintenance deletes through `DeleteEntriesOlderThan` and counts that itself), only the
  soak harness does, so nothing PRIVACY.md describes may be routed through it without counting.
- **Deleted history is announced after the commit, and nothing on the delete path waits for it.**
  `HistoryRepository`'s `Delete`, `Clear`, `DeleteEntriesOlderThan` and `PruneOlderThan` publish a `HistoryDeletion`
  through `HistoryDeletionNotifier` right after their SQL commit: a lock-free enqueue, still inside the write scope, so no
  history write commits in between. The notifier delivers on its own task, in order and outside the write gate, and
  logs by shape and swallows a subscriber that throws, so a slow or failing subscriber never reaches the delete path or
  the history writer's thread. Subscribers (the tray's recent dictations, Add to dictionary) only update memory or post
  to their window's dispatcher; none calls the repository or waits on the UI thread. Publishing is not
  `StorageMaintenance.NoteDeletion`: the checkpoint accounting above is unchanged, and `PruneOlderThan` still counts no
  deletion.
- **The close only tries to empty the WAL.** `ScribeDatabase.Dispose` runs a final `TRUNCATE` checkpoint
  and, once the pool is cleared, logs its result row's shape (the outcome, SQLite's page counts, and
  whether the file outlived the close). It skips the checkpoint when the write gate cannot be had within
  `ShutdownGateTimeout` (3 s); SQLite reports it busy and leaves the log in place when another connection
  is still using the log once the busy timeout runs out (sqlite.org, `PRAGMA wal_checkpoint`); and SQLite
  folds the log in and deletes it only when the last connection closes (sqlite.org, `wal.html`), which a
  connection still open elsewhere prevents. PRIVACY.md therefore says Scribe tries to empty the log when
  it closes normally, and that contention or a failed checkpoint can leave earlier copies until the log
  is next emptied. `ShutdownCheckpointTests` reads the files after each kind of close; never make the
  close wait longer to turn that into a promise.
- **`StorageMaintenance` owns all retention**: history text follows the retention setting (90 days by
  default), recordings at most 7 days and 250 MB, oldest first, cleanup failure samples 7 days, and
  damaged-copy files 14 days after they are first seen, except that the newest damaged copy is never
  deleted. The cap is re-checked inside each deletion slice's transaction.
- **When and how it runs:** 30 s after startup, hourly, and 10 s after audio is stored, history is
  deleted or the cleanup failure samples are cleared. Deletions go in slices of at most 8 MB per
  transaction, and free pages come back through `incremental_vacuum` in 4 MB steps and a closing
  `TRUNCATE` checkpoint. Other writers, settings aside (below), take `ScribeDatabase.EnterWriteScope`
  (bounded at 2 minutes), never across an await, and a writer waiting on the gate interrupts a
  preemptible `VACUUM` or incremental step.
- **Settings writes never take the maintenance write gate.** They ask maintenance to yield instead, and
  every read-modify-write goes through `ISettingsRepository.Update`. Yields are sticky, enforced by a
  SQLite progress handler, and each consecutive yield doubles the wait before heavy work returns, from
  2 minutes up to the hourly interval.
- **The one-time compaction (conversion plus `VACUUM`) runs only when the app is idle** (no dictation in
  flight, Settings and quick add closed), the database has been quiet for 2 minutes and no foreground
  scope is open. Its free-space check is sized on live pages, not the file size.
- UI-thread work that touches the database opens `StorageMaintenance.EnterForegroundWork()` for its
  duration (History learning, quick add, Settings). A session that starts without the user's saved
  settings calls `KeepAllTextThisSession()`, so it deletes no history text.

## Settings document (read before touching SettingsRepository)

- **A lost document stays lost until the user saves.** A repair records the loss (the
  `app_settings_lost` row) before it recovers a single row, and withdraws it only once a readable
  document is back, so no crash or failure can leave recovered history in a database whose next start
  reads as a first run and applies the default retention. If the record cannot be written, the repair
  recovers nothing and every row stays in the damaged copy. Loss is judged by the document itself, not
  by how many settings rows came back.
- **Until a full Save stores a readable document, `LastLoadFailed` stays true.**
  `SettingsRepository.StartsWithoutSavedSettings` answers it at startup, before anything writes the
  document. The session then runs on defaults and keeps all history text, startup skips the migrations
  that save the whole document (each also checks the read it makes itself) and the Start with Windows
  reconcile, `Update` refuses to change the document, and the tray AI toggle and the Start with Windows
  switch are refused with `SavedSettingsNotice`. The tray says what a repair actually recovered
  (`DatabaseRepairNotice`).
- **One in-process lock orders every settings write.** `Save`, `SaveBundle` and both kinds of `Update`
  each run whole under it: BEGIN IMMEDIATE, the reads they decide by, the write, COMMIT and the
  bookkeeping after it. The IMMEDIATE transaction excludes other connections; the lock fixes the order
  of this process's writers whatever SQLite does with its own lock. It does not merge documents: two
  callers that each loaded the document and then save the whole of it still write last-wins for every
  field, which is why read-modify-write callers go through `Update`, and why the AI switch has its own
  intent ordering below. Settings writes still never take the maintenance write gate.
- **Library state has its own commit, which never writes the editing document.**
  `ISettingsRepository.CommitLibraryState` runs whole under the same lock with BEGIN IMMEDIATE and never takes the
  maintenance write gate. It checks the library generation, writes the library rows and, only when the payload changes
  the enabled list, patches that one list in the stored document, refusing before it writes anything when that document
  is missing, lost or unreadable. The library service's adoption and wrappers commit through it, and so do a word pack
  Save's reference repairs (`WordPackSaveProtocol`), never `SaveBundle(_settings, ...)`: a settlement that runs after a
  failed Save must never store that Save's unsaved fields.
- **The AI switch invariant.** The newest intent for the AI cleanup switch wins, ordered by when the
  user made it, from the tray or in the Settings window, and a whole-document save never writes over a
  stored value its window neither showed nor changed. A tray change takes a revision
  (`ExternalSwitchSync.NextRevision`) and goes through the checked
  `Update(mutate, revision, out superseded)`. A save passes its window's newest intent as
  `SaveBundle(..., aiCleanupIntent)`, which supersedes every tray change up to it, and a save with none
  keeps the stored value and hands it back to the window. So does a save whose intent is older than the
  newest a committed write carried for that setting (the repository records, after each commit, a save's
  intent and a tray change's own revision, per setting): its window captured the intent before a newer
  change committed, as when a Save waits for a confirmation while the tray changes the switch, so the value
  it carries is the older choice. Dictation and the tray always apply the
  settings as stored, never the value the tray asked for.
- **A Settings Save can wait behind another settings write.** It runs on the dispatcher and takes the
  same lock, so the window can wait out a write that holds it, including one in SQLite's busy wait:
  about two busy timeouts (2 x 10 s) in the worst case, when another process holds the database.
- **Only the Save that stored the window's document applies it, and it applies the settings as stored.**
  `SettingsWindow._settings` is the
  editing document: Save writes every field onto it before `SaveBundle`, and a Save that fails leaves them
  all there, a picked AI cleanup provider among them, while dictation keeps running on what is stored. A
  tray change is adopted into it at once, before its own write has stored it, and that write can still fail.
  So nothing applies `_settings`, the successful Save included: the word pack protocol applies only after it
  awaits the library completion and any reference repairs, and applying the document then would put an
  unstored tray choice live and leave the tray's rollback reading it back from the controller. The Save
  applies through `StoredSettingsReapply`, which applies the settings as
  stored, or, while `LastLoadFailed`, applies none and has the controller rebuild only the vocabulary
  (`DictationController.ReloadVocabulary`, a new generation from the committed library vocabulary and the stored
  dictionary), because the defaults standing in are no more the user's choice. And the protocol applies them
  whenever the Save's document committed, whatever became of the word pack work after it (a reference repair
  that could not be prepared or written, an outcome not known yet, a failure after the store), so a stored
  history retention never leaves the old one deleting history. A Save the library completed as applied stored the
  document in the same transaction, so it counts as committed even when the commit call failed after its COMMIT (a hook
  that threw), and its stored settings are applied from that receipt. The settlement of an earlier Save whose outcome
  was unknown applies through the same reapply as a Save does (the window's two settlement callers pass no
  vocabulary-only override), and what applying runs into is not the Save's failure: reading or applying the stored
  settings can fail right after a commit (the SELECT of the stored document, the application, its answer), and then
  the Save is reported by what is known of it (the library's outcome, or "Changes saved, but dictation is still using
  the previous settings", which says settings and not only vocabulary) and the application is owed.
  **The debt has one owner for the process, `SettingsApplicationDebt`**, which the host makes (`App._settingsDebt`) and
  hands to every Settings window, so a window that closes cannot take it along (a retention of forever stored over the old
  seven days kept deleting history until the next Save). It is in memory only: no marker in the settings document, the
  database or a file, and it is gone with the process. It is paid in three ways. Every settlement and every Save pays an
  old debt on its way out, whatever the operation ends in (a settlement that kept nothing, a Save the library did not
  commit, a refusal, a validation error, an exception), unless that operation already applied; a window opening resumes
  it (`Resume`); and the host's own application retries it with no window and no further Save
  (`App.ApplyStoredSettingsInBackground`: `StoredSettingsReapply.ApplyStoredOnly` on the dispatcher, which reads the
  stored settings and applies them and, unlike `Reapply`, never falls back to reloading only the vocabulary when the
  document is unusable, because that would look like success without putting the saved settings into effect).
  Foreground acknowledgements retain the full `StoredSettingsReapplyResult` too: a vocabulary-only recovery keeps
  scalar settings owed even when its vocabulary refresh succeeds. They await that refresh before reporting the scalar
  application failure, without replacing an actionable word pack failure with a vocabulary-only warning; the host gets
  one shape-only Apply failure. Opening another window does not restart an active
  wait or reset its attempt budget. The retry is
  single flight, bounded to one wait of `SettingsApplicationDebt.DefaultRetryDelays` (2 s, 10 s, 30 s, 2 min, 10 min)
  before each attempt, a `Task.Delay` on the owner's `TimeProvider` that settling the debt, raising it again or shutdown
  cuts short: no polling timer, nothing waits for it, and `OnExit` disposes it first, so quitting is never held by it.
  Once its attempts are used up the debt stays owed, and the next raise, window or Save starts again. An application
  that began before the newest raise cannot settle it (`Begin`, `Settle`): it may have read the document before the Save
  that raised the debt committed it. A failure after a commit reaches the host only through
  `SettingsApplicationDebt.Report`, whose sink logs `FailureShape.Describe` and cannot throw into the Save or the retry
  (`App.ReportSettingsApplicationFailure`). The debt never blocks a new Save. The Save also stores a frozen copy of the
  editing document (`SaveCandidate.Freeze`, taken when the request is built, before the library preparation awaits):
  a tray change adopted into `_settings` meanwhile is the tray's own write to store, or its own failure to roll back,
  so the Save stores the copy under the intents it froze, takes the baseline of its change tracker from it, and
  `SaveCandidate.Settle` hands the editing document only what the store kept for a setting the window holds no newer
  intent for. A Save that went through its preflight freezes what the preflight captured
  (`SaveCandidate.FreezePreflight`: the AI cleanup switch and the microphone with the intents the preflight carries,
  everything else from the editing document), and the window's copy of the preflight over `_settings` skips the settings
  the tray can change (`CopySettings`, `SaveCandidate.IsExternal`): the preflight waits for confirmations, a Start with
  Windows change and an earlier settlement before the Save freezes, and a newer tray choice adopted in that wait used to
  be put back by the copy, leaving the editing document stale even when the Save stopped without storing anything. The
  Usage page's Add used to apply
  `_settings` to reload the post-processor, which after a failed Save moved AI cleanup, and every later dictation, to
  the provider nobody saved.
  `StoredSettingsReapplyTests` drives that failed Save and the Add through a real repository and cleanup
  service; `CleanupDisclosureTests.Only_the_save_that_stored_the_window_s_document_applies_it` pins the
  window; `SaveCandidateTests` and `WordPackSaveProtocolTests` (`Family6`, `Family7`, `T08`, `T10`, `T12`) the candidate and
  the debt, `SettingsApplicationDebtTests` the owner on a clock the test owns, `SettingsApplicationDebtRealStoreTests` the
  closed-window retry over the real settings store, `SettingsApplicationDebtSourceTests` the host's wiring,
  `SettingsSavePreflightWindowTests` the real window saving while a tray choice arrives, and
  `WordPackSaveRealStoreTests` the protocol over the real library service. The macOS port has no such owner, so its
  `PORTING-PLAN.md` rows may be stale.
- **The library vocabulary is the committed one, never the stored document.** Every dictation's vocabulary generation
  is built from one `ILibraryVocabularySource.Current` snapshot (the library service's committed vocabulary) and one
  read of the personal dictionary, so no consumer re-reads the stored document per request, and a dictionary-only
  reload keeps the library vocabulary. Release 0.4.4 passed the ids of the settings in use
  (`IDictionaryLibraryService.GetEnabledLibraryEntries(ids)`, `ITextPostProcessor.Reload(ids)`) for the same reason:
  a document that turns unreadable mid-session reads as the defaults, which switched the user's libraries off and
  the default AI libraries on and sent their terms to a remote provider. That seam now serves only the
  post-processor's legacy reload and the usage report's path for a library service that is not a vocabulary source;
  quick add's conflict check reads the committed `Current.Entries`, and the usage report one `Current` snapshot with
  its scope. A post-processor no owner has given a selection falls back to the parameterless
  `GetEnabledLibraryEntries()`, which is `Current.Entries`: on defaults, what a surviving state row enables, or
  nothing. `LibrarySelectionInUseTests` pins both guarantees through the real library service and post-processor,
  and the callers by source.
- **A Save can write its dictionary and snippet rows with fewer statements, never different ones** (off by
  default). `PerfFlags.ReuseSaveCommands` (DATA-A-03) prepares one DELETE, INSERT and UPDATE per save (and per
  `AddRange`, `SeedIfEmpty` and `DisableUnmodifiedEntries`) and rebinds them, same statements, order and
  parameter types. `PerfFlags.DictionaryDiffSave` (DATA-O-07, on the same reused commands) also leaves out a
  dictionary UPDATE only when the row it names already holds exactly what it would write: the stored bytes and
  storage class of both texts and the stored integers of both flags, compared with what binding the entry
  writes, so a flag stored as 2 is still rewritten as 1. Rows are compared as the save changes them (an id
  listed twice ends with its last entry), and an id the inventory does not hold is always written, since a row
  inserted earlier in the same save may carry it. The bytes compared are UTF-8, so the skipping applies only to a
  database whose `PRAGMA encoding` is UTF-8; a UTF-16 database (SQLite and Scribe accept one) keeps every reused
  UPDATE, because a UTF-16 stored text can have the very bytes another text has in UTF-8. `SaveCommandsEquivalenceTests`
  runs twin databases each way, in all three encodings, today's path the oracle, over those counterexamples and a
  seeded random corpus, failure codes included.

## Dictionary libraries: order and precedence (read before touching library order)

- **What the list shows and what wins are separate.** The Word packs tab (the Libraries page until 0.4.4) lists built-in
  and custom packs in one A to Z list (`LibraryOrdering`: `CompareInfo` of the current culture with
  `IgnoreCase | NumericOrdering`, then ordinal name, then ordinal id), with the ordering captured when the tab loads, the
  source ("Built-in" or "Imported", `WordPackUiText.Source`) under each name, no sortable column, and no row that moves
  when its box is ticked. Which library supplies
  a spoken form is `LibraryPrecedence`: the built-ins in the frozen `BuiltInOrder`, then custom libraries by file
  name. Never derive a winner from the list's order.
- **The frozen list.** `BuiltInOrder` is the order 0.4.3 composed the built-ins in (category, then name), frozen as
  ids so that a rename or a new category moves nothing. It decides which built-in supplies a spoken form two of them
  share and which terms fill a default install's 80 on-device glossary slots, so never reorder it or remove an id.
  Append a new built-in at the end of it and of `tests/fixtures/libraries/built-in-precedence.json`. A built-in that
  stops shipping keeps its id in the order and is added to `RetiredBuiltInIds` (and the fixture's "retired"), the only
  way a listed id may be missing from the shipped libraries. `LibraryPrecedenceTests` fails until every shipped id
  appears exactly once, every other listed id is retired, the catalog follows the order with the retired ids left
  out, and the C# lists agree with the fixture.
- **Custom libraries compare as file names**, not bare ids: their physical file name (`DictionaryLibrary.FileName`,
  which is `id + ".csv"` for every custom library except a hand-placed file whose logical id was remapped away from a
  built-in id, which keeps ranking by its own name). The loader has always read them in file-name order, and '-' sorts
  before '.', so "team-terms-2.csv", the file a second import of the same library gets, comes before "team-terms.csv";
  comparing bare ids would swap which of the two wins.
- **Every consumer orders for itself.** `GetLibraries()` returns precedence order, and `ComposeLibraries`,
  `DictionaryLibraryOverlapAnalyzer.Coverage` (the Dictionary page's badges), `AnalyzeEnabledLibraries` (the Save
  prompt) and `LibrarySwitchOffCopy` apply it to whatever order they are given. The glossary hint (`GlossaryHint`)
  is the exception by design: it takes entries, not libraries, and a flattened list has no library of origin left to
  order by, so the window hands it `ComposeLibraries` over `LibraryPrecedence.Enabled` and the hint never reorders
  them. The window saves the enabled ids in precedence order, never in display order (and, while the old window is
  contained, see Word packs, hands the cleanup scan no library). `LibraryOrderInvariantTests` hands the Core calls
  display, reversed and random orders.
- **The cleanup switches a library off only when that cannot change what dictation writes.** `LibrarySwitchOffCopy`
  decides which libraries the dictionary cleanup switches off and which still-used terms it copies into the dictionary
  first. A library that would go off is switched off only if none of its enabled rows, used or not, overlaps a rule
  that stays in effect (an enabled dictionary row, or an enabled row of a library that stays on) or a copy from
  another library, none of its own copies folds to the same text as another, and no row of it that goes (an enabled
  row it does not copy, a blocked copy included) meets a rule that stays in effect, a row it copies, a copy from
  another library or a row of a library kept on; it then copies each kept row dictation compiles today. Otherwise it
  is kept on, whole, with every library sharing its id, nothing of it is copied, and the window names it in a notice
  (`DescribeKeptOn`: library names, never terms). Two spoken forms overlap when one, folded by `SpokenFormFold`,
  equals or contains the other, and meet when they overlap or a nonempty proper suffix of one is a proper prefix of
  the other, either way round, whole-word flags ignored. A row that goes must meet nothing that stays because the
  matcher takes the match that starts first, then the longer one: beside a used "k", an unused whole-word "kilo"
  writes "kilogram" where "k" alone writes "Kilo"; beside "bc", an unused "ab" turns "abc" into "Yc" where "bc" alone
  writes "aX"; and the push passes along rules ("abcd" is "YZ" with "ab", "bc" and "cd", and "aXd" without "ab").
  Never trust the review's "unused" to make a meeting safe: history holds text as dictation wrote it, and a row whose
  guard found its written form already in the text keeps that span as it is, so a rule that then edits the text around
  it can erase every trace of it ("c#" writing "C#-code", beside a dictionary that removes "-" and writes "Sharp" for
  "#-code": history says "c#code", and without "c#" the same dictation writes "cSharp"). With nothing met, every rule
  that stays, every copy and every library kept on writes exactly where it wrote, in any text, and where a dropped row
  wrote, the text is left as dictated. Copies of one library may meet one another, since where they start and how long
  they are decide between them before their order does. In practice any shipped library with a term in use is kept on
  (its terms nest, or one ends as another begins), and while the default libraries stay on, every row of every other
  shipped library meets one of theirs, so the cleanup keeps on every other shipped library the review offers. The fold
  is read at run time from the matcher's own regex equivalence (`TextPostProcessor.DictionaryMatchOptions`),
  `OrdinalIgnoreCase` and invariant case mapping, plus dotted and dotless i, and must stay broader than every
  comparison dictation makes: invariant case mapping comes from the operating system and lacks pairs the regex engine
  has (U+0264 with U+A7CB), and `OrdinalIgnoreCase` folds the Greek final sigma and some characters outside the Basic
  Multilingual Plane, which the regex does not. `SpokenFormFoldTests` checks it on every character. Never treat two
  rules as equivalent because the composer gives them one key, and never judge a rule by running it over its own
  spoken form: a substring rule meets text inside words, the guard against expanding a written form meets text already
  written, and rule order breaks ties between rules that match the same text. Which libraries are on before and after
  the switch comes from the Libraries list's rows the way Save stores them, as ids, and the library service applies
  every loaded library with a saved id: a hand-placed file that reuses a built-in's id goes on and off with it, so
  unticking one of the two while the other's row stays ticked switches nothing off, and unticking the last row with
  the id switches both off. The window passes every row and every loaded library, leaves the rows of libraries kept on
  ticked, and Core decides. While the old window is contained (see Word packs) its cleanup does not call it, and the rule
  stands for the Word packs page.
- **Golden outputs.** `tests/fixtures/libraries/composition-golden.txt`, captured from 0.4.3's behaviour, pins the
  winners, the glossary's order, the badges, the Save prompt and finished text for `LibraryFixture`, including a 0.4.3
  quirk kept on purpose: the Save prompt names the first enabled library that lists a spoken form, even in a row
  turned off there. Regenerate it only for a change you mean (`SCRIBE_WRITE_LIBRARY_GOLDEN=1`, then review the diff).
  It also reads shipped data: every built-in's id and name, the shipped rows for four spoken forms, and every shipped
  rule the matcher finds anywhere in a fixture sentence, so a CSV edit can move it; two precondition tests in
  `LibraryCompositionGoldenTests` name the rule when that happens.
- **The macOS port does not follow this yet.** It reads no fixture and keeps its own library order. Stream M1, which
  ports these library changes to macOS, will read `built-in-precedence.json` and sort the list with
  `localizedStandardCompare` and the same two tie-breaks; until it lands, the Dictionary Libraries and Dictionary
  cleanup rows of `macos/PORTING-PLAN.md` are stale, and, as the mono-repo note says, nothing keeps the C# and Swift
  orders in step.
- **One key per library term.** `LibraryTermKey` is 0.4.3's key: a spoken form trimmed (`string.Trim`, the Unicode
  White_Space set), compared `OrdinalIgnoreCase`, with inner white space kept, so an older file's row with a double space
  or a tab inside it keeps 0.4.3's matching and de-duplication and never suppresses a row that matches (review finding
  A10). The editor commits every typed Spoken value in `LibraryTermKey.Normalize`'s form (trimmed, each inner run of white
  space collapsed to one space), so for everything written from now on the key and a collapsing comparison agree. The
  key keeps the spelling it was made from and its `ToString()` shows only the length, so a key handed to a log template
  leaks nothing. The personal dictionary's merge trims and compares case-insensitively too.
  `tests/fixtures/libraries/term-keys.json` pins the key and the commit form for the macOS port to read in stream M1 (it
  reads no fixture yet), including the letters where Swift's `lowercased()` disagrees (the Kelvin sign, capital sharp s,
  final sigma).
- **Library metadata stays readable by 0.4.3.** A managed library file stores its name, category and description as raw
  `# key: value` comment lines, and 0.4.3's CSV reader treats a double quote on them as a quoted field, so an unpaired
  quote hides every row from it. `LibraryMetadata` holds the rule (refuse a typed double quote; a header 0.4.3 reads back
  has an even number of them), checked against `Legacy043LibraryCsv`, a verbatim copy of 0.4.3's reader in the tests.

## Word packs: the library model (read before touching library storage, composition or the editor's deciders)

- **The product calls libraries word packs** ("Word packs" as a title, "word pack" in a sentence, the maintainer's
  decision). Every text the deciders show says so; types, ids, file names, settings keys, log text and the misuse
  exceptions keep "library", and so do release 0.4.4's `Import` and `Remove` wrappers, which the old window shows beside
  its own "library" wording until W2 replaces them. An unnamed import is "Imported word pack"
  (`LibraryNaming.ImportedLibraryBaseName`). Ids follow the unchanged rules and are never derived again: a word pack
  created or imported on the page takes `custom-<slug>` of the name it is made with (`custom-new-word-pack`), and the
  `Import` wrapper keeps release 0.4.4's unprefixed slug (`imported-word-pack`).
- **One service over four pure parts.** `DictionaryLibraryService` is `IDictionaryLibraryService`,
  `ILibraryCatalogStore` and `ILibraryVocabularySource`, one singleton, built by `LibraryServiceParts.Default` from the
  library CSV codec (`LibraryCsvCodec`), the built-in overlay (`BuiltInLibraryOverlay`) and composition and policy
  (`LibraryComposer`), which are singletons in the container too, over `PhysicalLibraryFileSystem`. The editor's deciders
  (`LibraryWorkspace`, `LibraryEditor`, `LibraryImportPlanner`, `LibraryNaming`, `LibraryLayoutPlanner`,
  `SettingsCloseGuard`, `LibrarySearch`, `LibraryTermSort`) are pure and are what the Word packs page drives; their public
  shapes are the Settings redesign's to build on, so a change to one goes through whoever owns that stream. Tests build
  catalogs, drafts and change sets through `InternalsVisibleTo`; the App cannot.
- **Tiers and legacy markers (decision 1, behind `LibraryDecisions`).** Authored rows (custom rows, and edited, pinned,
  added and no-longer-shipped rows of a built-in; an off row supplies no rule) beat shipped rows. A custom row that
  contradicted a built-in at the upgrade carries a legacy marker and competes after the shipped rows until the user
  chooses "Use my spelling", so no replacement winner moves on upgrade. The AI glossary can change: authored terms enter
  the on-device model's 80 slots ahead of shipped ones. `tests/fixtures/libraries/composition-golden.txt` pins both.
- **Built-in edits documents.** `edits\<id>.json`, version 1, hold the user's intent per row (edited, added, pinned, off),
  merged field by field with later shipped versions (a question only where both sides changed a field differently); the
  previous document stays as `<id>.previous.json`. An unreadable or newer document pauses only its built-in, with no rows
  at all: the service never calls `Apply(shipped, null)` for a document that exists, so a term the user turned off never
  comes back. A document another app holds open keeps the content last read, or nothing at a fresh start.
- **A library Save is a journal, and only a whole Settings Save makes one.** `PrepareSave` writes redo images and a
  manifest `journal\g<G>-<id>.manifest.json`; `SaveBundle` with the payload commits generation G
  (`libraries.generation`) with the local state (`libraries.state`) and the file ids (`libraries.file_ids`) in the
  settings transaction; `CompleteSave` installs every file from whatever state it finds, never overwriting what another
  app wrote (that is kept as a new word pack, off, or set aside), and recovery resumes an interrupted one. A Save
  whose outcome was unknown (`CommitUnknown`) is settled by the receipt the library service keeps for that Save
  (`CompleteSave` again, `IWordPackSaveProtocolStore.SettleAsync`: recovery records what it did with the very
  Save's own manifest when it settles it), never by the generation stored when the shell asks, which an adoption after
  recovery moves on (a committed Save would read as superseded and its new word pack be rebased as a second one; a
  discarded Save could read as committed), and which says nothing of whether the Save's files were installed. A manifest
  recovery finished is applied for good (`Applied`, which an adoption that moves the generation on never changes); one it
  discarded, above the stored generation, never committed; one it set aside (a redo image it needs missing or failing its
  hash, another manifest holding its generation, a manifest that cannot be parsed), held for its set-aside, or a Save it
  saw no fate for, installed nothing of the Save and reads as superseded even when the stored generation is its own, so
  the shell keeps the draft's edits and rebases them. A manifest left unresolved because a file waits for release (a
  legitimate state, which keeps the library fenced) is `AppliedAwaitingRelease`, for a Save that was unknown and for one
  completed at once alike, and that receipt names the exact manifest and stays revisable: every later recovery attempt
  revises it by what it did with that manifest (finished: applied; set aside or gone: superseded), so a Save once reported
  as installed on its way is never reported installed after its manifest was set aside (R16b, T17). The status is only
  `AppliedAwaitingRelease` while the catalog read that produced it applies that manifest, and a completion that cannot
  finish a committed Save classifies it from the catalog read it publishes (no second install attempt), so the status and the
  catalog read next agree: a redo image already missing or failing its hash is superseded at once, never marked saved
  against files that hold none of the edit. The receipt and the catalog are still two calls, so a manifest set aside
  between them is seen by the next ask, not by the one already made. The Save protocol therefore asks again once the
  catalog is read, whenever the receipt it holds is only `AppliedAwaitingRelease` (a Save's own completion, a settlement
  and a reference repair alike): the draft is marked saved, or rebased and kept, on that answer and on a catalog read made
  after it if the answer moved (`WordPackSaveProtocol.ConfirmAfterCatalogAsync`), a genuine fence answers
  `AppliedAwaitingRelease` again and stays, and a final receipt is never asked again. The fate
  (`LibraryManifestFate`, `LibraryRecoveryOutcome.Fates`) and the receipts (weak, kept with the Save the shell holds) are in
  memory only, so no schema or file contract carries them; the Swift port keeps its own journal, so its
  `macos/PORTING-PLAN.md` row may be stale. The witness
  `journal\state.witness` is written before the first commit and never deleted. Journal names are parsed whole, never
  globbed (`LibraryJournalNames`). Only `LibraryJournal` and `LibraryInstaller` touch these files.
- **The local state is the truth; the document's list is a projection.** Enabled word packs and AI permission live in
  `libraries.state` by logical id. `EnabledDictionaryLibraryIds` is only the downgrade-safe list older builds read (a
  library kept from AI cleanup, or a hand-placed twin not both on and permitted, is left out), and once a state row exists
  only a library Save or an adoption writes it: `Save`, `Update` and a settings-only `SaveBundle` keep it.
- **The Word packs page stages library state and saves it through the library payload.** Word pack On and AI permission
  live in the library workspace, not in ad hoc settings rows. A Settings Save captures one `LibraryChangeSet`, prepares
  the journal, commits its payload through `SaveBundle`, completes the journal, and calls `MarkSaved` only for a Save
  that stands. A settings-only Save keeps the stored projection unchanged. The overlap review is never part of Save, and
  dictionary cleanup does not switch word packs off or copy their terms into the dictionary.
- **AI permission (decision 2) is bound to content.** Built-ins are on; created, imported, restored and discovered word
  packs off; a duplicate inherits; and custom libraries that existed at the upgrade stay on. A file whose bytes are not
  the accepted ones (changed outside Scribe) loses its permission and is turned off; Scribe records the hash of everything
  it writes in the same commit, and drops the hash of an edits document it removes, so its own writes never read as a
  replacement. A word pack a Save created that another app's file pushed to a new id takes the draft's choices with it at
  the next adoption in the same process; after a restart before that, it is simply a word pack that is off.
- **The vocabulary and its admission point.** `ILibraryVocabularySource.Current` is published after every commit, load
  and recovery that changes it, possibly at the same generation, so a consumer never skips a publication because the
  generation matches. Once a vocabulary is published, `Current` is a lock-free read; before that, its first read loads
  the catalog synchronously (file I/O under the library lock), so it is not I/O-free. That first read is W-V's first
  vocabulary build, on a worker, which the app awaits in `DictationController.PrepareAsync` (at most
  `VocabularyPublisher.StartupDeadline`, 30 s) before the tray and the hotkey; nothing on the dispatcher reads the
  source before it. The first load measured about 4.5 ms at 1,549 terms, 21 ms at 10,000 and 187 ms at 100,000, so the
  deadline needs no change. Dictation takes every library through the publisher (see "Library vocabulary admission"),
  never through release 0.4.4's seam, and every outbound cleanup request is handed over only through `TryHandOff` with
  the scope it was admitted under. Committed content that cannot be read right now is held back (no rows, no hash), and
  dictation runs on the personal dictionary alone until a recovery can read it again: `LibraryRecoveryRetry` asks
  storage maintenance for a pass right away, then again 30 s later doubling to 5 minutes while the hold-back lasts, and
  stops when content is back or shutdown begins. A request maintenance cannot take yet stays owed: the app's first
  publication comes from that first build, before maintenance is resolved and started, so the request is made when
  maintenance's `Start` runs, and the startup pass comes after the 10 s trigger delay rather than the first pass's 30 s.
  `LibraryVocabularyRealSourceTests` runs W-V's publisher, dictation pass and admission point over the library service
  itself: a hold-back and a restoration at the same generation, a dictation that keeps its own generation across a Save,
  a one-off completion under a narrowed scope or a stale recipient, and store=false on the Responses surface.
- **Previews are kept per draft.** `LibraryComposition.Preview` keeps the two most recent previews of each draft in a
  `ConditionalWeakTable` released with the draft, and returns one for the same committed catalog object, budget and enabled
  dictionary entries (equal, in order); the overload that takes a precedence rule composes every time.
  `LibraryPreviewMemoPreconditionTests` pins what this stands on (nothing a draft or catalog reaches can change after
  construction; a composition's lazies are safe to compute concurrently): a new field on any of those types must keep it
  passing. `LibraryCompositionBenchmarks.Preview` measures a fresh composition; `LibraryPreviewMemoBenchmarks` measures
  kept previews (the Hit arms) and a first one (MissNewDraftPreview). Everything a composition exposes is handed out
  through `SharedReadOnlyCollection<T>` or `ReadOnlySet<T>`, so a kept preview cannot be changed by a caller;
  `LibraryCompositionReadOnlyTests` pins it.
- **Formats.** A managed file this version writes carries `# scribe-format: 2` and 0.4.3's raw metadata lines; one without
  the marker is read exactly as 0.4.3 read it. An export is UTF-8 with a byte order mark, quoted metadata and the
  reversible formula guard (`# formula-guard: 1`); an import decodes strictly with an ANSI fallback. Every write is encoded
  before any destination is opened, so a refusal never truncates a file. The personal dictionary's export keeps its
  replacing encoder until the editor refuses ill-formed text there too.
- **Logging.** The library service logs counts, generations, enum names and `FailureShape` text only, never a name, id,
  term, file name or path; `LogPrivacyGuardTests` scans `Core\Libraries`, `Core\Settings`, `Core\Vocabulary`,
  `PostProcessing\DictionaryLibrary*.cs` and `PostProcessing\TextPostProcessor.cs`, and `LogCallScanner` holds the one
  file-failure template.
- **Release gate: no release contains this library model without W-V's vocabulary publication.** Without W-V,
  dictation selected word packs through release 0.4.4's seam (`GetEnabledLibraryEntries(ids)` with the document's
  list, the projection), which left an enabled word pack kept from AI cleanup, or a remapped twin, unapplied on this
  PC, and filtered by the ids its caller passed rather than by the current AI permission, so a word pack whose
  permission was withdrawn since could still reach the glossary until the settings were applied again. W-V (approved at
  a9e0b9e on `win/libraries-wv-r3`) is merged on this line, so dictation follows the committed vocabulary and its
  permission gate. Before any release from a line carrying the integration, check that a9e0b9e is an ancestor of the
  release head too. The Store build's journal (the redirected `LocalCache` folder, native and checked replace) is
  unverified until the desktop gate exercises it.
- **The macOS port does not mirror this yet.** The `macos/PORTING-PLAN.md` rows for dictionary libraries, library CSV
  import and export, and the dictionary cleanup are stale until stream M1, which reads the fixtures under
  `tests/fixtures/libraries/` (`edits/`, `csv/`, `slugs.json`, `term-keys.json`).

## Hotkey defaults and key names (read before touching HotkeyBinding or the hotkey cards)

- **The shipped hotkeys are a first-run default.** `AppSettings.CreateDefault` sets hold Page Down
  (`HotkeyBinding.DefaultDictation`, VK_NEXT 0x22) for dictation with AI cleanup and hold Page Up
  (`DefaultDictationOnly`, VK_PRIOR 0x21) for dictation only, both suppressed. The `Hotkey` initializer and
  `SettingsRepository.Normalize` stay `HotkeyBinding.Legacy` (hold Right Ctrl, what every release up to 0.4.3
  shipped) and `DictationOnlyHotkey` stays null, so a stored document keeps what that install had, keys it never
  wrote included. Never move the new defaults into an initializer (pattern P-7).
- **A session whose saved settings could not be used is not a first run.** `SettingsRepository.Load` returns
  `AppSettings.CreateForExistingInstall()`, `CreateDefault` with the legacy hotkeys, for an unreadable document and
  for one a repair lost, so the key that person presses keeps working and Page Up and Page Down keep reaching their
  other apps. Only a missing `app_settings` row is a first run: an empty or white-space value is an unreadable
  document like any other (`LastLoadFailed`, partial updates refused), in `Load` and `Update` alike. It is never
  kept as the write-once recovery copy, though: it holds nothing to recover and would shut out the next unreadable
  document that does, so a blank copy also gives way to the first one with content.
  `DefaultHotkeyTests` pins each case.
- **Restore default shortcuts** (Settings, Dictation, Shortcuts) stages `DefaultHotkeyRestore.Restore` like any other edit on the
  page: Save applies it and Cancel discards it. It asks nothing first, because it deletes nothing and both rows show
  the result at once. Its notice compares the defaults with the page and with the saved settings, so a second press
  or a double click before Save still says Save applies them, and one that only undoes unsaved edits says so.
- **Keys are named by virtual-key code, never by WPF's `Key.ToString()`.** That enum gives Page Down the alias
  `Next` (Page Up `Prior`, Caps Lock `Capital`, Print Screen `Snapshot`), gives some codes two names that belong to
  different keys (`KanaMode` and `HangulMode` are both 0x15, `KanjiMode` and `HanjaMode` 0x19, and 0xF0 to 0xFD each
  have a Japanese IME (DBE) name and an old terminal key's), and .NET does not promise which name comes back.
  `KeyNames` holds the layout-independent names. A key the table leaves out (punctuation, IME keys) is named by the
  current layout in `HotkeyCapture`: the character it types (`MapVirtualKeyW`, MAPVK_VK_TO_CHAR), else the name
  `GetKeyNameTextW` gives its scan code (MAPVK_VK_TO_VSC_EX, with the extended bit) unless the table gives that name
  to another key (the US layout names the scan code of VK_ABNT_C2 "F15"), else `Key 0xNN`. `HotkeyText.Describe`
  names each key on its own: the table, then the layout, then that key's own part of the stored `DisplayName` unless
  that part is one of the shared WPF names, then its code. So a chord of a known key and one only the stored name can
  name reads "Page Down+Oem1", never "Next+Oem1", and the modifiers always come from the binding. The hook matches
  virtual-key codes and never reads the name.
- **The trade-off is stated in Settings.** While Scribe runs unpaused, Page Up and Page Down pressed on their own
  never reach other apps: documents, web pages and terminals stop paging, and a presentation remote stops changing
  slides, because clickers such as the Logitech R400 are keyboards whose Next and Back buttons send Page Down and Page
  Up, so the hint says to choose other keys if you present. With a modifier or a Narrator key held they do reach other
  apps (see the hook section). The hook reads only the virtual-key code (never `LLKHF_EXTENDED`), so the numeric
  keypad's Page Up and Page Down (9 and 3 with Num Lock off) are the same keys to it, and the hint says so. Letting a
  short tap through would be a change to `ChordStateMachine` with tests of its own, not a tweak, and it waits on the
  maintainer.
- **Mouse buttons are bound like keys, and captured in Core.** Change (the capture button, Set until 0.4.4) records
  keys and the middle, Back and Forward buttons by `HotkeyCaptureSession` (Core, tested): up to two inputs in the
  order they go down, set once all are up,
  the left and right buttons refused with a reason and left their meaning (the window only shows the reason for a
  click on the capture box itself), and a chord recorded with a button first warns that the button still reaches the
  app under the pointer (a chord is swallowed from the input that completes it). Beyond two inputs it records only
  Ctrl, Alt and Shift keys and at most one other input, and builds that as the one input with modifier flags
  ("Ctrl+Shift+F13"), matched on either side of each modifier and for the generic codes injected input can carry; one
  or two inputs stay the exact physical binding every build captured. Only the input that completes a shortcut is
  kept from Windows and the app: its key when the modifiers go down first, as a mouse's software and a person send
  one; with the key first (F13, then Shift, then Ctrl) the key reaches the app whole and the last modifier is kept
  instead, and the capture warns when it records that order. A Windows key is never one of more than two
  inputs: a Windows key Windows sees pressed and released with nothing
  between opens Start. For the same reason a shortcut of Shift with Ctrl or Alt warns
  (`HotkeyCaptureSession.LayoutSwitchWarning`) that its modifiers can still switch the keyboard language or layout;
  sending a masking key, as AutoHotkey does, would remove that and is not done. The Settings window maps its own
  Preview mouse events, and the title bar's `WM_NCMBUTTON*` and `WM_NCXBUTTON*` messages, into it, so a button
  pressed with the pointer anywhere on the window counts, and it marks a recorded button's events handled, so a side
  button's release never becomes a Back or Forward command there. `KeyNames` names them "Middle mouse button",
  "Mouse Back (button 4)" and "Mouse Forward (button 5)", and the capture stores that name, which is what 0.4.3 and
  0.4.2 show for the binding (they show the stored name). Those builds have no mouse hook, so a button binding never
  fires in them; nothing in them throws on it or rejects it.
- **Windows delivers five mouse buttons, so every other button binds as the key it sends.** Microsoft says so:
  "Windows supports mice with up to five buttons" (`WM_XBUTTONDOWN`), the mouse features it supports are "Buttons 1-5"
  and the wheels (keyboard and mouse HID client drivers), the low-level hook and `RAWMOUSE` carry only those
  (`ulRawButtons`: "The Win32 subsystem does not use this member"), and "The system opens all keyboard and mouse
  collections for its exclusive use", so no app reads a mouse's own reports. Raw Input's `RIM_TYPEHID` is for input
  from "some device that is not a keyboard or a mouse", which for a mouse means a vendor-specific collection only its
  vendor's software understands. A button past the fifth therefore reaches Scribe as the keyboard input its software
  or firmware sends: F13 to F24, a media or browser key, or a shortcut with modifiers, each bound, named and swallowed
  like any key (`MouseButtonHotkeyTests`, `HotkeyCaptureSessionTests` and the CI injection tests pin it). Raw Input
  was assessed and left out: it cannot suppress input, needs a window, and has nothing generic to read. The Settings
  hint (`HotkeyCaptureSession.MouseButtonsHint`) says, as the maintainer put it: Middle, Back and Forward buttons bind
  directly; for other mouse buttons, set the button to a key such as F13 in your mouse's software, then press it
  here. It also says a bound button stops doing its job in other apps (Back stops going back) unless pressed with a
  modifier. A release owed to a swallowed press stays swallowed through desktop switches, capture and any rebinding (one
  that leaves no mouse binding keeps the drain-only hook for it), unless Windows shows that button down when it is let
  go, which means a press reached Windows unseen and its release is due; a press or release made while Windows has
  removed the mouse hook, before the next successful renewal, can still reach the app, and so does the release of a
  button held across that time or across a reinstall (the gap dropped its debt: fail-open). The hint's second exception
  says both in one clause: if Windows briefly stops passing input to Scribe, a click made or held while that lasts gets
  through (a reinstall follows Windows removing the keyboard hook, so it is such a time too).
  It says a game that reads the mouse directly may still see a bound button: no Microsoft document says whether a
  press a low-level hook swallows still reaches an app reading Raw Input, and it was not measured (that needs a window),
  so the text promises no more than that. The same holds for a swallowed key.

## Startup (read before touching OnStartup)

- **Everything after the single-instance mutex is guarded.** `OnStartup` takes the mutex and awaits
  `StartAsync`; any exception out of it goes to `AbandonStartup`, which logs it by shape and stack,
  shows `StartupNotices.StartupFailure` (naming the log file when one is being written) and calls `Shutdown`,
  which releases the mutex in `OnExit`. If `Shutdown` itself throws, the process exits anyway. A start
  that failed partway used to leave an invisible process holding the mutex, so every relaunch reported
  Scribe as already running.
- **The deliberate exits keep their own messages.** A database written by a newer Scribe shows "This
  data was created by a newer version of Scribe. Please install the latest version." (from `StartAsync`,
  or from `AbandonStartup` if `NewerDatabaseSchemaException` surfaces anywhere else), and a data folder
  that cannot be created shows its own notice. Both then shut down cleanly.
- **The data layer can be warmed on a worker** (DATA-O-01, `PerfFlags.DataLayerWarmUp`, off by default).
  Right after reading the flags, `StartAsync` starts `DataLayerWarmUp` and never awaits it: the same
  repository code runs once against a throwaway in-memory database (`ScribeDatabase.CreateInMemory`), so
  the banner's settings load, the database's first use on the UI thread, finds SQLite, Microsoft.Data.Sqlite
  and the settings serializer compiled. It touches no file or path, starts nothing that outlives it (no
  `HistoryRepository`), logs nothing and swallows every failure, so it can never reach `AbandonStartup`
  or change what the real database decides (its integrity check, `LastLoadFailed`, the newer-schema
  refusal). The one thing the two share is the SQLite provider's initialization, which `RunOnce` runs
  once per process: a second caller waits until it has returned, and a failed one is not retried, as
  before.
- **The database's first use can start early, on a worker** (DATA-O-05b,
  `PerfFlags.OverlappedIntegrityCheck`, off by default; approval: behaviour). With the flag on,
  `StartAsync` makes the `ScribeDatabase` itself once the paths have settled and the log provider
  exists, hands the container that instance through a factory (so the container still disposes it), and
  calls `InitializeInBackground` before the host is built: the full `quick_check`, any repair, the
  lost-settings record, the WAL decision and the migrations run exactly as the banner's first settings
  load would run them, under the database's own initialization lock, which every `Open` and
  `Initialize` takes, so nothing reads the database before the check has finished, whatever thread
  asks. A failure is kept and thrown to the first caller, as if it had run the initialization, and the
  next call tries again; exit waits for a check in progress; the keep-alive connection holds the
  checked file open, so no other file can take its place before the first use. Its log lines go
  straight to the file provider until the host exists (`StartupLogger`, in Core), and they still come before the
  banner, as the banner's own load put them. A failure the database logs through it is handed on as its shape
  (`FailureShape.DescribeWithStack`, on the lines after the message), never as the exception object, before the host
  exists and after (`StartupLoggerTests`). `ScribeDatabaseBackgroundInitializationTests` compares twin
  damaged files (garbage, a history page, an audio_blobs page, the freelist trunk) checked each way.

## Microphone choice and the Windows default (read before touching capture devices)

- **"Windows default" means the console role.** Windows keeps one default capture endpoint per device role, and the
  communications default (the Sound control panel's "Default Communication Device") can be a different device from
  the one Windows Settings shows under Sound, Input. Scribe used to ask for `Role.Communications` first, so on a machine
  whose defaults differed it recorded from the call device, and a default changed in Windows Settings never reached it,
  restart or not. `DefaultInputDevice.RolePreference` is console, multimedia, communications; keep that order. The
  session banner names the communications default when it is a different device.
- **Nothing about the devices is kept between presses.** `WasapiCaptureDevices` opens a fresh `MMDeviceEnumerator` for
  every operation (the open, the default lookup, the listing) and releases it before returning; a device keeps working
  after its enumerator is released (measured). The one long-lived enumerator is the `InputDeviceWatcher` registration,
  which `EnsureListening` replaces when COM reports the audio service gone (`AudioServiceFailure`), bounded and logged
  once per episode. It is checked whenever a list is shown, and on the recovery interval only while something listens
  for changes (the shell listens only while a Settings window is open).
- **Every list reading shares the watcher's one baseline.** `AudioCaptureService.GetInputDevices` reads through
  `InputDeviceWatcher.Read`, serialized with the watcher's own readings, and whichever reading finds a different picture
  announces it. A baseline the watcher kept for itself swallowed a change that landed before its first reading, so a
  Settings window opened earlier kept the old default.
- **`GetDevice` hands back unplugged, disabled and not present endpoints.** Only an ID Windows does not know fails
  (E_NOTFOUND); creating a capture on such an endpoint then fails at audio client activation with
  AUDCLNT_E_DEVICE_INVALIDATED (both measured). So a chosen microphone's lookup and its capture creation both sit
  inside the fallback to the Windows default. `UnavailableMicrophoneNotice` tells the user once per episode: it is fed
  every committed microphone choice (a different ID ends the episode) and every capture that opened, whatever owned it
  afterwards, with the fallback read from that capture's own start (`RecordingOpen.RequestedDeviceUnavailable`).
- **NAudio 3.0.1 keeps `IMMNotificationClient` and `RegisterEndpointNotificationCallback` internal.** The public route
  is `MMDeviceEnumerator.CreateNotificationClient(useSynchronizationContext: false)`, whose events run on the audio
  worker thread. Microsoft's rules for those callbacks are strict (never block, never register or unregister in one,
  never release an MMDevice API object in one), so the watcher's callback only flips a flag and queues one work item per
  burst; the quiet period, the reading and the event all happen on the thread pool.
- **A tray microphone change follows the AI cleanup switch's intent rules.** `SettingsRepository` keeps one record of
  intent per `ExternalSetting`, a Settings save passes `ExternalIntents`, and the window tracks its side with
  `ExternalChoiceSync<MicrophoneSelection>`. An intent for one setting never supersedes a tray change to the other.

## Overlay architecture (read before touching the pill)

The recording "pill" is a **separate WinUI 3 process**, not a WPF window. This is the
permanent fix for a long‑recurring **"black box / pill disappears"** bug: .NET 10 WPF
`AllowsTransparency` + layered‑window rendering (`UpdateLayeredWindow`, dotnet/wpf #11321)
intermittently painted an opaque black box. WinUI 3 renders through DWM composition
(`SystemBackdropElement`/`TransparentBackdrop`) and sidesteps the legacy layered path.

- The WPF engine drives the overlay one‑way over a **named pipe** via
  `src/Scribe.App/Overlay/OverlayProcessClient.cs` (state changes, outcomes, meter levels, position,
  hide/exit). **Every line is built by `Scribe.Core.Overlay.OverlayPipeProtocol`**, whose verbs the overlay's
  `OverlayIpcServer` parses from literals of its own (it has no Scribe.Core reference). `OverlayPipeProtocolTests`
  holds the overlay's switch to exactly the protocol's verbs, the client to building its lines from the protocol,
  and each outcome verb to the overlay state of the same name. Add a verb in both, or the overlay logs
  `unknown command` and ignores it.
- The pill's screen anchor is set with the `POSITION <name>` pipe command. The wire tokens are the
  value names of **two enums kept in sync by name**: `Scribe.Core.Models.OverlayPosition` (engine)
  and `Scribe.Overlay.OverlayAnchor` (overlay, which deliberately has no Scribe.Core reference).
  Add/rename values in BOTH or the overlay silently ignores the command (`OverlayPipeProtocolTests` compares
  the names). The client replays the applied position right after every pipe (re)connect, so relaunches keep
  the user's anchor.
- `Scribe.Overlay.exe` is resolved in this order: `SCRIBE_OVERLAY_EXE` env →
  **installer layout** `AppContext.BaseDirectory\Overlay\Scribe.Overlay.exe` → dev fallback
  walking the repo to `src\Scribe.Overlay\bin\...\Scribe.Overlay.exe`.
- **Orphan safety:** the overlay is launched into an OS **Job Object** (kill‑on‑close) and
  also runs a parent‑PID watchdog (`--parent`), so the pill can never outlive the engine.
- **Failure feedback follows actual availability.** `OverlayAvailability` in the Core lifetime opens an
  episode on failed launch or helper loss and settles it only after a replacement survives the existing
  ten-second stability window. The existing consumer wakes on process exit and the stability deadline;
  there is no health polling timer or idle relaunch loop. `OverlayFeedback` gives one best-effort tray
  notice per demanded episode, separately from speech-model conditions. Problem routing uses the
  recording-indicator preference and availability, with revision-gated fallback if queued delivery
  fails. Intentional suspend, pause release and shutdown are not failures. Survival and pipe delivery
  do not prove compositor rendering; native `MILERR_NO_HARDWARE_DEVICE` still needs driver/platform
  investigation. `OverlayExitCode` formats hexadecimal exit codes without logging user content.
- **The helper's lifetime is decided in Core, and only there.** `Scribe.Core.Overlay.OverlayHelperLifetime`
  (built on the internal `OverlayIdleDeadline` and `OverlayLaunchBackoff`) makes every keep, trim, suspend and
  relaunch decision; `OverlayProcessClient` only carries them out (process start, pipe I/O, trim, kill) and has
  no tests of its own, so a new rule lands in the Core type with a scripted fake-clock test
  (`OverlayHelperLifetimeTests`). The rules:
    - Every state command resets an idle deadline. When the keep-warm period passes with nothing on screen, a
      helper kept resident stays: its working set is trimmed (`OverlayDueWork.Trim`,
      `SetProcessWorkingSetSizeEx(-1, -1)` through the client's own process handle) and it keeps running, pipe and
      all, so the next pill shows at once. It is kept resident only while the pill is turned on and dictation is not
      paused (`OverlayWarmup.KeepResident`); otherwise the helper is ended (`OverlayDueWork.Suspend`) and the next
      show relaunches it. The app pushes the period and the flag together with
      `SetKeepWarm(ReleaseModelsAfterIdleMinutes, OverlayWarmup.KeepResident(ShowOverlay, paused))` at startup
      (never paused), with every state change (for the state it renders, so a pause pushes false before its release
      and the resume pushes true) and when Settings saves (from the state rendered last); 0 never trims or ends it.
      Never keep it resident while paused (Astra's A5): while paused nothing but the idle deadline ends a helper that
      came back, and two things bring one back, a setting saved while the pause's outcome shows (its stamped
      commands veto the waiting release) and a position preview (it launches the helper), so a trim there kept it
      until the resume. A trim keeps the helper's launch time and cancels nothing, and falls once per idle period.
      The cost it removes: 84 of 472 dictations in Chris's logs found the suspended helper gone and waited for a
      launch, 0.5 s on an idle machine and 2 to 11 s under the speech models' reload at the same recording start.
    - Pausing dictation sends a stamped `ReleaseWhenIdle` right after the shell shows the `Paused` change, vetoed
      like the idle suspend, and ends the helper whether or not the pill is on. A pause while idle is that change
      at once, and hides the pill first. A pause that ends a recording, or comes while a dictation is processing,
      raises no `Paused` change at once: that dictation is processed as usual, and its return to idle is the
      `Paused` change, which carries and shows its outcome (or hides a quiet discard); the release then waits until
      the outcome has hidden (below). The resume warms the helper again, and so does applying settings with the pill
      on and dictation not paused (`OverlayWarmup`), so neither leaves the next dictation to launch it; a warmup on a
      running helper is only the no-op `WARMUP`.
    - Both are re-checked at the commit point: a command stamped after the deadline was armed, or a
      recording or processing pill that must show, vetoes them. Stamps are taken when a command is
      queued, never in the consumer.
    - Measured on Chris's PC with the published overlay, from a command's write to
      `ShowState exit shown=Listening`: a warm helper shows in 6 to 18 ms; a trimmed one, 20 s after the trim, in 8
      to 11 ms, with about 7,000 soft page faults per show as its working set grows from about 5 MB to about 35 MB;
      a relaunch (0.4.4's idle suspend) takes 0.5 to 2.2 s, and 3 to 11 s under load. A trial build on a copy of
      Chris's data, the PC locked, launched the helper once in the whole session (691 ms, at startup), logged
      `working set trimmed from 129.6 MB to 5.4 MB (ok True)` after 10 idle minutes, and then showed a preview's
      pill 5 ms after the click reached the app (`ShowState` enter to exit 17 ms), as on a warm helper, its working
      set back at 49 MB, with no warning or error.
    - A launch waits up to 30 s for the helper's pipe (`ConnectTimeoutMs`). Under load healthy helpers needed 6 to
      10 s, and the old 8 s bound killed one 400 ms before its window was built, a 10 s hold with no pill. A helper
      that dies still ends the wait at once (`ConnectBeforeExit`), and `CloseOverlay` cancels it. ReadyToRun measured
      no gain for the helper's start (a median 511 against 539 ms, for 43 MiB more payload): don't add it.
    - A failed launch starts a cooldown of 1 s doubling to 60 s. While it runs nothing relaunches the
      helper; if a recording or processing pill must show, one retry at cooldown end replays only the
      latest state and position. A helper lost within 10 s of launching, judged by its process exit
      time, counts as a failed launch; a successful launch resets the backoff. A launch the shared log's append mode
      refuses (`PerfFlags.AppendOnlyLog` only; see the Logging mandate) starts no process and counts as a failed launch too.
    - A dictation's outcome keeps the helper while it is on screen: its command passes how long (the hold plus
      the fade out, `PillOutcome.OnScreen`), timed from when its write to the helper returns
      (`OverlayHelperLifetime.OnShown`, after an existing helper's write and a launch's alike): a write can take
      up to the client's 1.5 s timeout and still succeed, and the overlay starts its own hold only once it has the
      line. One whose write failed, or that could not be shown, keeps nothing. The idle deadline never falls
      before it has hidden, and a pause release that nothing vetoes waits for it, is judged again once it has
      hidden, and gives way to a newer request, a newer command or a recording (`OverlayDueWork.Release`).
      Without this a pause ended the helper under the "Typed" or "Nothing typed" of the very dictation it
      stopped.
    - A lost helper is brought back, by a later command or after a failed write, only while a recording or
      processing pill must show. An outcome is never replayed, so a relaunch for one would show nothing.
    - A state command that a newer state replaced is never written. Every request publishes a `DesiredState` of
      its own, compared by reference, and its command carries it. The client judges the command before the
      lifetime decides, which takes it as `superseded` so the command never launches the helper on its own
      account, and again right before the write, after any launch, because a launch replays the latest state
      first. Without this a helper relaunched for dictation A's outcome replayed dictation B's `RECORDING` and
      then wrote A's `TYPED` over it. The engine's anchor move writes the applied anchor as it stands when it is
      written, so it never puts back an older one. A preview's commands carry no state, only their preview's
      generation, and the preview gate judges them the same two ways: when they are taken, and again right after
      the launch (`OverlayPreviewGate.ConfirmWrite`), before anything of them is written. Without the second
      judgement a preview's recording look passed the gate, launched a replacement helper, and was written over the
      Processing that the launch had replayed for a dictation started meanwhile.
- `OverlayPreviewGate` (Core) drops the commands of a superseded position preview, both when the consumer takes
  them and at their write, and restores the applied position on the first engine command after one; an end
  turned away at its write leaves that restore to the next engine command.
- **The pill is drawn in Signal On** (the palette decision's section 5, `OverlayWindow.xaml`): an opaque navy
  gradient face with a sheen over its top 45%, and one edge drawn inside it for the state: 1.5 DIP blue while
  listening, a 1 DIP neutral hairline while processing and after text was typed, 1 DIP pink when nothing, or not
  all, was typed. No plate, glow, bloom or red wash, and no record dot. Listening shows five level bars, each laid out
  16 DIP tall and scaled by the level with a `ScaleY` render transform, so a level update never runs a layout pass.
  Processing shows three dots, the same for transcribing and AI cleanup; the words say which. It is the same in both
  app themes and never follows the Windows accent.
- **The level bars move with the voice** (0.5.1). `PillLevelMeter` (Core, on the app side) turns each capture
  callback's peak into the level: its dBFS over a -54 to -6 dBFS window, a 10 ms attack and a 120 ms release timed by
  the elapsed time between callbacks (so the attack and release times hold at any callback interval; a peak is still the
  peak of whatever audio a callback carried), reset at each recording. It is a fixed display mapping, not gain control:
  steady room noise at -45 dBFS holds the centre bar near 6 DIP, and a headset peaking above -6 dBFS stands at full
  height. `OverlayProcessClient` sends it at most every 25 ms. `PillLevelBars` (Core, compiled into the overlay) gives
  each bar's height: a 4 DIP floor in silence, and above it the icon's proportions (0.26, 0.56, 1, 0.56, 0.26) of the
  other 12 DIP, so at full level the bars stand 7.1, 10.7 and 16 DIP. 0.5.0 used the square root of the linear peak and
  scaled each bar to its proportion of the whole 16 DIP with the floor as a minimum: ordinary speech moved the centre bar
  from 4 to about 6 DIP and never the outer two. On a speech fixture at the field's median level (RMS -26 dBFS) the
  centre bar now sits near 13 DIP and the outer ones near 6.4 while speaking, and all five rest on the floor in pauses.
  `PillLevelMeterTests` and `PillLevelBarsTests` pin the numbers; `OverlayPillSourceTests` pins that the overlay and the
  client use them. The macOS overlay has its own meter, so its `PORTING-PLAN.md` row may be stale.
- **Every colour the pill draws is a `Scribe.Core.Appearance.PillPalette` colour**, and the palette reads every
  brand value from `ScribeBrand` (decision PD15). The brushes are theme resources in the overlay's `App.xaml`:
  Default and Light hold the same values, and HighContrast draws system colours only, fully opaque, with a 2 DIP
  WindowText edge in every state, Highlight for the bars and dots, and WindowText for the icons. WinUI picks that
  dictionary itself; the window also reads the contrast state in its own process at each show (the state line's
  `contrast=`). `OverlayPillSourceTests` holds every colour the overlay's XAML writes, read from the parsed
  document whatever the quotes or syntax (a markup extension's arguments, quoted either way, included), to the
  palette (Transparent aside) and each brush to its role's colours, the contrast dictionary to system colours,
  and every theme resource, storyboard target and icon path the window names to one that exists: a missing theme
  key throws only when the window loads, which no build catches.
- **Motion follows Windows "Animation effects"**, read with `UISettings.AnimationsEnabled` at each show (the state
  line's `animations=`): with it on, the pill fades in over 120 ms and out over 150 ms and the processing dots
  bounce; with it off there are no fades and the dots stand still. The level bars follow the level either way,
  because that is information. Nothing runs while the pill is hidden: hiding stops the dots and both timers, and a
  fade out ends in the hide. `ProcessingStoryboard` is the only repeating animation; `PulseStoryboard` is gone.
- **The whole pill follows Windows text size, as one unit** (WCAG 1.4.4). No TextBlock scales its own text (each
  sets `IsTextScaleFactorEnabled="False"`); the window is 264 x 110 DIP times
  `s = clamp(UISettings.TextScaleFactor, 1, 2.25)` (1 when unreadable), and a `Viewbox` draws the content, laid out
  at exactly 264 x 110, scaled to fill it, so every line keeps its 100% width budget and its text renders at 12 x s.
  `PillGeometry` (Core) sizes and anchors the window, keeping the 8 DIP margin and clamping it into the work area;
  `PillTextScale` applies a new s, read at each show and on `TextScaleFactorChanged` (dispatched to the UI thread),
  at once on screen, after a running fade in, and at the next show when hidden or fading out. The overlay compiles
  both files, and `PillLevelBars`, through linked `Compile` items, not a reference to Scribe.Core;
  `OverlayTextScaleSourceTests` pins the rest from source.
- **A finished dictation's outcome is decided in Core and only handed on.** `PillOutcome.Of` maps what the pipeline
  produced to Typed (a check, 400 ms), Typed without AI cleanup (a caution triangle and always the one fixed line
  `PillOutcome.CleanupDidNotRun`, "See Settings, Diagnostics": never the cleanup's reason, which is a sentence the pill
  cuts off, and never its display detail), or Nothing typed / Not all of it was typed (an error icon and the next
  step from `DictationProblemText.PillLine`: "Copy it from the tray menu" after an insertion that failed, otherwise the
  problem's own line, each measured to fit the pill);
  notices hold 1.3 s. The truth rules: a check only after the whole insertion succeeded, the space after the
  dictation included; a partial insertion or a dictation left for the recovery copy is the error state,
  except an unconfirmed standard-edit delivery, which shows only a tray notice without a Copy action and
  no indicator outcome: text may already have arrived, so do not encourage a duplicate paste; a
  dictation discarded quietly (the speech detector found no speech in audio that was not digital silence, or
  nothing was left after the dictionary) shows nothing, while digital silence and a recogniser that returned
  nothing on real audio are notices ("Nothing typed" and their message). The controller hands the outcome on
  with the change that ends the dictation, Idle, or Paused when a pause ended it (`DictationStateChange.Outcome`),
  under that change's revision, so a late outcome never covers a newer recording and nothing waits for it. A new
  recording or processing state replaces an outcome at once, and a hide during its hold is ignored. The holds and
  fades live in `PillTiming`; the overlay keeps copies, which `OverlayPillSourceTests` checks. The shell's
  `RenderDictationState` shows the change's outcome in place of the hide, and nothing else puts a failure on the
  pill: the old `FAILED` flash, which fired before the text was typed and for errors alike, is gone with
  `ShowFailed` and the controller's `CleanupFailed`, and the controller's `Error` reaches only the tray
  (`OverlayPipeProtocolTests` pins the shell).
- **Never tie the helper to `DictationController.ModelsReleased`.** Releasing the speech models and
  ending the pill are separate decisions; the old wiring could end a newer recording's pill.
- **The pill never activates itself.** Every show, the first after a launch included, is `AppWindow.Show(activateWindow:
  false)`. The first show used to call `Window.Activate()`, which "Attempts to activate the application window by
  bringing it to the foreground and setting the input focus to it" (WinUI's implementation is `ShowWindow(SW_SHOW)` and
  `SetActiveWindow`), and `WS_EX_NOACTIVATE` does not stop an explicit activation ("To activate the window, use the
  SetActiveWindow or SetForegroundWindow function"): the log recorded `OverlayWindow.Activated state=CodeActivated`
  during the first dictation after every launch. Whenever Windows allowed the foreground to move (the cases
  `SetForegroundWindow` lists), the window being dictated into would lose it mid-recording, and a Remote Desktop client
  its activation. The user's 0.4.3 log shows the dictated window still in front at each insertion, so that did not
  happen there. `AppWindow.Show` is a supported way to show a XAML window (microsoft-ui-xaml#10995 shows one that way);
  since WinUI raises `VisibilityChanged` only on a window's first activation, that line no longer follows a launch, and
  the first-show line is now `OverlayWindow.EnsureShown first show AppWindow.Show(activate:false)`.
  `OverlayNeverActivatesTests` pins the overlay's source. Not yet seen on a live desktop: the first pill after a launch.
- **The pill's window is layered only while it is on screen** (Win+Shift+S, open since 0.3.12). Screenshots stop working
  while Scribe runs and come back when it quits. A bisection recorded in `OverlayWindow.xaml.cs` found the screen snip
  works when the overlay window was never created or never shown, and fails once it has been shown (two SnippingTool
  processes start and both exit). The backdrop, `HWND_TOPMOST`, the process and the keyboard hook were ruled out. The
  `WS_EX_LAYERED` rung was never reported, and that run still activated the window at its first show. Since 0.5.0 the
  helper stays running hidden all session, so a window shown once would break screenshots until Scribe quits or a pause
  ends the helper. Click-through needs the style ("if the layered window has the WS_EX_TRANSPARENT extended window style
  ... the mouse events will be passed to other windows underneath", Window Features), so `SetLayered` puts it on before
  every show and takes it off after every hide that follows one. Removing it "is desired to let the system know that it
  can free up some memory associated with layering and redirection" (Using Windows, Using Layered Windows). The
  never-shown window keeps it, as the bisection's working case did, and the pill on screen is the window it always was.
  This is unproven on a machine that shows the failure, and so is its own transition: the second and every later show
  of a session re-adds the style to a window that has been on screen, which no earlier build did (the constructor adds
  it only before the first show). The live-desktop gate is a second dictation whose pill draws as the first did, passes
  a click to the window under it, and logs `layered=True`, then a screenshot once it has hidden. If the second pill does
  not draw, `SCRIBE_OVERLAY_DIAG_KEEPLAYERED=1` brings the old behaviour back. That switch keeps the style on while
  hidden, as before, for the comparison, beside the bisection's `NOWINDOW`, `NOBACKDROP`, `NEVERSHOW`, `NOTOPMOST` and
  `NOLAYERED` switches. The helper inherits Scribe's environment, so set them before Scribe starts. The clipboard (typing
  is the default and never opens it), the keyboard hook (it swallows only the bound keys and its own probe, so only a
  shortcut that includes a Windows key, Print Screen, S or Shift could take Win+Shift+S) and every other process-wide call
  were reviewed for 0.5.8 and found no other cause. `OverlayLayeredWhileShownSourceTests` pins the source. Whenever
  the style changes the log shows `OverlayWindow.SetLayered on before show` or `off after hide`, and every state line
  shows `layered=`.
- **A new Windows App SDK feature needs its component package** in `Scribe.Overlay.csproj` (see the
  dependency rules above), or it is missing at runtime while the build stays clean.
- If you change overlay behavior, verify with the live log: look for `installer layout`,
  `SystemBackdrop=TransparentBackdrop assigned`, `TransparentBackdrop.OnTargetConnected applied`,
  `size=462x192` (at 100% text size and 175% DPI; at other text sizes the size is multiplied by the text scale, which
  `SizeAndPosition` and the state line log as `textScale=`, and `SizeAndPosition` logs `clamped=True` when it had to
  move the pill inside the work area; a text size change logs `OverlayWindow.TextScaleChanged textScale=<s>
  resize=<True|False>`), `transparent=True` and `backdrop=TransparentBackdrop`, and that the overlay PID
  stays alive (no teardown) with **zero IOExceptions** after launch (and no `0x80040154` or
  `0x8007007E`, which point to a missing component). The outcome and warning pills log
  `reasonLength=<n>`, never the reason text (`OverlayWindow.ShowOutcome state=<State> hold=<n>ms reasonLength=<n>`),
  the controller logs `#<n> finished with outcome <Kind>` (the kind only), and a hold ends in
  `OverlayWindow.OutcomeTimer.Tick`. With Animation effects on, a show logs `StartStoryboard FadeInStoryboard begun`
  and a hide ends in `OverlayWindow.FadeOut completed; window hidden`; with them off, neither appears.
  `PulseStoryboard` never appears. The client's lifetime lines are `Overlay helper suspended after N idle
  minutes`, `Overlay helper idle for N minutes: working set trimmed from N MB to N MB (ok True); it stays running
  so the next pill shows at once.`, `Overlay helper released because dictation was paused` (with `, once the
  outcome on screen had hidden` when it waited, after `Overlay release on pause waits N ms for the outcome on
  screen to hide.`), `Overlay process launched pid=N pipe=... exe=... after N ms`,
  `Overlay relaunch retry due after a N ms cooldown`, `Overlay command <verb> failed; tearing down for relaunch.`
  and, at Debug, `Overlay command <verb> skipped: a newer state replaced it.` and `Overlay command <verb> skipped: a
  newer request superseded its preview.`

## Accent contrast (read before touching theme resources or anything drawn on an accent fill)

- **WPF-UI 4.3.0 never recolours text on the accent.** Its theme dictionaries define every text-on-accent brush
  (`TextOnAccentFillColorPrimaryBrush`, `AccentButtonForeground`, `CheckBoxCheckGlyphForeground`,
  `ListBoxItemSelectedForegroundThemeBrush`, `ToggleSwitchKnobFillOn` and their siblings) with a `StaticResource` to
  the theme's own colour, black in the dark theme and white in the light one, while its accent manager derives the
  fills from the user's accent with fixed HSV steps. With the maintainer's accent #0E0E70 the dark theme drew black on
  #42429B (2.48:1) and #59599B (3.33:1); a light accent such as Gold #FFB900 got white on #E6A700 (2.12:1) in the
  light theme. Windows' own palette does not rescue it: for #0E0E70 it is darker still (`AccentLight2` #14149D).
- **Scribe blue is the accent for every install.** `AppSettings.AccentSource` is `Scribe` or `Windows`, with the property
  initializer `Scribe`. It follows the `AddSpaceAfterDictation` pattern, not P-7: a document written before the key
  existed reads as Scribe. It is a whole-document setting (Save applies it, Cancel discards it), shown on Advanced,
  Appearance, as "Use my Windows accent color". Its property has its own converter (`AccentSource.cs`), which reads only
  the exact names, case-insensitively, and reads anything else (a number, "1", "Scribe, Windows", null, an object) as
  `Scribe`, so a cosmetic value can never make the document unreadable (`LastLoadFailed` stays false). The session
  banner logs `accent=Scribe|Windows`, never a colour.
- **One resolver chooses the accent, as the first step of every accent refresh.** `AccentResolver.Decide` gives the
  four-colour Scribe set for Light and Dark with source Scribe (`ScribeBrand.LightAccent` and `DarkAccent`, applied with
  WPF-UI's `ApplicationAccentColorManager.Apply(system, primary, secondary, tertiary)`). With source Windows it gives the
  Windows accent through exactly the call 0.4.4 made, `ApplicationAccentColorManager.Apply(GetColorizationColor(), theme,
  false)`, never `ApplySystemAccent()`, which reads Windows' own AccentLight and AccentDark palette and would change every
  Windows-accent user's shades. In a contrast theme it gives that same 0.4.4 call whatever the source: WPF-UI's contrast
  dictionaries do not define the app-level accent keys (`AccentFillColorDefaultBrush`, `SystemAccentColorPrimary`, the
  accent text brushes), so applying nothing would strand Scribe blue there. With an unknown theme it gives nothing.
  `AccentContrastResources.ResolveAccent` runs it before the planner reads any colour.
- **WPF-UI never updates the accent itself.** Every `SystemThemeWatcher.Watch` passes `updateAccents: false` (Settings,
  Add to dictionary, Welcome, the cleanup review), and so does `App.xaml.cs`'s theme application: a watched window's flag
  is fixed when it registers, so a flag that depended on the source would go stale after a Save. `AccentSourceScanTests`
  enforces this with a whitespace- and comment-blind detector over the whole `src\Scribe.App` tree, including multi-line
  calls and named arguments. **Changing the source at run time goes through `AccentContrastResources.UseSource`**, which
  re-resolves and re-plans on the dispatcher, because the four-colour overload raises no `Changed`; the app calls it after
  the settings load and in `ApplySettings`. `Replanned` fires after every plan, so the tray menu, which holds a copy of the
  application resources, copies them again (`TrayIconHost`). A refresh requested while one is running (for example by a
  `Replanned` subscriber) only marks another pass, with at most two extra passes. `WindowsAccent` is a test seam for the
  Windows accent.
- **The resolver runs after the theme dictionary swaps**, so a theme dictionary resource that took an accent colour by
  `StaticResource` would show the previous accent. In WPF-UI 4.3.0 the only one is `BadgeBackground`, and Scribe uses only
  the Caution and Info badge appearances. A Primary-appearance badge needs a DynamicResource fill of Scribe's own.
- **Links are the accent text shades.** WPF's `HotTrackColor` and its red hover are retired: the planner's `Hyperlink` and
  `HyperlinkHover` shades come from `AccentTextPrimary` and `AccentTextSecondary`. In a contrast theme the flag is off and
  WPF's own link colours draw.
- **The measured surfaces include the Settings redesign's nested panels**: light `#EAEAEA` and `#E5E5E5`, dark `#383838`
  and `#404040`, for every accent text, link, switch, check and chart bar; the selection indicator keeps its own set. With
  Scribe blue the planner leaves every specified colour as drawn except the dark Tertiary accent text (`#72A0FF` is lifted
  to `#81AAFF` on `#404040`), and the pressed accent button's label stays white in light. Acceptance is worded as "every
  specified role pair passes and the brand fills draw as specified, with the existing repairs active", never "zero
  corrections".
- **Usage chart bars have their own keys**, `ScribeChartBarBrush` and `ScribeChartBarCurrentBrush`. They hold the planned
  `ChartBar` shade (3:1 on every surface) and `ChartBarCurrent` (stepped in lightness to 1.5:1 against the bar, then held
  at 3:1), and `SystemColors.HighlightBrush` in a contrast theme. With Scribe blue: `#0C48CF` and `#083391` light,
  `#88B0FE` and `#C4D8FF` dark. The label, not the colour, says which bar is today.
- **Scribe's brand brushes** (`ScribePillFaceBrush`, `ScribePillListeningEdgeBrush`, `ScribeLevelTipBrush`,
  `ScribeSignalBrush`, in App.xaml) are literals checked against `ScribeBrand` by `ScribeBrandTests`. They draw only where
  the flag is on, or in the brand mark, never in a contrast theme's own colours.
- **Every pressed `ui:Button` label is `Control.Foreground`'s default, black.** WPF-UI's template sets a pressed
  button's Foreground to `{Binding PressedForeground, RelativeSource={RelativeSource TemplatedParent}}` on the button
  itself; a button in a window or a dialog has no templated parent, so the binding fails (the offscreen harness logs
  `PathError`) and the label is `SystemColors.ControlTextBrush` in every theme: 1.41:1 on a pressed standard button in
  the dark theme, 2.70:1 on a pressed accent button with #0E0E70. Writing `AccentButtonForegroundPointerOver` or
  `ButtonForegroundPressed` therefore changes nothing a `ui:Button` draws. `ButtonLabelContrast` (App) replaces the
  application's `ui:Button` style, built in code on WPF-UI's own instance like `TitleBarButtonNames`, with style
  triggers (which outrank template triggers) that draw the planned pressed label on the template's own conditions,
  and the danger button's label at rest. **Base every Scribe `ui:Button` style on the application's**
  (`BasedOn="{StaticResource {x:Type ui:Button}}"`), or that button loses them.
- **`AccentContrastResources` (App) decides nothing; `AccentContrastPlanner` (Core) decides.** App attaches it in
  `StartAsync` before the first theme is applied; it listens to `ApplicationThemeManager.Changed` (every WPF-UI theme
  or accent application, the `SystemThemeWatcher` ones included) and `SystemParameters` `HighContrast`, reads the
  colours WPF-UI just wrote, and writes application-level brushes, which beat the theme dictionary's. The planner maps
  each role to the fills it sits on, one role per resource a template reads, so a pressed label is chosen apart from
  the label at rest. `AccentForegroundChooser` tries the preferred foregrounds first (the theme's own; for a pressed
  label, what shows today, then what the template means to draw), then black or white; text is held to 4.5:1 and a
  glyph (check, knob) to SC 1.4.11's 3:1. Where the theme's own reads, WPF-UI's brush is left in place.
- **Colours that are themselves read are corrected in lightness only** (`ContrastShade`): the accent text brushes
  (headings, the Welcome icons, the Diagnostics best pace), links (the accent text shades, above) and the on switch's
  track.
  A colour that reads on every surface it is drawn on (page, window, card, filled row, the Diagnostics panel) is kept
  exactly; otherwise its HSL lightness moves, hue and saturation kept, to the first shade that reads. WPF-UI's accent
  manager rewrites the accent text brushes in the application dictionary on every theme application, identical or
  not, so the adapter judges the value there now, never only what it wrote last.
- **State cues.** A checked box whose fill is under 3:1 against the page gets the theme's own unchecked border
  (`CheckBoxCheckBorderBrush`); an on switch, whose visible track has no stroke, gets its track corrected and a knob
  chosen on the corrected track; a selected list item (the rail, Snippets, Profiles) gets a 1 DIP outline in its own
  text colour, drawn over the transparent ring WPF-UI's template reserves, only where its fill is under 3:1 (a
  SemiBold label widened user-authored names and added a horizontal scroll bar); a selected library row always gets
  its strong-stroke outline and SemiBold name in light and dark. A filled text button needs no boundary.
- **Contrast themes are untouched, but for WPF-UI's placeholders.** With WPF-UI's contrast dictionary loaded, or with
  Windows in a contrast theme while Scribe applies light or dark itself, the plan is empty: every brush the class wrote
  is removed, and `AccentContrastFlag` (set from the `ScribeAccentContrastApplies` resource) is off. Every Scribe trigger
  that replaces a WPF-UI or WPF colour has the flag among its conditions, so in a contrast theme none is active,
  whatever its precedence; a new trigger of that kind needs it too. The exception is the keys WPF-UI's contrast
  dictionaries leave as the placeholder red that Scribe draws as text or a line on that dictionary's own surfaces (see
  "WPF-UI 4.3.0's contrast dictionaries have placeholder colours"): `ContrastPlaceholderRepairs` (Core) lists each with
  the system colour WinUI uses for its role, and `AccentContrastResources` writes them while that dictionary is loaded.
  The one trigger that runs only while the flag is off is the tray menu's highlight, which draws the system `Highlight`
  behind `HighlightText`; `AccentContrastFlag` is public because that template is parsed at run time. **The tray menu
  copies the application's resources** (WPF-UI's `ApplicationThemeManager.Apply(element)`, which adds and never removes),
  so `TrayIconHost.ApplyMenuTheme` first removes what it copied last time and the application's own entries no longer
  hold (`CopiedResourceKeys`, Core, compared with `ResourceDictionary.Keys`: `Contains` also searches the merged theme
  dictionaries, which define every key the application overrides); without that a repair, or an accent correction the
  next plan drops, stayed in the tray after the theme changed.
- **Scribe's own keys** (`AccentContrastKeys`, defaults in App.xaml, all inert until the flag is on): per-appearance
  badge foregrounds (WPF-UI draws every badge appearance in `BadgeForeground`), the danger button's labels, the three
  pressed labels, the two link colours and the selection cues.
- **Do not put a literal black or white on an accent fill.** Use `TextOnAccentFillColorPrimaryBrush` (now correct),
  or add a role to the planner and a key to the adapter. A new palette-coloured control needs a role too.
- **On a WPF-UI upgrade**, re-check the planner's role table and the adapter's key table against the new theme
  dictionaries and templates, and whether the pressed-label binding is fixed (then `ButtonLabelContrast` can go): the
  adapter logs a warning when a key it overrides is missing from the loaded theme dictionary, because a renamed brush
  quietly brings the old colour back. It logs one line per distinct outcome (counts and ratios only, never a colour).

## Settings window: WPF and WPF-UI gotchas (read before laying out a page)

Each of these compiled warning-clean and showed only at run time or in a render, during the 0.5.0 Settings redesign.

- **A DataGrid inside a vertical ScrollViewer realizes every row.** The ScrollViewer measures its content with unbounded
  height, so the grid's own virtualization never engages: a 1,200-word pack built all 1,200 rows on the dispatcher (about
  5 s). The Word packs card scrolls as a whole, so `FitLibraryTermsGridToCard` (`SettingsWindow.WordPacks.cs`) gives the
  words grid an explicit Height, the viewport less the card's other rows and never below its minimum, recomputed from the
  card ScrollViewer's `ScrollChanged` (its viewport and extent are stale in `SizeChanged`), with a Height in the XAML
  bounding the first layout. Any grid or list put in a scrolling container needs the same.
- **Never set a WPF-UI InfoBar's Visibility locally.** The InfoBar shows and hides itself from `IsOpen` with a template
  trigger on its own Visibility; a local value overrides that for good and leaves an empty or closed bar on screen. Hide a
  parent instead (`WordPackNoticeHost`). WPF-UI's close button clears `IsOpen` and raises no event, so anything that
  belongs to a notice (its action buttons) watches `IsOpen` through a `DependencyPropertyDescriptor`, removed when the
  window closes.
- **`{x:Type DataGridColumnHeader}` is the system header style here.** WPF-UI keys its header style
  `DefaultDataGridColumnHeaderStyle` and applies it through `DataGrid.ColumnHeaderStyle`, so a column `HeaderStyle` based
  on the type key draws the grey Aero2 header. To add a tooltip, give the column a header element
  (`<DataGridCheckBoxColumn.Header><TextBlock Text=... ToolTip=.../>`), which inherits the header's font.
- **WPF-UI's CheckBox is 42 DIP wide with no content** (`CheckBoxPadding` 11,5,11,6 around a 20 DIP box), so a grid column
  holding one needs 54 DIP with the cell's 6 + 6 padding. The Word packs planner's Use column is 54 for that reason; a
  narrower column centres the box and clips it to a sliver.
- **The window's Escape runs first.** `SettingsWindow.OnPreviewKeyDown` handles Escape before any control's own
  PreviewKeyDown, so a control with its own Escape behaviour is asked from there (Find a setting's
  `TryConsumeSettingsSearchEscape`: close the list, then clear the text), and that ask returns false while a hotkey capture
  runs or an IME composes, so the capture is cancelled and the IME keeps its key. Only then do the Escape order and the
  close guard run. Every keyboard command other than Save goes through `SettingsCloseGuard.CanRunAccelerator` with the page
  it belongs to (Alt+Left is `BackToWordPacks`), so a Dictionary tab's command never runs while another page shows.
- **Try dictation uses the footer's dirty check and Save's draft.** `ComputeCurrentChanges` decides its unsaved notice
  and Save now button, and a footer refresh updates the page too. Never compare all enabled word packs with
  `EnabledDictionaryLibraryIds`: that list excludes packs kept from AI cleanup, so the lists can differ in an unchanged
  window. The word pack workspace decides whether its draft changed. Shortcut instructions name the committed bindings,
  not unsaved choices. `TryDictationWindowTests` opens the real window on a private desktop over an isolated database.
- **Idle model memory is one shared setting.** AI cleanup, On this PC mirrors Advanced's
  `ReleaseModelsAfterIdleMinutes` controls through two-way bindings, not a second draft or setting. The presets are
  Never and every five minutes from 5 to 60; older custom values still load as Custom, with the existing 1 to 120 range.
  Save applies both views, and the initializer stays 10 minutes. Never asks Ollama to keep its model indefinitely
  (`keep_alive: "-1m"`) on both API routes, including plain requests, probes, readying and one-off completions; null
  leaves its policy untouched, and LM Studio still gets no retention field for Never. Both routes use
  `OllamaKeepAliveDuration` with invariant culture: a regional negative sign can make Ollama refuse Never.
- **WPF-UI's AutoSuggestBox throws when its template is applied without a window handle,** so an off-screen render of the
  window has to hide Find a setting's box and render its list separately; and a render that detaches the window's content
  must give layout code that measures `Content` (the Word packs planner's `WordPackLayoutRoot`) another root.
- **Every Scribe text size comes from the ScribeFont ramp.** `TextScaleService` writes `ScribeFontCaption`,
  `ScribeFontBody`, `ScribeFontBodyLarge`, `ScribeFontSubtitle`, `ScribeFontTitle` (and WPF-UI's own font keys) into the
  application resources from Windows' text size, so a style or element that sets a number stays at 100% while everything
  around it grows. `XamlFontSizeSourceTests` fails on an inline numeric `FontSize` (except a `ui:SymbolIcon`) and on a
  style setter with a literal `FontSize` anywhere in `src\Scribe.App`. A merge once put literal sizes back in every
  Settings text style, and five combo boxes back on fixed widths, without a conflict, and nothing but a 225% render showed
  it: render at `SCRIBE_TEXT_SCALE_FACTOR=2.25` after any merge that touches SettingsWindow.xaml's styles.
- **Width versus MinWidth.** A combo or text box with a fixed `Width` clips its text once the text grows; use `MinWidth`
  (the 100% value) so it grows with the text, and let the row wrap when it no longer fits.
- **A DataGrid's Auto column grows and never shrinks by itself, and assigning Auto to an Auto column changes nothing.**
  After a live text size decrease, `ResetAutoColumns` (`SettingsWindow.TextSizeLayout.cs`) sets such a column's width to 0
  and back to Auto; once the Auto columns have measured, it sets each fixed column's declared width again, or the grid
  takes width from those too.
- **A DataGrid takes a star column's MinWidth out of its other columns.** Give the text columns their minimums (Your words
  keeps 120 DIP times the text scale above 100%) only together with the other columns' natural widths as minimums,
  measured after a pass with every minimum cleared (an Auto column never shrinks by itself), or the other columns are
  squeezed to 20 DIP instead of the grid scrolling sideways (`UpdateDictionaryColumnMinimums`).
- **A profile preset's name is its identity in the menu.** The App profiles menu greys out a preset that is already
  added by matching profile names (`ProfilePresets.Preset.IsNamed`), so a renamed preset keeps its old name in
  `FormerNames` ("Terminals and shells" is now "Command windows"), or everyone who added it before is offered it again.
- **Take theme colours by resource reference, never by value** (0.5.1). A brush read once with `FindResource` or
  `TryFindResource`, a brush a row or view model holds, a `{StaticResource}` of a theme brush, and WPF's Win32
  `SystemColors` brushes all keep the theme they were read in, or ignore the app's theme altogether. In 0.5.0 the Word
  packs list bound each row's text to `LibraryRow.TextBrush`, which the first load never set (null: the names and their
  source lines drew nothing) and a later rebuild read once (after Windows switched between light and dark it drew dark
  text on dark rows, or light on light); the App profiles menu drew its descriptions in the Win32 grey on the dark
  flyout. Use `DynamicResource` in XAML, `SetResourceReference` in code, and for a state colour a bool on the row with a
  `DataTrigger` (`LibraryRow.Dimmed` and the `LibraryRowText` style). `ThemeColorSourceTests` scans `src\Scribe.App` for
  all of these (a pattern check, not proof: XAML built in C# strings is not scanned); `AccentContrastResources`, which
  re-plans after every theme change, is its one allowed file.
- **WPF-UI 4.3.0's contrast dictionaries have placeholder colours.** HC1, HC2, HCBlack and HCWhite set 84 Color resources
  (every `SubtleFillColor*`, `ControlFillColor*`, `TextFillColor*` and `SystemFillColor*` colour among them; the
  `...Brush` keys built on the system colours are fine) to `#FF0000`, and every brush built on them is red too: the
  menu highlight (`MenuBarItemBackgroundSelected`, `...Pressed`, `MenuBarItemTextForegroundPressed`), the menu separator
  (`MenuBarItemBorderBrush`) and the status brushes (`SystemFillColorSuccessBrush`, `...CautionBrush`,
  `...CriticalBrush`). While that dictionary is loaded, `ContrastPlaceholderRepairs` draws the status brushes and the
  separator in its WindowText and disabled menu text (`TextFillColorDisabled`) in its GrayText, and the log says how many
  are still placeholders (0 once WPF-UI fixes them). **The menu highlight is not repaired**: its fill is also WPF-UI's
  ListBoxItem hover, and WPF-UI's MenuItem templates draw a highlighted item's label in the item's own inherited
  Foreground, so a Highlight fill would need HighlightText on every label over it and none elsewhere (a submenu's items
  inherit their parent's, a checked item's mark sits on its own box, a profile description and a shortcut hint keep their
  own colours); an Astra review measured 1.04:1 to 1.46:1 where the first attempt missed. Only replaced templates can
  draw that pair (the tray menu's does), so every other menu still highlights WPF-UI's red in a contrast theme; that is
  upstream. `ContrastPlaceholderRepairsTests` holds the full placeholder list and fails when app code draws one that is
  neither repaired nor listed with its reason: add it with WinUI's colour for its role (Common_themeresources_any.xaml,
  MenuFlyout_themeresources.xaml), and re-derive the list on a WPF-UI upgrade. A Scribe template still draws a hover or
  pressed fill only while `AccentContrastFlag` is on, and in a contrast theme either draws nothing or the system pair.
- **The Dictionary page's tabs are drawn to be seen** (0.5.1): people missed the Word packs tab and could not tell their
  words from word packs. The keyed `DictionaryTab` style gives each tab an icon (`TabHeader.Icon`), its name, a summary
  under it that the page keeps current (`TabHeader.Summary`: "31 words", "11 of 11 on"), and an underline under the
  selected tab in the planned selection colour (Highlight in a contrast theme); each tab opens with one line that says
  what it holds and links to the other. The words live in `DictionaryTabsText` (Core, tested), and
  `SettingsWindow.DictionaryTabs.cs` updates the summaries and each tab's `AutomationProperties.HelpText` from
  `RefreshDictionaryStatus` and `RefreshWordPackList`. The `Header` stays the tab's plain name, because UI Automation, Find
  a setting (`SelectDictionarySearchTab`) and `SettingsSearchIndexTests` read it; the selected tab keeps WPF-UI's
  `TabViewItemForegroundSelected`, which the tab's content inherits.
- **A busy indicator that hides keeps the UI thread working** (0.5.1, `StopInactiveProgress`, off by default). WPF keeps
  scheduling render passes while any animation clock is running or interactively paused. WPF-UI 4.3.0's indeterminate
  ProgressRing only pauses its storyboard when it hides (and resumes it when enabled, even while hidden), and WPF's
  ProgressBar only detaches its glow animation when it hides, which leaves that clock running until a collection; a reload
  of the ring's tree adds one more running clock. After a status row's spinner or a Dictionary busy bar had been shown,
  an idle Settings window, open or closed, kept running about 64 render-priority dispatcher operations a second
  (offscreen probe, render ops counted, not presented frames; UI-thread cycles 57 to 84 megacycles a second, not converted
  to time, against 0.1 and no render operations with the flag). With the flag, `BusyRingAnimation` and `BusyBarAnimation`
  (`Settings\BusyAnimation.cs`) animate them only while shown: `IsVisible`, which folds in the busy state, the page, an
  ancestor, an unloaded tree and a closed window (the decision is `BusyAnimationLifecycle`, Core, tested). Hiding stops
  and removes the clocks and showing starts them again with no status update; a ring that is shown but disabled keeps
  WPF-UI's pause. The bars get WPF-UI's own ProgressBar style copied into `Settings\BusyBarStyle.xaml` with the glow
  renamed, so ProgressBar never animates it, and run ProgressBar's own sweep (`BusyBarSweep`) from the same events on a
  clock they stop: offscreen renders are pixel-identical to the originals in light, dark and contrast, at 100% and 225%
  text and 96 and 168 DPI. A new spinner or indeterminate bar must join them (`BusyAnimationSourceTests` fails
  otherwise), and a WPF-UI upgrade re-checks the style copy against WPF-UI's ProgressBar.xaml.
- **The Settings window's 0.5.1 performance flags keep their own invariants** (all off by default). With
  `CoalesceDictionaryStatus` every Your words refresh goes through `QueueDictionaryStatusRefresh` (one posted refresh per
  burst), `RefreshDictionaryStatusForRowChange` (at once, as a row change always refreshed) or `BatchDictionaryStatus` (a
  bulk edit: one refresh at its end, before anything selects or scrolls to a new row); a new bulk edit is a batch too.
  With `LeanFooterRefresh`, text and selection events from the controls Save never reads (the search boxes, Try
  dictation's box, the rail, the History list, the Dictionary tabs and the usage period) schedule no dirty check, so a
  control Save starts reading must leave that list, and a new search box should join it (`LeanFooterRefreshSourceTests`);
  row keys are kept (`DraftRowKeyCache`) until what they are made of changes. With `IncrementalWordPackRows`, rows put in
  by one Reset (`ReplaceableObservableCollection.ReplaceAll`) name no new items, so the footer is told to watch them
  (`WatchRowsForFooter`). With `DeferSettingsPageData` the Diagnostics failures and speed figures load when that page first
  shows, and with `AsyncDeviceList` the microphone picker shows `MicrophoneChoices.Loading` until the list is read.

## Azure authentication (read before touching credentials)

The Microsoft Foundry provider authenticates one of two ways, chosen by
`AppSettings.AiCleanupAzureAuthMode`: the user's **Azure CLI** sign-in (default) or an Entra
**service principal**. `Scribe.Core/Cleanup/AzureCredentialFactory.cs` is the single place that
builds the `TokenCredential`; everything else goes through it.

- **Model inference uses the account's `/openai/v1/` endpoint for both saved URL shapes.** A Foundry
  project URL is accepted, but normalized by `AzureOpenAIResponsesClientFactory`. The project
  Responses route returned HTTP 500 for `gpt-6-astra` while the same credentials and model worked
  through account inference. Keep `store=false` on every request and preserve the Chat Completions
  fallback for deployments that reject Responses.
- **Do not swap in `DefaultAzureCredential`, with or without `Exclude*` options.** This was tried
  and shipped a real bug: `ManagedIdentityCredential` probed a nonexistent IMDS endpoint on a
  desktop and blocked cleanup. Microsoft's own guidance agrees, saying the winning credential in a
  chain "can't be guaranteed ahead of time", that persistent `AZURE_*` variables "apply globally
  and therefore alter the behavior of `DefaultAzureCredential` at runtime in any app running on
  that machine", and that once several `Exclude` flags are set "the advantages of using
  `DefaultAzureCredential` diminish".
- **The credential instance is cached and reused** because Microsoft warns that an app which doesn't reuse
  credentials "may encounter HTTP 429 throttling responses from Microsoft Entra ID". Any change of identity MUST call
  `AzureCredentialInvalidation.Invalidate()`, or the next request authenticates as the old one.
- **Reusing the instance is not token caching for Azure CLI sign-in.** Only MSAL-based credentials cache tokens
  (`ClientSecretCredential` for a service principal); `AzureCliCredential` has no token cache and runs
  `az account get-access-token` on every call (Azure.Identity's token-cache table lists it without caching support), and
  the cleanup clients authenticate through System.ClientModel's `BearerTokenPolicy`, which asks the credential on every
  request and every retry (1.15.0, and 1.16.0 unchanged; unlike Azure.Core's caching `BearerTokenAuthenticationPolicy`,
  which Settings' ARM discovery uses). So with Azure CLI sign-in every cleanup request would start an `az` process and
  wait for the CLI gate below without the token cache of the next rule; the cleanup log's attempt line reports that gate
  wait and the token call, numbers only.
- **The Azure CLI access token is kept in memory for cleanup, since 0.5.2** (the maintainer approved it
  after measuring 1.2 to 7 s of `az` per request). `AzureCredentialFactory.Create(request, cacheCliTokens)`
  wraps an Azure CLI credential in `CachingCliTokenCredential`
  for the two serving clients (Responses and the Chat Completions fallback); Settings discovery and Test connection keep
  `Create(request)`, the uncached instance, and a service principal is never wrapped. A token is served from memory until
  its refresh hint or five minutes before its expiry, whichever comes first (expiry is a ceiling), keyed by scopes, tenant
  and CAE, with claims and proof of possession bypassing it. One acquisition per key runs at a time, and it is cancelled
  when its last waiter leaves; an abandoned or failed acquisition stores nothing. `AzureCredentialInvalidation.Invalidate()`
  moves a version every call reads, so a client that already holds the instance acquires again on its next request, and an
  acquisition in flight answers the callers admitted before the change but is never stored. No timer, no background
  refresh, nothing on disk. What the maintainer approved with the default: an account change made outside Scribe (`az login` as
  another account of the same tenant or subscription, or `az logout`) is seen at the next refresh, up to the token's
  remaining life less five minutes later, instead of at the next request. Entra's default access-token lifetime is "a
  random value ranging between 60-90 minutes" and "varies depending on the client application requesting the token, the
  resource the token is issued for, and whether Conditional Access is enabled in the tenant"
  (<https://learn.microsoft.com/entra/identity-platform/configurable-token-lifetimes>), so the window is not a fixed bound.
  `CachingCliTokenCredentialTests` pins every rule on synthetic credentials; no test runs `az`.
- **Azure CLI token requests are serialized** through `AzureCliProcessCoordinator`: `az` shares one
  token cache, and concurrent processes made it time out on multi-tenant machines. A service
  principal never shells out, so it skips that path.
- **Service principal mode deliberately hides ARM discovery.** Enumerating subscriptions and
  deployments is a control-plane operation needing `Reader` across the subscription, while
  inference only needs a data-plane role on the one resource. Requiring only the smaller grant is
  what makes the feature approvable in a locked-down tenant, so that mode takes the endpoint and
  deployment name by hand. Don't "fix" this by adding discovery.
- **Roles that actually work** (assign by GUID; Microsoft renamed the Foundry ones):
  **`Foundry User`** (`53ca6127-db72-4b80-b1b0-d745d6d5456d`) for a Foundry resource
  (`kind=AIServices`), including project endpoints; `Cognitive Services OpenAI User`
  (`5e0bd9bd-7b93-4f28-af87-19fc36ad61bd`) for a true Azure OpenAI account (`kind=OpenAI`).
- **Do NOT use the `Cognitive Services *` roles on a Foundry resource.** Microsoft states it
  verbatim: "Don't assign built-in roles that start with **Cognitive Services**. These roles are
  designed for accessing AI Services resources directly and don't apply to Foundry scenarios."
  `Cognitive Services User` currently still *works* against a Foundry endpoint, which is exactly why
  this doc previously recommended it. Working is not the same as supported; don't re-derive that
  recommendation from an experiment. Same page also rules out **`Azure AI Developer`** (it targets ML
  workspaces and Foundry hubs). Source:
  <https://learn.microsoft.com/azure/foundry/concepts/rbac-foundry>
- **`Azure AI User` is the old name for `Foundry User`, not a separate role.** The whole family was
  renamed (`Azure AI Owner`→`Foundry Owner`, `Azure AI Account Owner`→`Foundry Account Owner`,
  `Azure AI Project Manager`→`Foundry Project Manager`) with IDs unchanged, so **always assign by
  GUID** while the rename rolls out.
- `Azure AI Inference Deployment Operator` has **zero** dataActions despite the name;
  `Cognitive Services Contributor` can create deployments but not call them; and
  `Foundry Project Manager` cannot deploy models despite one Microsoft scenario table saying it can
  (the per-permission reference wins).
- The role goes on the **account resource** even for a project endpoint; a project is not a separate
  assignment scope for inference.
- **Role propagation outlasts the documented five minutes.** A fresh assignment on a Foundry
  resource took closer to ten before the data plane stopped returning 403. Do not diagnose a 403 as
  the wrong role until the assignment has existed for at least that long; swapping roles during the
  window destroys the evidence about which change worked. This exact trap cost a live debugging
  session, and is why `TextCleanupService.DescribeAzureFailure` now leads with propagation rather
  than "check az login".
- Entra auth requires the resource to have a **custom subdomain**; a regional endpoint rejects the
  token regardless of roles.
- The client secret is DPAPI-encrypted at rest via `DpapiProtectedStringConverter` (same as the API
  keys). **Never** write it to an environment variable, a `.env`, or a script: those are plaintext
  on disk, and persistent `AZURE_CLIENT_*` variables would hijack every other Azure tool on the box.
- User-facing setup lives in `docs/service-principal-setup.md` and is linked from Settings.

## Start with Windows (read before touching the switch or the startup task)

- **The switch applies the moment it is flipped.** `StartupToggle` saves the preference first, as a
  one-field write (`StartupPreference.PersistAsync`, through `ISettingsRepository.Update` on a worker
  thread), then asks Windows. The switch is disabled while it applies, a second flip is refused until the
  first finishes, a failure reverts it, and it shows what Windows reports and why. Save never changes
  Start with Windows and Cancel does not undo it; a flip is also refused while Save runs and while
  Scribe runs on defaults because the saved settings could not be used (see Settings document).
  Microsoft's toggle guidance says a toggle takes effect
  immediately; the old switch applied only at Save, after validations that could stop Save, so a change
  could be lost without a word.
- **Windows' own choice always wins.** The package startup task is declared disabled, so a fresh
  install stays opt-in; startup enables it only to migrate an existing opt-in and otherwise never
  touches it, and `RequestEnableAsync` shows no consent dialog for a packaged desktop app and never
  overrides a user's disable. For the direct download, the Run value alone does not say whether Windows
  will launch it: Windows keeps the Task Manager and Settings choice under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run`, which Scribe reads
  (undocumented; the low bit of the first byte means turned off by the user) and **never writes**. When
  Windows reports Scribe turned off there, the switch is locked and points to Windows Settings.
- **Isolated mode never touches the installed app's registration.** With `SCRIBE_DATA_DIR` (or an
  explicit root) the instance never reconciles Start with Windows at launch, because its preference
  belongs to a scratch profile while the Run entry or package task belongs to the installed app; an
  explicit flip of the Settings switch still applies. `AppPaths.CreateForStartup` probes an isolated
  root and throws `IsolatedDataFolderException` instead of falling back under `%LOCALAPPDATA%`, and the
  app says so and closes. `AppPaths.IsIsolatedRoot` is the one definition of isolated mode, used by
  startup registration, the Foundry Local data directory and that probe.

## Releases & Velopack (gotchas)

`build/pack.ps1` publishes a self-contained app for each requested architecture (`-Architecture
x64|arm64|all`), bundles the matching overlay self-contained into the payload under `Overlay\`,
packs with Velopack, and (with `-Publish`) uploads to GitHub Releases.
Production artifacts are intentionally unsigned. Packaging must not access a certificate
store, GitHub signing secrets, or a publisher trust bundle.

- **The word pack library model ships only with W-V's vocabulary publication.** Before cutting
  a release, check whether the W1b integration commit ("Integrate the library model's parts", first on
  `win/libraries-integration`) is an ancestor of the release head (`git merge-base --is-ancestor <integration commit>
  <release head>`); if it is, W-V's approved head (a9e0b9e, on `win/libraries-wv-r3`) must be an ancestor too, checked
  the same way, or the release is refused. Until the Store rows of the desktop gate are observed, the release notes say
  the Store build's library journal is unverified (see Word packs).
- **The old Libraries page's containment stays gone.** `LegacyLibraryPageContainment` held the 0.4.4 Libraries page's
  switches read-only until the Word packs page replaced it. It must remain absent from release heads (`git grep
  LegacyLibraryPageContainment -- src tests` returns no matches), and word pack switches are saved only through the
  library payload, never by a settings-only write of `EnabledDictionaryLibraryIds`.
- **A `VersionSuffix` set in `Directory.Build.props` marks a test build and keeps it off the Microsoft Store.** A build such
  as `0.5.4-ollama.1` (shipped once, to test the 0.5.4 fix on one machine) sorts above the released 0.5.3, so an install
  updates to it, and below the real 0.5.4, which supersedes it. `pack.ps1` refuses `-Publish` for it, and `release.yml`,
  `store.yml` and `pack-msix.ps1` throw while a suffix is set, so even a stray `v*` tag cannot reach the Store. Hand the
  Setup.exe over as an asset of a prerelease whose tag does not start with `v` (a `v*` tag starts the Release workflow, then
  the Store hand-off; Setup.exe is far over the 100 MB a branch can hold); the app's update feed ignores prereleases. Delete
  the prerelease and its tag, and unset the suffix, when the fix ships as a real release.
- The script derives `-Version` from `Directory.Build.props` when omitted and rejects an explicit
  value that does not match `<VersionPrefix>`.
- Installer branding (`--icon`, `--packTitle`, `--packAuthors`) is read from
  `Directory.Build.props` and `src/Scribe.App/Assets/scribe.ico`, so shipped metadata cannot drift
  from the project file. Never hardcode the title, author, or icon path in the pack arguments.
- `vpk` **refuses to pack an equal/greater version that already exists** in `releases\`.
  To repack the same version, delete that version's `*-full.nupkg`, `*-delta.nupkg`,
  `Scribe-win-<arch>-Setup.exe`, `Scribe-win-<arch>-Portable.zip`, and `releases.win-<arch>.json`
  but keep the older `*-full.nupkg`s so the delta can build.
- One Velopack channel per architecture, `win-x64` and `win-arm64`, so an install only ever
  receives updates built for its own silicon. The full nupkg is large (about 650 MB when last
  measured, before 0.5.17 added Parakeet Unified's 663 MB uncompressed, with the overlay adding about 90 MB
  self‑contained; 0.4.3 cut the overlay's uncompressed payload from 224 to 169 MiB on x64 by referencing
  only the Windows App SDK components it uses); the delta is small (~86 MB) unless a model changes. GitHub
  refuses a release asset over 2 GiB, so watch the full nupkg and Setup.exe when adding a model.
- **`vpk` is pinned to the Velopack package version**, as docs.velopack.io recommends. `pack.ps1` reads
  the `Velopack` version from `Directory.Packages.props` and calls `Sync-ScribeVelopackCli` from
  `scripts/Velopack-Cli.ps1` before anything else: the installed version is read with
  `dotnet tool list`, which works offline, and the feed is contacted only when vpk is missing or at a
  different version, so a machine that already has the right vpk can pack offline. Never go back to an
  unpinned `dotnet tool install -g vpk`, which on a clean runner takes whatever is newest.
- Each release's notes live in `docs/release-notes-<version>.md` (this release:
  `docs/release-notes-0.6.0.md`). Neither workflow reads the file; copy it into the GitHub release body.
- The release workflow downloads the latest prior stable full nupkg before packing so a clean
  hosted runner can produce the delta package. `pack.ps1` requires the delta whenever a prior
  full package is present.
- To publish without a rebuild, capture the token first (`$t = (gh auth token | Out-String).Trim()`,
  see Environment notes) and run
  `vpk upload github -o releases --channel win-x64 --repoUrl https://github.com/ChrisMcKee1/scribe --publish --releaseName "Scribe <ver>" --tag v<ver> --targetCommitish main --merge --token $t`.
  Repeat per channel; each architecture uploads separately.

### Manual release (GitHub Actions credits exhausted)

The hosted workflow is not always available. To cut a release entirely from this machine:

```powershell
# 1. main must already carry the version bump and the tag
./build/pack.ps1                       # version comes from Directory.Build.props

# 2. publish the release and upload every asset
$t = (gh auth token | Out-String).Trim()
vpk upload github -o releases --channel win-x64 `
    --repoUrl https://github.com/ChrisMcKee1/scribe --publish `
    --releaseName "Scribe <ver>" --tag v<ver> --targetCommitish main --merge --token $t
```

A delta package only builds when the previous version's `*-full.nupkg` is present in `releases\`;
download it from the prior GitHub release first, or the upload ships a full package only.

## Microsoft Store (MSIX, not MSI)

`build/pack-msix.ps1` builds the Store package. **Do not build an MSI**: the Store accepts either
an MSIX or an existing `.exe`/`.msi`, so an MSI would be a third installer to maintain with no
benefit over the Velopack `.exe` we already ship.

MSIX is the chosen path because Microsoft signs and hosts it for free, which removes the
SmartScreen friction the unsigned Velopack installer carries, and because it is the only option
supporting S Mode and Windows 11 backup and restore. See issue #42 for the full comparison.

**Free Microsoft signing is MSIX only.** This is the single most misunderstood point, so do not
re-litigate it from memory:

| Path | Who signs | Cost |
| --- | --- | --- |
| Store, MSIX | Microsoft re-signs after certification | free |
| Store, MSI or EXE | **you must Authenticode-sign before submission**, chaining to a CA in the Microsoft Trusted Root Program; self-signed is rejected | $150-500/yr, or Azure Artifact Signing ~$10/mo |
| Direct download (our GitHub Releases) | you | same as above |

Choosing an MSI therefore *buys* a signing bill rather than avoiding one. Azure Artifact Signing
(~$9.99/month) is the option worth considering for the GitHub Releases channel, which the Store
never covers; note it builds SmartScreen reputation over weeks rather than granting instant trust.

- The script needs `makeappx.exe` from the Windows SDK. It never touches a certificate: Store
  packages are signed by Microsoft after upload.
- Store identity metadata is recorded in `Directory.Build.props`: the technical identity is
  `53984VeteranApps.ScribeAI` / `CN=A4B26056-B631-480C-912C-5EF24F1CBD6B`, the reserved display
  name is `Scribe AI`, and the public publisher is `McKee AI Solutions`. These values must match
  Partner Center exactly; the package family name is derived from the technical identity.
- MSIX versions are four-part and the revision field is reserved for the Store, so it is always
  `<VersionPrefix>.0`.
- Store logos are generated from `docs/icon.png` at build time so the listing artwork can never
  drift from the in-app brand mark.
- Store-installed packages are detected through Windows package identity. `UpdateService` then
  disables the Velopack/GitHub update path, and `StoreUpdateService` takes over the "check for
  updates" button using `Windows.Services.Store`. That check is gated on
  `Package.Current.SignatureKind == Store`, not merely on being packaged: the Store re-signs what it
  publishes, so a sideloaded MSIX carries our own signature and the Store has no record of it.
  Calling those WinRT APIs is why `Scribe.App` targets a Windows-versioned framework (`net10.0-windows10.0.22000.0`).
- `docs/microsoft-store-submission.md` is the working Partner Center checklist and contains listing
  copy, certification notes, screenshot order, and the remaining pre-submission decisions.

### Submitting to the Store

`.github/workflows/store.yml` builds the MSIX and submits it through the
[Microsoft Store Developer CLI](https://learn.microsoft.com/en-us/windows/apps/publish/msstore-dev-cli/overview).
**It runs automatically after a successful Release**, and can also be dispatched by hand.

The hand-off is a `gh workflow run` call at the end of `release.yml`, **not** an `on: release`
trigger here. That is load-bearing: the release is created with `GITHUB_TOKEN`, and events raised
by `GITHUB_TOKEN` do not start new workflow runs. `workflow_dispatch` and `repository_dispatch` are
the only two exceptions. An `on: release` trigger would read as correct and never fire once.

Still true, and the reason the workflow used to be manual: once a submission is created through the
API it **must not** be edited in Partner Center, or the API can no longer commit it. Pick one path
per release, the workflow or a manual upload, never both. Set the repository **variable**
`STORE_AUTO_SUBMIT` to `false` to go back to manual uploads without touching any YAML.

Repository secrets it needs (Settings > Secrets and variables > Actions):
`STORE_TENANT_ID`, `STORE_SELLER_ID`, `STORE_CLIENT_ID`, `STORE_CLIENT_SECRET`, `STORE_PRODUCT_ID`
(the 12-character Store ID from Partner Center > Product management > Product identity). The first
four come from an Entra app registration associated with the Partner Center account. Two different
Partner Center pages are involved and they are easy to confuse: the tenant is linked under
**Account settings > Tenants**, and the application is added under **Account settings > User
management > Microsoft Entra applications**. The client secret can be generated on either that
Partner Center page ("Add new key") or in the Azure portal under the app registration's
Certificates & secrets. **No PAT is involved.** Until all five exist the workflow
fails fast, before packaging, with the list of what is missing. `release.yml` skips the hand-off
entirely when they are absent and leaves a warning annotation on the run.

Constraints that are easy to trip over:
- The API **cannot** be used on a product that uses **mandatory app updates**; it returns HTTP 409.
- The app must already have **one completed manual submission**, including the age ratings
  questionnaire. Scribe satisfies this.
- MSIX packages may be up to 25 GB, so our package is fine (~650 MB per architecture, ~1.3 GB for
  the combined `.msixbundle` that actually gets uploaded, before 0.5.17 added about 663 MB per
  architecture uncompressed for Parakeet Unified), but the upload uses an Azure
  blob SAS with its own expiry; a very slow upload needs a fresh submission GET rather than a retry.
- **MSIX only.** The `api.store.microsoft.com` submission API documented for MSI/EXE apps does not
  handle MSIX, and the `microsoft/store-submission` action is unmaintained (still `node16`) and has
  no MSIX upload path. Use `microsoft/microsoft-store-apppublisher` as the workflow does.

Both installers are kept on purpose. The Store is the recommended path (Microsoft signs it, so
there is no SmartScreen friction), but Store certification adds latency to a hotfix, a low-level
keyboard hook plus microphone capture is the kind of profile that attracts policy review, and many
managed corporate devices block the Store outright. The direct download is the escape hatch for all
three. Where the real `%LOCALAPPDATA%\ScribeData` exists, both installs share it, so a user can move
between channels without losing settings, dictionary, or history; a fresh Store-only install may have
it redirected into the package instead (see AppData write virtualization below).

### AppData write virtualization

`Environment.GetFolderPath(LocalApplicationData)` is virtualized for a packaged Win32 app, though it is
easy to assume otherwise. On Windows 10 1903 and later, a folder a
packaged app *creates* under `AppData` is redirected into
`%LOCALAPPDATA%\Packages\<family>\LocalCache\Local\`. Reads come back through a merged view, so the
app sees its own path and everything works, but File Explorer, running outside the container, sees
nothing at `%LOCALAPPDATA%\ScribeData`.

Verified directly against the shipped 0.3.10 Store package:

```powershell
Invoke-CommandInDesktopPackage -PackageFamilyName '53984VeteranApps.ScribeAI_e3jkm6dfkwwbm' `
  -AppId 'Scribe' -Command 'cmd.exe' -Args '/c mkdir "%LOCALAPPDATA%\Probe"'
# %LOCALAPPDATA%\Probe                                     -> does not exist
# %LOCALAPPDATA%\Packages\<family>\LocalCache\Local\Probe   -> exists
```

The cost was a support dead end: a Store user asked for `%LOCALAPPDATA%\ScribeData\logs` correctly
reported that the folder was not there, and the bug behind the request went uninvestigated. It
never reproduced on a dev machine because redirection only applies to **new** folders, and any
machine that has also run the Velopack build already has a real `ScribeData` for the package to
write straight into.

**No folder is exempted any more.** 0.3.11 and 0.3.12 excluded `$(KnownFolder:LocalAppData)\ScribeData`
with `virtualization:ExcludedDirectory`, which needs the `unvirtualizedResources` restricted
capability. The Store denied that capability (policy 10.6.3, 2026-08-27), so 0.3.13 removed the
exclusion and `build/pack-msix.ps1` declares neither; do not add them back. Every install that already
has a real `ScribeData` keeps using it, and a fresh Store-only install lands in the package's
`LocalCache`. What makes that livable is **reporting the folder that really exists**, below. The
one-time migration in `AppPaths` from `VirtualizedRootDir` (written for the exclusion) is still
there; it copies a database only into a root that has none and library files only where the name is
free, so it never overwrites anything.

**Two families of path, and they are not interchangeable.** `AppPaths` exposes `RootDir`/`LogsDir`/
`DatabasePath` alongside `EffectiveRootDir`/`EffectiveLogsDir`/`EffectiveDatabasePath`:

- **Scribe's own file I/O uses the plain ones.** Inside the container the merged view resolves them
  correctly whether or not redirection is on. Pointing internal I/O at the package store would work
  on a redirected install and break on every install that is not redirected.
- **Anything handed outside the process uses the `Effective` ones**: the About page text boxes, the
  Copy buttons, `OpenFolder`, and the session banner. Explorer and the clipboard live outside the
  container, so the plain path is the one that reads as "that folder isn't there".

`EffectiveRootDir` comes from an actual **probe** in `EnsureCreated` (write a uniquely named marker
through `RootDir`, look for it at the package-store twin, delete it), not from inference. It has to
be, because the answer differs per machine: redirection applies to folders the app *creates*, so a
PC that has also run the direct-download build already has a real `ScribeData` and is not
redirected, while a Store-only PC is. Both cases verified against the live 0.3.10 package.

## GitHub release automation

`.github\workflows\release.yml` validates that the source version matches the tag and that
the release commit is current `origin/main`. A pushed `v*` tag tests, packages, and publishes;
a manual dispatch retains the generated artifacts without creating a GitHub Release.

For a same-version replacement, remove the old release and tag only after the replacement
commit and local artifacts are ready. Recreate the annotated tag at current `main`, let the
workflow publish it, then verify every remote asset before reinstalling. Existing installations
at that same version will **not** auto-update; they need a manual installer run.

## Branding and icons

The tray icon, window icon, installer, and Add/Remove Programs entry all resolve to one brand
mark. Changing it means changing every one of these together:

- **Every brand colour lives in `Scribe.Core.Appearance.ScribeBrand`**: Ink `#07142F`, Paper `#FCFCFC`, Signal
  `#1C83FE`, Slate `#6B7689`, the processing dots, both accent sets and the pill's colours. The overlay process and the
  icon files cannot reference Core, so tests compare their literals with it (`ScribeBrandTests`, `TrayIconAssetTests`,
  and the overlay's colour scan).
- **Tray states:** idle is the brand icon; recording is the only state that lights the tile (a Signal tile, white
  capsule, Ink waveform, and at 16 to 24 px a plain capsule); processing is an Ink tile with three large dots and no
  microphone; paused is a Slate tile with two large Paper pause bars. Each file carries 16, 20, 24, 32, 40, 48, 64, 128
  and 256 px frames: DIB below 256, PNG at 256, hand-tuned and left-right symmetric at 16 to 40 px.
  `scripts/New-TrayIcons.ps1` generates them deterministically, so rerun it after changing `ScribeBrand` or the idle
  icon, and commit its output. `src/Scribe.App/Assets/scribe.ico` keeps every frame it had byte for byte and gains 20 and
  40 px frames; it is also the executable, installer and shortcut icon.
- All four icons are **embedded resources** (`Scribe.App.Assets.*.ico`) loaded by `Tray/TrayIcons.cs`, so an upgrade
  replaces them atomically with the executable and can never leave stale artwork beside the new binary. Each state keeps
  one template icon, never handed out, and every state change makes a fresh icon over its bytes, so the 97 to 117 KB .ico
  is not copied (a Large Object Heap array) on each change.
- **`TrayIcons` loads the frame for the notification area's real size**: `GetSystemMetricsForDpi(SM_CXSMICON, dpi)` at
  the primary monitor's effective DPI, instead of handing the shell the 64 px frame to scale down. `TrayIconHost` sets
  the icon again when that size changes (`SystemEvents.DisplaySettingsChanged` and `UserPreferenceChanged`). The
  fresh-icon ownership rule in the class remarks still holds.
- **The brand mark in windows** is `docs/icon.png`, linked into Scribe.App as the resource `Assets\scribe-mark.png`: the
  title bars of Settings, Add to dictionary, Welcome and Clean up unused terms, the About header and the Welcome header.
  On Welcome its five bars rise once over 600 ms when the window loads, only with Windows "Animation effects" on and
  outside a contrast theme; they finish at once if the window is minimized, hidden or closed, and then the real bitmap
  shows. `scripts/New-WelcomeMark.ps1` makes `Assets\scribe-mark-nobars.png`, the mark without its bars, for that
  overlay. The bitmap stays as it is in a contrast theme, as Windows' own app icons do.
- **The Settings rail's selected icon is drawn filled,** in the planned selection indicator colour while the flag is on.
  **The recording indicator's position picker** is a miniature ink pill: outlines at rest, and the selected place shows
  the face, the listening edge and three level bars; in a contrast theme it uses `Highlight`, `HighlightText` and
  `WindowText`.
- `<ApplicationIcon>` in `Scribe.App.csproj` sets the executable icon, which is what the uninstall
  entry's `DisplayIcon` and every shortcut resolve to.
- `docs/icon.png` is the README mark and the source for the generated Store logos.
- Windows caches shortcut and search artwork aggressively, so `Infrastructure/ShellIconCache.cs`
  calls `SHChangeNotify` after install, update, and restart. Without it an upgraded install keeps
  showing the previous icon until the cache expires.

## Architecture support (x64 and ARM64)

Scribe ships **two architectures from one source tree**. The failure mode of getting this wrong is
invisible at build time: Windows on Arm silently emulates an x64 binary, so a mispackaged build does
not crash, it just runs slower and drains battery. That is why the checks below are enforced
mechanically rather than by review.

- **Every project declares `RuntimeIdentifiers=win-x64;win-arm64`, and none pins `PlatformTarget`.**
  A hardcoded `x64` silently produces an x64 assembly inside an ARM64 publish. Do not add one back.
- **The sherpa-onnx native runtime is architecture-specific and both packages use the same DLL file
  names.** Exactly one may ever be referenced. `Scribe.Core.csproj` computes `ScribeNativeRid` from
  the effective RID and selects one; referencing both drops two different-architecture
  `onnxruntime.dll`s into the same folder. An unsupported RID fails the build with an explicit error
  rather than silently producing a payload with no native engine.
- **`RuntimeIdentifier` is never empty in practice**: the SDK defaults it to
  `NETCoreSdkRuntimeIdentifier` (the host). So a plain `dotnet build` on an ARM64 box is already an
  ARM64 build; that is what makes CI on `windows-11-arm` work with no special casing.
- **The overlay must match the app's architecture.** It is a separate process, so an x64 pill beside
  an ARM64 app runs emulated. WinUI has no AnyCPU story: `Platform` is required (`x64` or `ARM64`)
  and the csproj derives `RuntimeIdentifier` from it so the two can never disagree.
- **`scripts/Payload-Architecture.ps1` asserts payload purity at pack time**, reading the PE COFF
  machine field directly (no `dumpbin`, which needs the C++ workload). Both installers call it.
  Verified working: it accepts a real ARM64 payload and rejects that same payload when claimed as
  x64.
- **A decode through the real native engine is what proves it works.** `tools/Scribe.AsrCheck` decodes
  generated speech through `TranscriptionService`, and CI runs it on both architectures against speech
  from `scripts/New-SpeechFixtures.ps1`, followed by the quick scenario suite. The model-dependent unit
  tests load sherpa-onnx and Silero too, but only when models are found (`SCRIBE_MODELS_DIR`, which CI
  sets, or the repository's models folder); without them they pass vacuously, so a green local test run
  on a machine without models says nothing about the native engine.
- **Fixture phrases avoid numbers, dates and times on purpose.** Scribe's editorial rules correctly
  rewrite "three thirty" as "3.30", which scores as a mismatch and blunts the threshold that is
  meant to catch a broken native.

### NPU: used for cleanup, deliberately not for speech

Two different engines run on this machine and they make opposite choices, so be precise about which
one a question is about.

**Speech decoding (sherpa-onnx / Parakeet) stays on the CPU on every machine**, and that is a
measured decision, not an omission. A Hexagon HTP port of our exact model exists
(`trsdn/parakeet-tdt-0.6b-v3-htp-int8-16s`) and benchmarks at **23-26x realtime for short audio
versus ~25x for CPU INT8 on the same chip**, and no faster for push-to-talk. It only wins on long
audio via chunking. The cost to adopt it would be: encoder only (decoder and mel preprocessing stay
on CPU), a 631 MB context binary on top of what we ship, a fixed 16 s window forcing
chunk-and-stitch, six helper DLLs where a missing one crashes with `STATUS_STACK_BUFFER_OVERRUN`,
and a binary device-gated to Snapdragon X Elite that will not run on other Qualcomm parts without
recompiling through Qualcomm AI Hub. **Do not re-derive "we should use the NPU" from the fact that
one exists.** The real NPU win is power draw, not latency; revisit if a shorter-window encoder lands.

**AI cleanup (Foundry Local) does use the GPU or NPU when one is available**, but Scribe never
chooses: the SDK performs hardware detection and picks the execution provider itself. See the
Foundry Local section below.

`ComputeCapabilityReport` reports process/OS architecture, emulation, and any NPU Windows lists
under the `ComputeAccelerator` device class (`{f01a9d53-3ff6-48d2-9f97-c8a7004be10c}`), which every
vendor registers into. **An empty result is the normal answer on most PCs and is never an error.**

The one genuinely actionable case the report drives is **emulation**: an x64 build on an ARM64 OS
gets a warning in the log and a caution line in Settings, Diagnostics telling the user to install the
Arm64 build.

## Foundry Local (on-device cleanup)

**The SDK owns hardware selection. Do not try to take it back.** Microsoft's architecture reference
is explicit: "The Core API automatically identifies available hardware and chooses the best
execution provider for each model." There is no supported override, so Scribe *reports* the choice
rather than offering one. The one exception is a model a 1.x build moved to its CPU build (see "A fallback
remembered by a 1.x build" below): Scribe then asks for the build the SDK itself ranks first for this hardware,
setting aside only its preference for a build already downloaded. Supported providers and their device types:

| Execution provider | Device |
| --- | --- |
| NVIDIA CUDA, NvTensorRTRTX | GPU |
| WebGPU (via Dawn), Intel OpenVINO | GPU |
| Qualcomm QNN, AMD Vitis AI | **NPU** |
| CPU | always available as fallback |

**Foundry Local 2.x is one package, `Microsoft.AI.Foundry.Local`, with WinML built in.** Until 1.2.4 Windows needed
the separate `.WinML` package; 2.x folded it in (the release notes' migration table says "Remove `.WinML`"), bundling
the reg-free WinML runtime (`Microsoft.Windows.AI.MachineLearning.dll`), so execution-provider plugins still come from
the OS and Windows Update with driver negotiation, which is what reaches an NPU. Scribe still registers them itself
(`DiscoverEps`, `DownloadAndRegisterEpsAsync`) before the first catalog read; on an RTX 5080 that is TensorRT-RTX, CUDA
(new with 2.x) and WebGPU. The in-process OpenAI-style clients are obsolete (removal at the end of 2026); Scribe uses the
local web service, whose OpenAI contract 2.x keeps. The package brings `Microsoft.ML.OnnxRuntime` 1.30.0 and GenAI 0.17.1,
and that `onnxruntime.dll` is now the one speech recognition runs on too (see the dependency rules). The tree targets
Windows 11; `net10.0-windows` on its own silently means `net10.0-windows7.0`.

**What 2.1.0 does with a request, measured (0.5.2, RTX 5080).** It honors `max_completion_tokens`, so no legacy
`max_tokens` is patched in, and `reasoning_effort: "none"` turns thinking off: Qwen3.5 4B spent all 2,048 output tokens
thinking (33 s) on a one-sentence edit without it and answered in 0.58 s with it, so `ApplyOnThisPcGeneration` sends it
to Foundry Local as it does to Ollama. The first request after a load pays a one-time cost (4.4 s for Qwen2.5 1.5B on
TensorRT-RTX); the readiness probe absorbs it at setup.

**RTX 50 series cards need cuDNN attention off.** On compute capability 9.0 and later, ONNX Runtime prefers cuDNN's
attention kernel for GroupQueryAttention unless one is chosen, and with 2.1.0 on an RTX 5080 it failed every request to
Qwen3 4B's CUDA build ("Non-zero status code returned while running GroupQueryAttention node ...
cudnn_flash_attention.cc") and gave Gemma 4 E2B a 16 s first request (1.3 s without). `FoundryRuntimeEnvironment` sets
`ORT_ENABLE_CUDNN_FLASH_ATTENTION=0`, which ONNX Runtime documents as turning that kernel and its preference off, before
the manager exists, unless the user set the variable. It chooses ONNX Runtime's attention kernel inside the CUDA
provider, not a provider, so the rule that the SDK picks the provider stands.

**A graphics card build that fails its first request falls back to its CPU build, for the session.** ONNX Runtime's
"failed to create generator" or "Non-zero status code returned while running" in the probe's failure
(`MentionsGpuBuildFailure`) demotes it, and the failed build is unloaded first, since it shares the family alias the
single-model rule keeps. That fallback is kept in memory only (`_sessionFoundryDemotions`): ONNX Runtime words every
failure inside a model step that way, running out of graphics memory and a driver reset included, so saving it would
move a model to the CPU for good over a busy graphics card; the next start tries the graphics card build again. Every
build Foundry Local names `<model>-<provider>-gpu` (`generic-gpu` for WebGPU, `cuda-gpu`, `trtrtx-gpu` for
TensorRT-RTX) falls back to `<model>-generic-cpu` (`FoundryModelVariant`). 2.1.0's catalog bugs on this PC: Qwen3.5
2B's CUDA build ("Invalid rank for input: position_ids") and SmolLM3 3B's chat template ("Unknown method: replace",
every build).

**Read the execution provider from the SDK (`model.Info.Runtime.ExecutionProvider`), never from the
alias text.** `FoundryExecutionProviders` maps a provider to a device type for display. Alias
suffixes only ever spell `cpu` or `gpu`, so inferring from them cannot express an NPU at all. The
alias-shape helpers in `FoundryModelVariant` exist only for the case where a variant has already
failed to load and the SDK's answer is unavailable.

**Curated aliases are family names.** `qwen3-1.7b` resolves at load time to a hardware variant such
as `qwen3-1.7b-generic-gpu:2`. Anything matching on the configured alias will miss every real user,
which is exactly how the first GPU fallback shipped broken.

**The WebGPU shader crash is real and not vendor specific, at least on 1.x.** A `QuickGelu` / "Failed to create a
WebGPU compute pipeline" failure reproduced on Snapdragon Adreno, on Intel Lunar Lake and (0.5.2's
local benchmark, SDK 1.2.4) on an NVIDIA RTX 5080, for every Qwen3, Qwen3.5, Phi-4 Mini and Mistral NeMo build.
With 2.1.0 on the same RTX 5080, Qwen3 1.7B's WebGPU build ran without it (three dictations, about 78 tokens a second
against its CUDA build's 110); the other WebGPU builds were not retested. Scribe demotes to the CPU build
automatically and remembers it in `foundry-local-demotions-v2.json` (`FoundryDemotionReset.FileName`) on the shader
failure and on the provider-unavailable failure at load; a build ONNX Runtime cannot run at inference falls back for
the session only (above).

**A fallback remembered by a 1.x build is not applied.** 1.x builds kept theirs in `foundry-local-demotions.json`
(`FoundryDemotionReset.LegacyFileName`); on an NVIDIA card 0.5.1 moved every Qwen3 and Phi-4 Mini model there after the
WebGPU shader failure. The file is left in place for a rollback, whose SDK it describes. Setting the entry aside alone
would not help: the SDK prefers a build already downloaded, so the model would resolve straight back to its cached
WebGPU or CPU build (and on 2.1.0 the WebGPU build now answers its probe, so nothing would demote it). So while a model
has a 1.x entry, `ChooseFoundryBuild` selects the build Foundry Local would pick on a new install: the first of the
family's variants, in Foundry Local's own order, whose execution provider is registered here, other than the CPU (on
the RTX 5080, `qwen3-1.7b-cuda-gpu:2`, 0.70 s against 12.6 s on the CPU), downloading it if it has to. It works out the
fallback, the CPU build 1.x chose, whatever is selected now (the SDK keeps one model object per family for the process,
and the chosen build is its own choice at later starts once downloaded). If the chosen build cannot be downloaded or
loaded, or fails its first request for any reason (`TryFoundryReselectFallbackAsync`, which runs before
`TryDemoteFoundryGpuAsync`), the fallback serves until Scribe restarts and the next start tries again. The entry is
settled, with a blank 2.x entry that hands the model back to Foundry Local's own choice, only by a conclusive start
(`FoundryOutcomeConclusive`): every execution provider registered (`EpDownloadResult` reported success and no failed
provider; the catalog lists builds only for the providers that registered) and the chosen build served. A WebGPU shader
failure of the chosen build on a conclusive start is remembered, which settles it too; any other outcome waits for a
later start. An exact variant id is never reselected; its entry is settled by any start on which every provider
registered.

**The default model is chosen for the GPU paths that actually run.** On NVIDIA RTX, Foundry Local's
TensorRT-RTX builds are the fastest (the catalog has them for the Qwen2.5 family and Phi-3.5 Mini); since 2.x the
CUDA builds run too, which brought Qwen3 4B and Phi-4 Mini from 16 s on the CPU to under 0.8 s. So
`CleanupModelCatalog.DefaultAlias` is `qwen2.5-1.5b` (0.37 s on the GPU, 6.7 s on the CPU); a first setup on an RTX
card with 12 GB or more starts from `qwen3.5-9b` (`VeryLargeGpuAlias`, through its CUDA build: 86.9 at 0.98 s against
`qwen2.5-7b`'s 81.3 at 0.55 s in the December 2026 pool, a 7.0 GB download, overlapping ranges), and one with 8 to
11 GB from `qwen2.5-7b` (`LargeGpuAlias`), since the desktop already holds about 4 GB of the card. Re-measure with the local benchmark before moving either, and change `FoundryModelChoices`' size table
and the catalog tests with it. The SDK prefers a build already downloaded: once a family's CPU build is cached, its
alias resolves to it even where a GPU build could run (measured with Qwen3.5 0.8B on 2.1.0). Scribe sets that
preference aside only for a model a 1.x build demoted (above).

**Nothing downloads by browsing.** Opening the AI page or picking Foundry Local in the provider list
starts nothing. Only Set up Foundry Local, Load, or saving with cleanup on may initialize the runtime,
which fetches several GB of execution-provider runtimes the first time. Keep any new UI behind the
same rule.

**One app-data directory, resolved once.** `FoundryLocalStorage.ResolveAppDataDir(AppPaths)` returns
`%USERPROFILE%\.Scribe`, the SDK's own `{home}/.{AppName}` default and where existing installs already
keep their downloads, or `<data root>\foundry` in isolated mode (`AppPaths.IsIsolatedRoot`). That one
value is both `AppDataDir` in the first configuration the process creates (the SDK manager is a
process-wide singleton) and the only root reclaim may delete under. Models live in `cache\models`
below it and execution-provider downloads in `ep` (observed on real installs, not documented by the
SDK). Never move the default: every existing download would be orphaned and fetched again.

**Scribe gives the disk back by rule.** `FoundryStoragePolicy` decides (pure, with a test of every
combination) and `FoundryStorageJanitor` deletes:
- Saving a provider other than Foundry Local unloads the models, stops the web service Scribe
  started, removes the models Scribe downloaded and deletes the execution-provider downloads; any of
  those loaded in this process are deleted at the next start instead.
- Switching Foundry Local models deletes the other models once the new one is in use.
- Switching AI cleanup off while Foundry Local stays selected, the tray toggle included, only unloads,
  to free memory; the files stay so switching back is quick.
- At startup with another provider saved, whatever earlier sessions left is reclaimed. With Foundry
  Local saved, cleanup off and no model cached, the runtime came from browsing and is deleted (reason
  `RuntimeWithoutModel`). With models cached, the selected alias's variants and the runtime stay, and
  every other alias goes once the selected model is serving.
- While another provider stays saved nothing is reclaimed mid-session, and queued reclaim, unload and
  keep-only work drops out if the user explicitly loaded or listed models after it was scheduled.
- The janitor renames a directory to a `.reclaim-` tombstone before deleting it, which Windows refuses
  while a file inside is open. It refuses anything outside the root and any junction or symbolic link
  on the way, and leaves whole a directory holding a module loaded in this process.

**Disposal is a contract.** Every `TextCleanupService` entry point holds a `CleanupOperationTracker`
lease. Disposal closes admission, cancels through the lifetime token and waits up to 5 s for every
admitted operation, superseded initializations and storage work included, and only then releases
shared resources, inside `Task.Run` so a blocked single-threaded synchronization context cannot
deadlock it. Anything still running after 5 s keeps its resources until process exit
(`LeftToProcessExit`, logged as counts) rather than having them disposed while in use.

**Every reason has two forms.** `CleanupReason` builds a safe form (fixed phrases, provider or model
id, HTTP status) for `FailureReason`, `SkipReason` and the status reason, which reach logs, trace tags
and the overlay, and a form that may name the host or quote the endpoint, for `StatusDetail` and
`CleanupResult.DisplayDetail` only. Settings shows the detail, and the controller records
`DisplayDetail ?? reason` in the local failure log; neither is ever logged or exported.

**Reclaimed space is announced.** `ITextCleanupService.FoundryStorageReclaimed` fires on a background
thread, only when something was freed, with the reason (`ProviderIsNotFoundryLocal`, `ModelSwitched`
or `RuntimeWithoutModel`), the bytes freed and counts. The app subscribes before `_controller.Start()`,
because the startup reclaim runs with the first configuration, and marshals to the dispatcher to show
the tray notice from `FoundryStorageReclaimNotice`. The log gets numbers and the reason code only.

## AI cleanup on a server on this PC (read before touching OpenAI-compatible requests)

**Ollama downloads are explicit and separate from cleanup.** The Windows AI page's Download another model
uses `OllamaModelDownloader` and the already referenced OllamaSharp SDK's streamed `/api/pull`, through the
same no-proxy, no-redirect loopback handler as `LocalServerClient`. It sends only a validated model name,
never a dictation, writing style or vocabulary, and never downloads on browsing. The public catalog is a
browser link, not scraped by Scribe. Bare names and `publisher/model:tag` names preserve their case.
A pasted `ollama run` or `ollama pull` command is parsed only as its one model argument, never executed;
extra arguments, web addresses and cloud tags are refused. Untagged names request `latest`, which a
publisher may not publish. The exact typed SDK stream error `pull model manifest: file does not exist`
has a fixed model-and-tag notice; other SDK errors keep the generic safe notice rather than guessing
a cause from arbitrary server text. Cancellation leaves parts in Ollama to resume. A stream without
`success` is a failure. After a successful download, the list refreshes without choosing a new model; only
the user's confirmation stores the choice through `ISettingsRepository.Update` and
`OllamaModelDownload.ApplyChoice`, copies those fields into the window's baseline and editing document,
and applies the settings as stored through `StoredSettingsReapply`. Never save the whole editing document
from this flow. Closing or changing the selected app cancels the download; late progress is ignored.
Saving the choice is distinct from background model readiness; the download notice points to the
AI cleanup status. `CleanupFailure.FromSettings` chooses the model for the selected place when recording
a failure, so an Ollama failure names its custom model rather than the unused Foundry Local alias.
Cloud model tags are refused, and Ollama owns the files. The macOS download UI is not implemented yet.

**Ollama's forced reasoning gets room only after a capped, unusable probe** (0.5.5).
`ProbeOllamaAsync` keeps the 16-token "ok" check for fast models. Exhausted output usage without a finish
reason, or an explicit length finish, together with no usable final answer, buys one fixed synthetic rewrite with up to
`LocalReasoningHeadroomTokens` (2,048) extra tokens, fitted to the model's context. A reported Stop at
the ceiling is a completed answer, not evidence of exhaustion; a content filter is not evidence that
more room would help. The enlarged check must explicitly report Stop, then pass the dictation sanitizer
before the initializer publishes its `LocalReasoningAllowance`; Test connection keeps the candidate's
allowance separate, and a canceled or superseded initializer publishes nothing.
`LocalRequestBudget` freezes the reserve, plain-request mode and native context with every dictation's
plan, and `OutputCeiling` is the same allowance the context planner and the wire use, across every chunk
and retry. A release or reconfiguration cannot change that plan halfway through. The enlarged probe uses
the same model-use lease, permission admission and overall validation timeout as the first, never
recursively enters another use, and carries no glossary or real dictation. Its attempt also has the normal
dictation's 25-second first-attempt bound; the ordinary probe keeps its 90-second validation timeout.
The reserve is a finite allowance, not evidence that every input can be rewritten under the time or
context bounds. No alias heuristics, persisted hint, automatic context increase, thinking trace as output,
relaxed rewrite guard or blanket larger budget for every model. Other local apps and remote services keep
their existing probe behavior.

**A reported cut answer is never a cleaned dictation** (0.5.5). `RunChunkAttemptAsync` calls `EndOf`
before the sanitizer: an SDK Length or ContentFilter, or a missing finish reason with output usage at
the declared ceiling, keeps the raw chunk and reports a failure, without retrying. A learned thinking
model also requires an explicit Stop. This check applies to dictations on every surface that
reports those fields; Copilot is sent no ceiling, so a count alone says nothing about it. An explicit
Stop at the ceiling is accepted, with or without usage. SDK defaults are not evidence from the server:
the OpenAI SDK reads a missing finish reason as Stop, so `EndOf` reads the original first choice's field
through the retained `AgentResponse`, `ChatResponse` and `ChatCompletion.Patch`. It copies or keeps no
response body of its own. Responses uses its nullable completion status and incomplete details, and
native Ollama preserves its nullable `done_reason`. OllamaSharp reads a missing count as zero, so usage
below the ceiling cannot by itself confirm completion. `CleanupCompletionEvidenceTests` pins the
original SDK metadata, and `LocalReasoningBudgetTests` the actual wire, raw fallback, exact ceilings,
candidate isolation and the production deadline. Re-run them on an SDK upgrade: `JsonPatch` is a public
experimental API, used under a local `SCME0001` suppression.
One-off usage summaries and dictionary suggestions still use their existing answer checks.

The AI page can also start `ollama serve`, with `OLLAMA_HOST=127.0.0.1:11434` (Ollama's default
loopback bind) and `OLLAMA_NO_CLOUD=1` set
on the child only (`OllamaServiceController`, one host-owned singleton). Stop kills only the process
the controller created and its children, never an existing Ollama app. An outside instance's Stop
button is disabled with why. Start and Stop belong to the host once requested; closing Settings
cancels only its reads and its wait for an action's answer, never the action. Host disposal cancels
startup and stops the owned server with a bounded wait. `OllamaOwnedProcess` puts the child in its own
non-inherited `KILL_ON_JOB_CLOSE` job at creation (`PROC_THREAD_ATTRIBUTE_JOB_LIST`), so an immediate
update restart, a crash or a force-kill also ends it and its descendants without managed teardown.
If that protection cannot be set up, nothing starts. Keep process and job ownership through a
failed stop so it can be retried; forgetting a self-exited server also closes its job and ends any
descendants it left. Download completion checks the reading its refresh returned, not the display
state another Check again can clear, and every refresh preserves an empty choice while a download
awaits confirmation. The downloader's response-body adapter binds the pull token into
reads too: the pinned SDK omits it while awaiting a progress line, which the stalled-body test pins.

`LocalAiServer.IsOnThisPc` counts an http or https address at `localhost`, `127.0.0.0/8`, `[::1]` or a
`*.localhost` name as a model on this PC, which is how most people run Ollama and LM Studio. Each rule below was
measured in the 0.5.2 local benchmark (evidence `docs/benchmarks/local-models-2026-09-29.json`), where 0.5.1's behavior cost nine models 26
points on average:

- **Automatic picks the short instructions and the 80-term budget** (`CleanupPrompt.ResolvePromptStyle` and
  `GlossaryTermBudget` take the endpoint, and so does `GlossaryHint`). The detailed instructions with a fresh
  install's two word packs came to 7,745 tokens; Ollama's default 4,096-token context silently kept the last 2,050,
  so the model never saw an instruction.
- **Generation settings match Foundry Local** (`ApplyOnThisPcGeneration`): temperature 0.1, `reasoning_effort:
  none` (Ollama turns thinking on by default and ignores `/no_think`), and the output ceiling also as `max_tokens`
  through the options' JSON patch, because Ollama ignores the `max_completion_tokens` the OpenAI package sends and a
  looping model ran to 19,711 tokens. A remote service gets none of these; `LocalAiServerTests` pins both sides from
  the wire. A server on this PC that answers the readiness probe with a 400 gets one plain probe without the two
  extra fields, and if that passes, plain requests for that server, API and model (a strict validator such as vLLM's may
  allow only low, medium or high for `reasoning_effort`; one API refusing the fields says nothing about the other,
  `PlainRequestsKey`); if it fails too, the first failure stands.
- **A recording readies the model** (`AdmittedCleanup.Prewarm`, above): Ollama unloads an idle model after 5
  minutes unless a request's `keep_alive` asks for longer (its OpenAI-compatible address honors the field, measured on
  0.34.4), which made the next dictation wait 3 to 5 s on the GPU. One readying request at a time, skipped while the
  model answered in the last 30 s, never throwing.
- **What small models wrap around an answer is removed** in `TrySanitize`: a leading bare think tag, a first line
  announcing a rewrite and the separator under it (kept when the dictation itself says "here" or "below" in its
  first words), and wrapper tags the dictation did not contain.

## Models on this PC: memory, starting, Ollama and LM Studio (read before touching the release path or LocalServerClient)

The maintainer's rules (0.5.2): a model's memory comes back when AI cleanup no longer needs it, freeing it is one click,
nothing keeps a model loaded while cleanup is off, and the first dictation after a release waits for the model with the
recording indicator saying so, rather than being typed without cleanup.

- **Ollama and LM Studio are recognized only at their exact default addresses** (`LocalAiServer.AppAt`: http, this
  PC's own name, port 11434 or 1234, path `/v1`), **saved without an API key** (`CustomServiceFields.SavedApp`).
  Settings shows them under "On this PC" and saves them as `CleanupProvider.OpenAiCompatible` at
  `LocalAiServer.OllamaAddress` or `LmStudioAddress` (or the spelling it was saved at, such as `127.0.0.1`), so an older
  build reads the same settings as another AI service and keeps working. Any other address stays "Another AI service",
  and so does an app's address saved with a key (LM Studio can require one, and "On this PC" has no box for it): a Save
  must never drop a key it did not show. A port alone does not prove which app listens.
- **Another AI service is remembered beside an app.** The custom fields hold the app's address and model, so the service
  the user had set up goes to `AppSettings.AiCleanupOtherService{Endpoint,Model,ApiKey}` (the key DPAPI-encrypted like
  the others) and comes back in the boxes when Settings opens (`CustomServiceFields.ForSave` and `OtherService`, one
  projection for the Save, both drafts and the change tracker). Older builds ignore those fields.
- **The model list belongs to the selected app.** Choosing Ollama or LM Studio resets the list to what was chosen for
  that app in this window, or saved for it, so one app's model is never stored with the other's address. A chosen or
  saved model stays chosen, spelled as saved, whether or not the app lists it (`LocalAppSetup.ModelChoices`: Ollama's
  `:latest`, an LM Studio instance name, a model since deleted); only with nothing chosen does Scribe preselect, and a
  model the app does not list shows a warning instead of being swapped. The page reads the app when it opens, whatever
  the switch, and again when AI cleanup is turned on if nothing was read.
- **`LocalServerClient` is the only code that talks to their management APIs**: Ollama's `/api/tags` (chat models
  only: capabilities include "completion"), `/api/ps` (with each loaded model's `context_length`), `/api/show` (a
  model's own largest context) and `/api/generate` with `keep_alive: 0`; LM Studio's `/api/v1/models` (`type: llm`,
  `max_context_length`, `loaded_instances` with each instance's `config.context_length` and `remaining_ttl_seconds`,
  whose ids count as loaded names too), `/api/v1/models/unload` by instance id, and `/api/v1/chat` with
  `context_length`, the word "ok", one output token and `store: false`, which loads a model at a chosen size
  (`LoadWithContextAsync`). Loopback only, never anything the user said, only an API key saved for that same server as a
  bearer token (the settings' key, or, to free a copy Scribe loaded with a key since replaced, that earlier key:
  `KeysFor`; a 401 or 403 reads as `LocalServerReach.NeedsKey`), and the callers log counts and enum names.
  `CleanupDisclosure.ManagesALocalApp` and PRIVACY.md disclose it; change them with it.
- **When memory comes back** (the maintainer's rules, reviewed adversarially for 0.5.2). Every request to Ollama or LM
  Studio carries `keep_alive` (Ollama) or `ttl` in seconds (LM Studio) equal to `AppSettings.ReleaseModelsAfterIdleMinutes`
  (`CleanupOptions.LocalModelKeepAliveMinutes`, from `LocalAiServer.KeepAliveMinutes` for dictation and Test connection
  alike, applied in `WithLocalServerFields`, and kept in plain requests, which drop only `reasoning_effort` and the
  `max_tokens` copy), so the app frees the model on its own clock after the idle time. So the idle release
  (`ReleaseModelMemory(ModelMemoryRelease.Idle)`) unloads Foundry Local's model and asks Ollama or LM Studio nothing: an
  explicit unload then would only reach a model someone else used since, or one the user loaded in LM Studio. A pause
  (`ModelMemoryRelease.Pause`), cleanup no longer using the model (off, from Settings or the tray, or another model or
  place), a shorter idle time, or one turned on (`LocalServerModelToRelease`: a model loaded under the old time can keep
  it until it is loaded again), and Free memory (`FreeLocalAppModelAsync`, which Settings calls) unload it explicitly,
  for other apps using it too, which Settings says. Never (0) sends Ollama `keep_alive: "-1m"` with each new request,
  the documented negative duration that keeps it loaded indefinitely; it sends LM Studio no retention field, leaving
  that app's own policy. Null, a caller that asks for no choice, sends neither field. Nothing is explicitly unloaded
  at exit: Ollama keeps the last duration asked for, and LM Studio's own clock applies. **The one
  exception is an LM Studio copy Scribe loaded at a chosen size** (see "Context size and the whole vocabulary on this
  PC"): LM Studio keeps such a copy for its own hour whatever Scribe's requests ask, so the idle release frees it, by its
  instance id and through the same lane, and so does shutdown (`ReleaseScribeLoadedCopyAsync`, after the drain, bounded
  to 2 s), unless the idle time is Never, which leaves it to LM Studio's own policy like every other model. Copies of an
  LM Studio model that no settings use (one Test connection loaded, one loaded for settings replaced meanwhile, one LM
  Studio would not unload) are freed at the idle and pause releases and as Scribe closes, whatever the idle time, as a
  model cleanup stops using is.
- **A release never frees the model under a use.** Every release (the idle time's, a pause's, cleanup no longer using the
  model, a shorter idle time, Free memory, Foundry Local's) goes through one lane (`_releaseLane`), one at a time. In the
  lane it waits for the uses in flight (`BeginModelUse`: a dictation's cleanup, a one-off request, a readiness check incl.
  Test connection, a readying request), then commits in one step with every use that begins (`TryCommitRelease` under
  `_releaseSync`): only while still wanted and no use is in flight. Wanted: for idle, pause and a shorter time, no use
  began since it was decided (`_modelUseRevision`, moved by every use and by a recording's start, before its warm
  shortcut) and the caller's predicate holds (the controller passes `DictationLifecycle.IsCurrent(ticket)` for idle, a
  ticket the lifecycle issues inside the claim, withdrawn by a recording or a model used outside a dictation, and
  `IsPaused` for a pause); for a model cleanup no longer uses, the configuration still not using it (A, B, A stays home);
  always for Free memory. A release Scribe decided on itself waits up to `AutomaticReleaseDrainBound` (5 min), so it is
  deferred, not dropped; Free memory waits `ModelUseDrainBound` (30 s) and then reports that it could not. The committed
  unload is published (`_unloadInFlight`, the only one in flight), every use captures it as it begins
  (`BeginModelUse(out unloading)`) and waits for it before it sends, up to `UnloadWaitBound` (20 s, whatever the start
  bound is); past that a dictation is typed as heard and a one-off request is not ready. The barrier is global: a use of
  model B waits for an unload of model A, so a switch frees the old model before the new one loads. Lock order is
  `_releaseSync` then `_gate`, never the reverse. Every release forgets the last answer, so the next recording readies the
  model again and says so when it has to load it.
- **The readying request is bound to its configuration.** `Prewarm` publishes, under `_gate` and before its work starts,
  the readying task, its initialization owner (`_readyingOwner`), the options it readies (`_readyingFor`) and
  `ReadyingChecking`; the request then asks the app
  whether it holds the model (`ReadyingLoading` or back to none), checks it still serves those options before the read,
  builds its agent after the read and any load only while it still serves them (from the options served then, so a
  prompt-only change meanwhile is what it carries), and hands over through `WhileServing(recipient)`. A dictation joins
  it only while it readies the configuration served now, including while it caches instructions for an already loaded
  model: no dictation request queues behind that work with its own shorter timeout. A release after recording started,
  or a cleanup without a recording, starts another residency check and readying request before cleanup when the release
  forgot the last answer. Warmth (`_lastModelAnswer`) is recorded only for the
  configuration served now (`NoteModelAnswered`), and a configuration change that is not prompt-only forgets it.
- **A failed preparation is not a completed preparation.** Its typed result distinguishes an unfinished
  wait from a completed local-app load failure or timeout. A matching completed failure keeps the
  dictation raw without buying another call/retry budget; a later recording checks again. An old
  preparation cannot block an A-to-B-to-A configuration, because its owner must still match. A
  local-app server error during cleanup also stops requests for the remaining chunks, keeping them
  raw, even when its client reports no response body. Local-app 5xx diagnostics give a fixed load-or-run cause and next step, never
  arbitrary server text. Cleanup's unchanged total deadline now includes preparation waiting.
- **A released Foundry Local model is not a failure.** An unload of the configured model while Ready (Free memory, or
  the idle release) is decided as `ResidentChangeKind.Released`: the agent and Ready status stay, `_foundryReleased`
  is set, and the next dictation's start reloads it (`TryStartReleasedModelReload`, one reload at a time, leased).
  A one-off completion (AI dictionary suggestions, the usage insight) waits for that reload too, since Foundry Local
  refuses a request for a model it does not hold. Loading a different model is still an eviction that makes cleanup
  Unavailable. A new configuration, and any initialization that publishes Ready, clears the flag.
- **A dictation waits for a model that is starting** (`WaitForLocalModelStartAsync`, at most
  `LocalModelStartWait`, 30 s; tests set it to zero in the harnesses, and a zero bound gives nothing up): an
  initialization for a model on this PC that is loading it, a released model's reload, an unload already on its way,
  or the matching readying request until its instruction readying finishes, on an already loaded model too. A release
  after recording's readying, or cleanup without a recording, can start another check before cleanup. Foundry Local counts only once its
  runtime is up in this process (`_managerReady`): the first setup downloads several GB of runtime, and neither that nor
  a model download (the setup's own or a Load's, `_foundryDownloading`) is a start to wait for. Past the bound it is
  typed as heard (a Skip, or NotReady for a one-off request), rather than sending a request that would wait behind the
  load for its own time limit again. `ITextCleanupService.IsLocalModelStarting` (also true while a readying request loads
  a model Ollama or LM Studio did not hold) is read once when a dictation stops and rides the processing change
  (`DictationStateChange.StartingLocalModel`) to the overlay's `PROCESSING 2`: "Starting local model…" and "This can
  take time".
- **Microsoft Foundry asks for the least reasoning a deployment accepts** (`AzureReasoningEffortFor`): none, then low
  when the probe's 400 names the effort (gpt-6.1-sol: "'none' is not supported ... Supported values are: 'low', ..."),
  then no effort field. Measured for 0.5.2: no quality change and about a third less time on gpt-6-sol, and the same on
  gpt-6.1-sol at low (evidence `docs/benchmarks/cleanup-tuning-2026-09-29.json`). `AzureReasoningEffortTests` pins it on the wire.
  Each readiness or connection check keeps its effort and plain-request negotiation in its own
  `WireNegotiation`. Only the owning successful initialization publishes it. Testing unsaved settings,
  or a failed or superseded initialization, cannot change the serving configuration's wire policy.

## Context size and the whole vocabulary on this PC (read before touching ContextBudget, the glossary fit or LocalModelTuning)

The maintainer asked for 0.5.3: a context size setting for local models where the runtime supports one, the whole
vocabulary sent when it fits, and the dictated text first when it does not. Measured on September 30, 2026
(evidence `docs/benchmarks/context-window-2026-09-30.json`).

- **Every request to Foundry Local, and to Ollama or LM Studio at its own address, is planned to fit its context**
  (`TextCleanupService.PlanLocalRequestLocked`, under `_gate` in `CleanCoreAsync`). Each request, with the longest answer
  it declares (its `max_tokens`, `OutputCeiling`), fits the context under the instructions that call runs with, a per-app
  writing style included: `ContextBudget.VocabularyTokensFor` leaves room for the chat template, those instructions,
  the request whose dictated text and output ceiling cost the most (`RequestTextCost`; every request of a dictation
  carries the same vocabulary, so that one decides, and a chunk of Cyrillic can cost more than a longer one of ASCII),
  and a margin, and the vocabulary gets what is left, which can be nothing. The detailed instructions try the dictation
  whole first and the short ones start from their 2,400-character chunks; a plan that leaves no room halves the chunks
  down to `MinLocalChunkChars` (300), and a dictation that still does not fit is typed as heard, with nothing sent,
  rather than reaching a model that would drop the instructions. Any other server on this PC, a cloud service or a
  server elsewhere keeps the 0.5.2 budgets and `PrepareChunks`: Scribe cannot learn its context.
- **The context a request is fitted into** (`EffectiveContextLocked`; the top comment of
  `TextCleanupService.LocalContext.cs` says why for each):
  Ollama with a size: the size asked, capped at the model's own maximum (`/api/show`, `LearnOllamaModelMaxAsync`; or
  what `/api/ps` says after one of Scribe's own requests when that is smaller, `NoteOllamaCap`), never what `/api/ps`
  says before one, since another app's copy is reloaded at Scribe's size by Scribe's next request. Ollama with its own
  setting: what `/api/ps` says after one of Scribe's own requests (the readiness check, a readying request); a reading
  before one can only lower it (`NoteObservedContext`), since Scribe's request may replace another app's copy at
  Ollama's own size. LM Studio: the copy its requests reach, read at any time, and the size Scribe loaded a copy at;
  never a size merely asked for. Foundry Local: its model's `genai_config.json` (the smaller of `search.max_length` and
  `model.context_length`), since its catalog reports none. **An exception to the rule against re-deriving what the SDK states, kept on purpose for 0.5.3:** Foundry Local 2.1.0 does expose a limit (`ChatSession.PreflightRequestAsync`'s `ContextLimitTokens`, and `ModelInfo.ContextLength`, which is null for the chat models measured), and the benchmark evidence shows the preflight agreeing with the file on the one model it ran on (`docs/benchmarks/context-window-2026-09-30.json`); the preflight needs a native session on a model Scribe serves through the web service, so the file is read until it is checked on the default model and a GPU build. Prefer `Info.ContextLength` when it is above 0, then the preflight, and keep the file as the last resort. Before any of these, `ContextBudget.AssumedContextTokens`
  (4,096, Ollama's and LM Studio's smallest default). Each is kept for the configuration it was learned under, compared
  ignoring the prompt. **A size that no longer vouches for the copy is forgotten:** when a recording's read fails, finds
  no copy of the model, finds one without a size or one about to be replaced (`ForgetObservedContext`), the next
  requests are fitted to what is known again, so a size learned for a copy the user has since swapped for a smaller one
  is never used for it. Ollama with a size keeps its asked size, which never came from a reading.
- **Instructions that leave no room are refused, not sent** (`LeavesRoomForDictation`: the instructions with their
  writing style, the shortest chunk a dictation is split into and its output ceiling must fit). Setup checks it before
  the readiness check when the context is already known (Ollama with a size, an LM Studio copy just loaded, Foundry
  Local's model once loaded, `_pendingFoundryContext`) and again once it has read the context the model answered with,
  and ends Unavailable with `ContextTooSmallReason` rather than Ready with every dictation typed as heard; a change to
  what the prompt says that no longer fits takes the full restart rather than the in-place rebuild
  (`InstructionsFitLocked`), so it says so too; Test connection does the same for its candidate
  (`CandidateContextTokensAsync`); a recording sends no readying request under an app profile's writing style that
  leaves no room. **One-off requests are fitted too** (`CompleteCoreAsync`: the dictionary suggestions and the usage
  insight): first `PrepareLocalServerAsync` does what a recording does for Ollama and LM Studio at their own addresses
  (LM Studio with a size loads the model at it, then what the app holds is read, so the request is fitted to the copy it
  reaches), and one whose preparation ran out of time (`LocalServerPrepareBound`) while LM Studio work it waited behind
  still holds the lane, or a copy is still loading, is not sent; then the answer's
  ceiling is lowered to the room left, and a request leaving less than `AuxiliaryMinOutputTokens` (512) is not sent, so
  the suggestions fall back to the history miner.
- **Every recording asks Ollama and LM Studio at their own addresses whether they hold the model**, even when it answered
  within `PrewarmAfterIdle` (`PrewarmAsync`): a model evicted meanwhile, or held at a size other than the one the
  dictation is fitted into (`OllamaWouldReload`, `LmStudioWouldReload`), is readied as after an idle time, and the
  recording indicator says it is starting. Held at the right size and answered recently, no readying request is sent.
  The readying request's agent is built after the read and any load, from the configuration served then, so its
  vocabulary fits the context they found.
- **Tokens are estimated, never counted** (`TokenEstimate`): 3.6 characters a token for prose, 2.6 for vocabulary, and
  every character outside ASCII a whole token, all below what the tokenizers measured (4.18 for the benchmark
  dictations on average, 2.99 for the worst with its tags, 2.87 to 3.29 for vocabulary), so an estimate errs toward
  sending less. `ContextWindowTests` holds the rates under the measurements; move them only with new measurements.
- **The whole vocabulary** (`CleanupOptions.SendWholeVocabulary`, from each app's switch through `LocalModelTuning`)
  goes whole when it fits; otherwise the terms the dictation mentions keep their room and the longest leading run of
  the whole list (personal dictionary first, then word packs in precedence order) fills the rest
  (`CleanupPrompt.FitGlossary`), so consecutive dictations share the start of what they send and Ollama and LM Studio
  read it once a load. It is a prompt-only field (`MatchesIgnoringPrompt`): changing it rebuilds the agent in place.
  It is off by default for every app on the evidence: no better on Gemma 4 E4B, and a fifth to a third fewer word pack
  terms right on the 2B models. Repeating the mentioned terms after the whole list was measured and dropped (it cost
  Gemma 4 E4B 3.6 points). Change the fit only with the harness's `--whole-vocabulary` arms and the vocabulary accuracy.
- **Ollama takes a size only through its own API**, so a size chosen for Ollama is also how Scribe reaches it
  (`UsesOllamaApi`: Ollama at its own address with `CleanupOptions.LocalContextTokens` set; there is no separate
  connection setting). Its OpenAI-compatible address has no `num_ctx`, so with a size every request goes through
  OllamaSharp's `OllamaApiClient` (an `IChatClient`, behind the same `VocabularyHandOffHandler` admission point as every
  cleanup client, built in `CreateOllamaChatClient`) with `num_ctx` (the effective context above), `keep_alive` and
  `think: false` (`ApplyOllamaApiOptions`); "Ollama's setting" keeps the OpenAI-compatible requests every release before
  0.5.3 sent. Every request asks for the same size, because Ollama reloads a model whose size a request changes;
  another app asking for another size makes the two reload in turn, which Settings says. OllamaSharp reports Ollama's
  error answers as `HttpRequestException` with a status code, which `CleanupFailureShape.ExtractHttpStatus` reads, so a
  missing model is a 404, not "Couldn't reach the AI service". Its `EnsureSuccessStatusCode` drops the error body, so
  `OllamaErrorHandler`, behind the same admission point, preserves a bounded prefix of a failed response and reads both
  Ollama's string `error` and an OpenAI `error.message` envelope. Successful responses pass through untouched. The
  explanation is display-only; logs keep the status and fixed `model-process-crashed` or `model-load` classification,
  never that text. A known crashed process does not qualify for automatic reconnection, and subsequent dictations
  keep its cause. `LocalContextServiceTests` and `CleanupAutoReconnectTests` pin the real SDK routes. Failure actions
  point to Diagnostics, which shows the live setup problem even without a dictation and refreshes the failure list on
  every visit; the local-app model list must not replace a live failure with "It loads when you dictate."
- **LM Studio takes a size only when a model loads.** Its OpenAI-compatible request loads a model at LM Studio's own
  size, so with a size chosen `ReconcileLmStudioAsync` loads it first through `/api/v1/chat` with `context_length`,
  before the readiness check and when a recording finds no copy or one at another size, and requests by the model's
  name then reach that copy. LM Studio makes a second copy rather than resizing, so a copy it loaded on demand at
  another size is unloaded first, and one it will not unload is used as it is (no second copy is loaded); a copy loaded
  by hand (no `remaining_ttl_seconds`) is used as it is. **A size LM Studio refuses is not asked for again** (`_lmStudioRefusedFor`, `LmStudioRefusedSize`): when the load at the asked size returns nothing, the settings and size are recorded, and the copy LM Studio then loads at its own size is used as it is, neither counted as another size by a recording's readying check nor unloaded and loaded again at every recording; the record ends when a copy at that size is held or other settings are served (a restart or another size asks again). The initialization's load and readiness check are one model use
  (`BeginModelUse`), so a release decided before them cannot unload the copy they load, and one already on its way goes
  first. **The copy requests reach changes only while one request uses the model** (`TryBeginLocalChange`): the unload
  of a copy at another size, the unload of any copy Scribe loaded that no settings own, and every load at a size
  (Test connection's included) happen only while the request asking is the only use of the
  model, decided in one step with every use that begins and published as the unload in flight, which every request that
  begins meanwhile waits for (a dictation as long as for a model starting, `LocalModelStartWait`); otherwise the copy is
  used as it is and requests are fitted to it, and the next recording replaces it. A request that is only waiting for the
  model to start counts as a use too, so in that rare order the change waits for the next recording. **One load at a
  time** (`_lmStudioLane`): the read, the unload of a copy at another size, the load and the settling of the copy it made
  share one lane, and a load Scribe stopped waiting for (its configuration replaced, its time run out) keeps the lane, a
  use of the model (`ExtendModelUse`, which withdraws no release decided before it) and the change barrier until its copy
  is settled (`SettleLoadInBackground`), so the next configuration reads LM Studio only once that copy is Scribe's or
  gone, never loads a second copy beside it or probes one about to go, and no release frees the model before the load
  lands. The lane is never held while waiting for the model uses in flight, so it and a release cannot wait on each other.
  **Ownership follows LM Studio's word:** a copy becomes a configuration's (`_scribeLoadedInstance`, `_scribeLoadedFor`,
  `TakeOwnership`, which records the configuration served) only once LM Studio has named the instance and cleanup still
  serves that configuration, and stops being Scribe's only once LM Studio has unloaded it or no longer lists it
  (`ForgetUnloadedCopy`, scoped to the server it was unloaded at by `SameServer`, the same port and the same host or both
  this PC, so freeing an Ollama model of the same name leaves LM Studio's records alone). A copy an earlier configuration
  owned stops being owned once a configuration that does not ask for it reconciles (`DisownEarlierCopy`), and is settled
  with the copies no configuration owns: taken when it is the copy the requests reach at the size asked for, unloaded
  otherwise, even when LM Studio already holds another copy at the new size. **A copy no configuration owns is not lost**
  (`_unownedCopies`): one loaded for settings replaced meanwhile, one an earlier configuration owned, and one Test
  connection loaded. Every one is kept, without a cap, and asked for until LM Studio has unloaded it or no longer lists it:
  at the next recording's check, which takes one at the size asked for that the requests reach instead of loading
  another, and unloads the rest only under the rule above, since a request of earlier settings may still be using a copy
  these settings do not reach (`SettleUnownedCopiesAsync`); at the idle and pause releases, through the release lane once
  the uses in flight have finished (`StartUnownedRetirement`); and as Scribe closes, whatever the idle time. Every unload
  asks with the key that opens the server now, since the user may have replaced the key a copy was loaded with: in a
  recording's check the key the settings just read LM Studio with, and otherwise the settings' key for that server
  first, then the one the copy was loaded with (`KeysFor`); a copy LM Studio refuses is recorded with the key that opened
  the server, and a model cleanup no longer uses is freed the same way. Scribe frees its copies itself, because LM
  Studio's load takes no `ttl` and keeps it for its own hour (see "When memory comes back" above).
- **Test connection tests the size Save would load** (`TestLmStudioAtSizeAsync`, for LM Studio at its own address with
  a size, which only the "Another AI service" panel offers, at LM Studio's address): with no copy held, it loads one at
  that size in the lane, within one model use, and checks it; a load LM Studio refuses fails the test, and so does a read
  of LM Studio that fails, since the size could not be loaded. The load is a change to the copy requests reach, made only
  behind the same barrier as a recording's (`TryBeginLocalChange`): a test while AI cleanup is using the model loads
  nothing and says to test again, and a test cancelled during its load hands the barrier to the settling of that load.
  Instructions that leave a dictation no room in the context the test would read fail it before anything is loaded or
  sent; a held copy whose size LM Studio does not say counts as what is assumed, never as the size asked. The lane is
  released before the readiness check, so a recording meanwhile fits its dictation to the copy rather than waiting; the
  test's model use keeps anything from unloading it under the check. A copy LM Studio already holds is tested as it is and
  never unloaded for a test. The test's copy becomes the
  served settings' when they are the settings tested, and otherwise a copy no configuration owns, freed once the test is
  done.
- **Settings shows each app's tuning under its own folded expander** ("Ollama settings", "LM Studio settings", "Model
  settings" for Foundry Local), with words from `LocalModelTuningText` and a status line saying what the model reads,
  what the whole vocabulary needs and whether it fits (`ContextBudget.VocabularyRoom`). For Ollama with a size, the size
  the model reads is the one AI cleanup serves (`ServedLocalContext`), never what Ollama holds for another app. For LM
  Studio, a read of LM Studio that succeeded says what requests reach (nothing held, nothing in use), and the window reads
  LM Studio again whenever AI cleanup becomes ready (`RereadLmStudioWhenReady`), which a load at a new size precedes;
  without a read, the context AI cleanup serves. The defaults are the 0.5.2 behavior as property initializers (the
  app's own size, switches off), so an older document reads as unchanged.

## AI cleanup service state (read before touching TextCleanupService)

- **Transient initialization has one recording-triggered reconnect.** `TextCleanupService.Reconnect.cs`
  keeps a budget per explicit configuration, not per initialization generation. After 30 seconds a
  recording may reserve one automatic initialization for Microsoft Foundry or another AI service:
  connection failures without an HTTP status, 429 and generic 5xx qualify; cancellation, timeouts,
  sign-in/configuration errors and recognized model-load failures do not. No timer polls or reconnects
  at idle, and neither Foundry Local downloads nor GitHub Copilot are retried this way. A second failure
  stays Unavailable until manual retry. An explicit Configure resets the budget. Reservations and
  failure publications obey the existing generation owner, lifetime and status writer.
- **One writer for the status, and only its owner lands.** `WriteStatusLocked` is the only place the
  status is assigned. It accepts a write only on behalf of the current generation's owner, and never once
  disposal has begun, so a writer that lost ownership (a superseded initialization failing late, a reload
  after an eviction) cannot land anything, however late it runs. The four rules are written in the
  comment at `_initGeneration` in `TextCleanupService.cs`; read them before adding any path that starts,
  cancels or finishes an initialization. `ReserveInitializationLocked` is the only way to start one, and a
  path that cancels a live initialization without taking ownership (`CancelPendingConfigure`) takes over
  its outcome. The old `SetStatus` no longer exists, so a branch that still calls it fails to compile
  instead of bypassing the rule.
- **Notifications are raised outside `_gate`.** `StatusChanged` carries nothing and is raised after the
  locks its decision was made under are released. An initialization still raises its progress, outcome
  and Ready notifications before it releases `_initLock`, so a subscriber reached from them runs under that
  lock.
- **A failed or cancelled manual Load resumes cleanup.** A Load marks the live generation Interrupted
  before cancelling it, and `RestartCancelledConfigure` restarts it ("Resuming AI cleanup setup…") unless
  something newer took ownership meanwhile. An identical save is coalesced only while serving, or while an
  initialization is truly live.
- **A prompt-only change rebuilds in place.** When the new options differ only in what the prompt says
  (`CleanupOptions.MatchesIgnoringPrompt`: the writing style, the glossary, the prompt style and either
  guardrail prompt) while serving, the service rebuilds the default agent from its existing factory
  under `_gate`, with no I/O, clears the per-style agents and stays Ready: no restart, reconnect, probe or
  new generation. Outside Ready, or if the factory throws, it falls back to a full restart.
  `DictationController.AnnounceCleanupChange` ignores the same fields, so a prompt edit announces nothing.
- **The readiness probe builds its own agent** from `_pendingFactory`, without the glossary (see
  [What cleanup sends](#what-cleanup-sends-keep-the-disclosure-true)). The serving agent is built by the
  initializer and published only after that probe passes; the Chat Completions fallback builds its
  serving agent only once its own probe has passed.
- **A cleanup reason states the cause, and every surface that shows it adds the consequence.** A reason
  says what went wrong ("AI cleanup couldn't start.", "Couldn't reach the AI service."), never what Scribe
  did about it: the AI cleanup status line adds "Until it's ready, Scribe types what it hears", Try
  dictation and Diagnostics' failures list add that Scribe typed what it heard, and the pill's fixed line
  and the tray's episode notice never quote the reason. A new surface that shows a reason says the
  consequence itself.

## Library vocabulary admission (read before touching a cleanup client or the publisher)

- Every dictation takes one `VocabularyGeneration` at admission and uses it for cleanup and the dictionary pass.
  `VocabularyPublisher` builds generations with one builder, off the dispatcher, the first one included: the app awaits
  `DictationController.PrepareAsync`, at most `StartupDeadline`, before the tray and the hotkey, so the library source's
  first read (a cold catalog) never runs on the dispatcher. Nothing waits on a vocabulary task synchronously.
- A change that stores vocabulary is reported as in effect only after awaiting the `VocabularyRefresh` its application
  returns (`ApplySettings`, `ReloadVocabulary`, `StoredSettingsReapply`): `Applied` means the next dictation is admitted
  with a generation built from inputs read after the change; `NotApplied` means saved but dictation keeps its previous
  vocabulary (`VocabularyNotice`).
- Every wait for a generation is bounded, on an injected `TimeProvider`: `StartAsync` faults with a `TimeoutException`
  once `VocabularyPublisher.StartupDeadline` (30 s) passes without the first generation, which ends startup through
  `AbandonStartup`, and every later request is answered `TimedOut` at `RefreshDeadline` (15 s), which callers report as
  saved but not in use yet. Nothing waits for a read that does not return: the request is retired, the build is left to
  finish, and if it returns it publishes in order for later dictations without changing the answer given. The events
  nobody awaits (`Changed`, `Reloaded`) ask for a build with no deadline. Tests fire deadlines on a manual clock; never
  add a sleep.
- A Settings save stays editable while it awaits its generation, so it hands its draft to `StoredChangeAcknowledgement`
  when the wait starts (no await since it read its controls) and the draft is read again on the dispatcher when the answer
  is in. `ChangedWhileSaving` shows `VocabularyNotice.SettingsChangedWhileSaving` and keeps the window open with the edit
  unsaved; `NotInUseYet` shows the saved-but-not-applied notice; only `InEffect` reports "Settings saved." or closes.
  The draft is what a Save stores, read the way the Save reads it, and a row read that finishes during the wait is no
  change (`VocabularyApplicationSourceTests` checks the draft against the Save and the pages against the XAML).
- A build reads the library snapshot, then the dictionary. A commit of both between the reads gives one transient mixed
  generation; it never persists, because every change of either source asks for a build after it commits, and it stays
  content-bound, because its glossary and its scope come from the same library snapshot. Do not add a cross-store
  transaction for it.
- Every request is handed over only through `ILibraryVocabularySource.TryHandOff` with its admission's scope: HTTP from
  `VocabularyHandOffHandler` just before the network handler (every OpenAI client is built with `ConfigureClient`; a
  client that skips it sends vocabulary no admission stands behind), Copilot at `session.create` and at `session.send`. A
  one-off completion is also bound to its recipient: every attempt goes only while the service still serves it and is
  ready, checked under `_gate` inside the permission gate in one step with the send. Cleanup options carry no glossary;
  one given in them is dropped where there is an admission point. A held-back request leaves its segment as dictated with
  no failure, and its log line is a shape.
- A vocabulary can be republished at the same library generation (a restoration after a hold-back, a lock clearing after
  a fresh start, an adoption used in memory): the publisher rebuilds on every `Changed` from a fresh `Current`, and
  nothing may cache vocabulary, rules, a glossary or an agent by generation. The post-processor reuses a compiled rule,
  and the cleanup service an admitted prompt, only for identical content (a rule's spoken form, written form and
  whole-word flag; a prompt's guardrail, writing style and glossary text), never by generation number. While libraries
  are held back, dictation runs on the personal dictionary alone. The source is the library service itself
  (`DictionaryLibraryService`), which `AddScribeCore` registers as the one `ILibraryVocabularySource`; its first read at
  startup publishes, which asks the publisher for one more build right after the first.

## Git workflow

- Branch off `main`; keep PRs small and focused. Open an issue first for large changes.
- In this checkout `origin` is the maintainer's repository, `https://github.com/ChrisMcKee1/scribe.git`,
  which is also the review and merge target. Run `git remote -v` before pushing anything: a
  contributor's fork checkout is laid out differently.
- **John (`x3nc0n`) was added as a direct collaborator (write access) on 2026-09-25** and now works
  straight against `origin`, no fork hop: branch off `main`, push the branch to `origin`, open a PR
  against `origin:main`. To update an existing PR, push more commits to that same branch. His prior
  fork, `https://github.com/x3nc0n/scribe.git`, is kept as the `fork` remote purely for reference
  (its history up to PR #61 lives there) and is no longer part of the normal contribution flow.
- **Contributor-without-write-access path (a fork), for anyone else.** `origin` would be the
  contributor's own fork, the only remote that working tree pushes to, and `upstream` the
  maintainer's repository. Push branches to the fork and open pull requests from them to
  `upstream:main`; never push directly to `upstream`.
- John's ongoing split on this repo is: primary maintainer for the native macOS port under
  `macos/Scribe/`, secondary contributor for Windows bug fixes under `src/Scribe.*`,
  `tests/Scribe.Core.Tests/`, and related docs.
- Commit message: what changed **and why**. Commits carry only their author's name: add no
  `Co-authored-by` trailer and no "generated with" line for an AI assistant, in commits or in pull
  request descriptions.
- Run build + tests green before committing. `releases/` and `publish/` are gitignored;
  never commit build artifacts or the downloaded models.

## Boundaries

### Privacy and performance choices (maintainer policy)

- **Privacy is a capability and a user choice, not a blanket ban on performance improvements.**
  Keep a fully local/private path available, and investigate useful caching, retention and runtime
  improvements even when they have privacy tradeoffs. Offer a stricter-privacy alternative with
  clear disclosure of what is sent, where it goes, what is retained and for how long. An upgrade
  with an unknown or compulsory side effect is not a selectable option yet; establish its behavior
  rather than permanently rule it out.
- **New tradeoff options favor performance on fresh installs.** Put first-run choices in
  `AppSettings.CreateDefault`, not a property initializer that also affects older documents.
  Missing settings retain the behavior existing installs had, and upgrades preserve saved choices.
  This policy does not silently enable remote cleanup, override word-pack AI permissions, or
  remove an existing user's selected storage/cache constraint.
- **Response storage, prompt caching and model residency are different decisions.** Stateless
  rewrites can reuse stable instructions and writing-style prefixes without storing responses.
  `store=false` does not disable prompt caching; do not enable storage as a proxy for a cache gain.
  Local KV/prefix caches belong to the runtime, and cached C# agents or strings do not prove an
  inference-cache hit.
- **Show measured benchmarks and adversarial review.** For a claimed caching improvement, report
  matched before/after cold and warm latency, P50/P95, preparation time, cache-hit/input/output
  tokens where exposed, memory, quality and failures. Separate new measurements from historical
  evidence and unknown counters. Use public synthetic fixtures, an isolated Scribe data folder
  and an explicitly chosen backend; do not send the user's history for a benchmark. Share this
  same product policy and evidence with different-model reviewers, who should challenge both the
  privacy/performance tradeoff and whether the measurement proves the claimed mechanism.

**Always:**
- Keep the **offline‑first promise** intact: the core dictation path must never require a
  network. Online features (Azure/Foundry cleanup) are strictly opt‑in.
- Put new logic in `Scribe.Core` with a test; keep the build warning‑clean.
- Keep all logging non‑throwing and use `FileShare.ReadWrite` + retry on the shared log.
- Build the overlay with `-p:Platform=` matching the architecture you are shipping (`x64` or
  `ARM64`); verify the pill via logs after overlay changes.

**Ask first:**
- Bumping the version, cutting a release, or changing the signing posture.
- Adding/upgrading NuGet dependencies, or anything touching `Directory.Packages.props`.
- Adding a new third‑party component (must be license‑compatible with MIT and credited in
  the README attribution section).
- Schema/migration changes to the SQLite store.

**Never:**
- Commit secrets, API keys, private keys, certificate bundles, or the downloaded models
  (`src/Scribe.App/models`).
- Remove the SQLite pin: `SQLitePCLRaw.bundle_e_sqlite3` is referenced directly to override a
  transitive bundle affected by **CVE-2025-6965**. It must stay at or above 3.0.3, whose native
  `e_sqlite3` is past the 3.50.2 fix. `ScribeDatabase.ExpectedSqliteVersion` asserts the exact
  native version at runtime, so bump that constant deliberately whenever the package moves.
- Reintroduce a WPF transparent/layered‑window pill, or revert the overlay to in‑process;
  that bug is solved by the out‑of‑process WinUI 3 design.
- Let a logging failure reach a destructive catch (process kill, teardown).
- Send audio off the device except through the explicitly selected MAI-Transcribe-2 cloud speech model,
  with its vocabulary permission checks and disclosed Microsoft Foundry destination.

## Environment notes (this dev box)

- Windows; use **Windows‑style paths** (`\`) and PowerShell (not DOS) commands.
- Logs to read when debugging: `%LOCALAPPDATA%\ScribeData\logs\scribe-<date>.log`. Config +
  `scribe.db` live under `%LOCALAPPDATA%\ScribeData`. Installed app:
  `%LOCALAPPDATA%\Scribe\current\` (overlay at `current\Overlay\`, models at `current\models`).
- **Run a dev or test instance on an isolated data folder** by setting `SCRIBE_DATA_DIR` to a scratch
  folder. It then leaves the installed app's settings, history and Foundry Local downloads alone (its
  own Foundry Local files go to `<SCRIBE_DATA_DIR>\foundry`) and never reconciles Start with Windows at
  launch, though flipping the Settings switch still changes it. If the folder cannot be created, the
  instance closes with a message instead of falling back to `%LOCALAPPDATA%\ScribeData`.
- When killing Scribe processes here, query PIDs first and use **`Stop-Process -Id <literal-PID>`**
  (name/pipe kills and `-Id $_.Id` in a pipeline are blocked by the sandbox guard).
- **`gh` has two accounts:** `chrismckee_microsoft` (an Enterprise Managed User, often active)
  and `ChrisMcKee1` (owns the repo). PR/issue/API calls on the repo fail under the EMU account
  ("As an Enterprise Managed User, you cannot access this content"), though `git push` still
  works. Run `gh auth switch --user ChrisMcKee1` before `gh pr create`/`gh pr merge`/`gh issue
  create`, then switch back to `chrismckee_microsoft` afterward.
- For `vpk upload`/`pack.ps1 -Publish`, capture the token into a variable first
  (`$t = (gh auth token | Out-String).Trim()`) and pass `--token $t`; an inline
  `$env:GITHUB_TOKEN = gh auth token` in the same statement chain has produced an empty token.
- **Merge stacked/dependent PRs one at a time**, confirming each retargeted to `main` before the
  next, because GitHub's base retargeting lags a rapid merge loop and can merge PRs into
  intermediate branches or auto‑close them.
