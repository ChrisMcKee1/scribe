<div align="center">

<img src="docs/icon.png" alt="Scribe AI logo" width="112" height="112" />

# Scribe AI

**Private, offline push-to-talk dictation for Windows 11.**

Hold a key, speak, and let go: punctuated text appears in whatever app you're using.<br />
Speech recognition runs on your PC by default. Optional MAI-Transcribe-2 sends audio to Microsoft Foundry when you select it.

<a href="https://apps.microsoft.com/detail/9N2P0SG059TJ?hl=en-us&amp;gl=US&amp;ocid=pdpshare">
  <img src="https://get.microsoft.com/images/en-us%20dark.svg" alt="Get Scribe AI from the Microsoft Store" width="200" />
</a>

Free · Signed by Microsoft · Updated by the Store · For Intel, AMD and Arm PCs

<img src="docs/screenshots/pill.png" alt="The recording indicator while you speak: five blue level bars and the word Listening, on a dark rounded bar with a blue edge" width="420" />

</div>

## Why Scribe

- **Private by default.** With a local speech model, your audio is recognized on your PC and then discarded. It is not uploaded, and it's kept
  only if you turn on audio history, on your PC, for at most 7 days and 250 MB. There's no Scribe account
  and no advertising.
- **Offline.** The speech model, NVIDIA Parakeet, comes with Scribe and recognizes about 25 European
  languages without being told which one you're speaking. Dictation needs no internet connection. If you
  dictate only in English, Parakeet Unified, which also comes with Scribe, gets more of your words right;
  choose it in Settings, Advanced. For Chinese, Japanese, Korean, Arabic and other languages Parakeet doesn't
  cover, Settings, Advanced can download Qwen3-ASR (about 880 MB, 30 languages), which also runs on your PC.
- **Fast.** With the speech model already loaded, a four-second generated sample was recognized in about
  0.12 seconds on our Ryzen 9 9900X test PC. Settings, Diagnostics shows the times on your PC.
- **Types where you work.** The text goes into the app you're using: email, chat, documents, browsers,
  code editors, command windows, and Remote Desktop and virtual machine windows too. Apps running as
  administrator are the exception: Windows doesn't let Scribe type into them.

## Get Scribe AI

**[Install Scribe AI from the Microsoft Store](https://apps.microsoft.com/detail/9N2P0SG059TJ?hl=en-us&gl=US&ocid=pdpshare).**
It's the version we recommend:

- **Signed by Microsoft,** so Windows installs it without a SmartScreen or "unknown publisher" warning.
- **Kept up to date by the Store,** so updates arrive without you downloading an installer.
- **The right build for your PC.** One listing covers Intel, AMD and Arm PCs, Copilot+ PCs included, and
  Windows downloads only the build your PC needs.

Then hold **Page Down**, wait for **Listening**, say a sentence, and let go. The text lands wherever your
cursor is. **Page Up** dictates without AI cleanup, for when you've turned AI cleanup on. Everything else
is in Settings, from the Scribe icon in the notification area.

- No Page Down key? Many laptops put it on Fn with the Down arrow. You can also choose any key, two keys
  together or a spare mouse button in Settings, Dictation.
- While Scribe runs, Page Down and Page Up on their own dictate instead of paging through documents (with
  Ctrl, Shift, Alt or Win held they work as usual). Presentation clickers send those same keys, so if you
  present, choose other keys.
- Installed Scribe before 0.4.4? Your shortcut stays as it was. Restore default shortcuts, in Settings,
  Dictation, switches to Page Down and Page Up.

**Can't use the Store?** Some work PCs block it. Download the installer from
[GitHub Releases](https://github.com/ChrisMcKee1/scribe/releases/latest) instead:
`Scribe-win-x64-Setup.exe` for Intel and AMD PCs or `Scribe-win-arm64-Setup.exe` for Arm PCs, with a
portable zip for each. These builds aren't signed, so Windows may warn you before it runs them, and they
update themselves from GitHub. Not sure which PC you have? Windows Settings, System, About shows it under
"System type".

## A quick tour

<p align="center">
  <img src="docs/screenshots/pill-states.png" alt="The recording indicator at three moments: Listening with five blue level bars and a blue edge, Recognizing speech with three dots, and Typed with a green check mark" width="840" />
</p>

**The recording indicator** shows when Scribe is listening. Its five bars rise and fall with
your voice; then it says **Recognizing speech** (or **Running AI cleanup**) and **Typed**, or what went
wrong and what to do next. Put it in any of nine places on screen, or turn it off.

<table>
<tr>
<td width="50%" valign="top">
<a href="docs/screenshots/dictation.png"><img src="docs/screenshots/dictation.png" alt="The Dictation page in Settings: the microphone set to the Windows default, Page Down as the dictation shortcut and Page Up as the shortcut without AI cleanup, both Press and hold, and Stop when I stop talking" /></a><br />
<b>Dictation.</b> Pick a microphone or follow the Windows default, and set your two shortcuts: Press and hold, or Press to start and stop, with Stop when I stop talking.
</td>
<td width="50%" valign="top">
<a href="docs/screenshots/try-dictation.png"><img src="docs/screenshots/try-dictation.png" alt="Try dictation after a test: Scribe heard 'please book a meeting with the azure open ai team about the q three roadmap for thursday' and typed 'Please book a meeting with the Azure OpenAI team about the Q3 roadmap for Thursday.', with its two changes listed" /></a><br />
<b>Try dictation.</b> Dictate once with your shortcut and see what Scribe heard, what it typed, every change it made and how long each step took.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<a href="docs/screenshots/ai-cleanup.png"><img src="docs/screenshots/ai-cleanup.png" alt="The AI cleanup page: Use AI cleanup on, On this PC chosen from the four places it can run, and How to run it with Let Scribe manage it chosen over Ollama and LM Studio, with Scribe's model list below" /></a><br />
<b>AI cleanup.</b> Optional. Fixes punctuation, drops fillers, keeps only what you meant when you correct yourself and writes lists as lists, on this PC with Scribe, Ollama, LM Studio or TensorSharp, or with the AI service you choose. Until it's ready, Scribe types what it hears.
</td>
<td width="50%" valign="top">
<a href="docs/screenshots/dictionary.png"><img src="docs/screenshots/dictionary.png" alt="The Dictionary page's Your words tab: 13 words, such as dot net written as .NET and cube control as kubectl, next to the Word packs tab showing 2 of 11 on" /></a><br />
<b>Your words.</b> Teach Scribe how to write the names, acronyms and jargon you use. Add word lets you enter several ways Scribe hears a word with one written spelling: choose Add another way for each phrase, then Add and Save. Edit opens the same form for one existing entry; you can still edit directly in the list. Spaces and commas are part of a phrase, not separators. Import a CSV, or let Learn from history suggest words you say often.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<a href="docs/screenshots/word-packs.png"><img src="docs/screenshots/word-packs.png" alt="The Dictionary page's Word packs tab: the eleven built-in word packs, two of them on, with AI and Machine Learning Terminology open: Use this word pack, Use in AI cleanup, and its 197 words" /></a><br />
<b>Word packs.</b> Eleven ready-made packs, from AI model names to Azure, GitHub and .NET. Make your own for your team's acronyms, product names or industry terms, share it as a CSV, or ask an AI assistant to build one. <a href="docs/word-packs.md">Learn more about word packs</a>.
</td>
<td width="50%" valign="top">
<a href="docs/screenshots/snippets.png"><img src="docs/screenshots/snippets.png" alt="The Voice snippets page: meeting link, my email address and sign off, with meeting link open: when you say 'meeting link', Scribe types 'Join the meeting:' and a link" /></a><br />
<b>Voice snippets.</b> Say a short phrase and Scribe types the saved text, such as your email address, a sign-off or a meeting link.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<a href="docs/screenshots/profiles.png"><img src="docs/screenshots/profiles.png" alt="The App profiles page: an Email profile for Outlook and New Outlook with its own writing style, 'Write in a friendly, professional email tone.', above a Chat profile for Teams" /></a><br />
<b>App profiles.</b> Give an app its own line breaks and, with AI cleanup, its own writing style. By default, Scribe turns line breaks into spaces in supported command windows, such as Windows Terminal.
</td>
<td width="50%" valign="top">
<a href="docs/screenshots/history.png"><img src="docs/screenshots/history.png" alt="The History page: demo dictations with when, the app each went to, the text and how long AI cleanup took, kept for 90 days, with search, Copy and Delete" /></a><br />
<b>History.</b> Your dictations stay on your PC, for 90 days unless you choose otherwise, searchable and ready to copy. If one can't be typed, Scribe tells you and keeps it for you to copy from the tray.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<a href="docs/screenshots/usage.png"><img src="docs/screenshots/usage.png" alt="The Usage page for the last 30 days: 48 demo dictations, 915 words and 9.1 minutes of speaking over 16 active days, the top apps, a daily trend chart and the dictionary words that came up" /></a><br />
<b>Usage.</b> How much you dictate, in which apps and on which days, with the dictionary words that came up and one click to add a new one. Worked out on your PC.
</td>
<td width="50%" valign="top">
<a href="docs/screenshots/diagnostics.png"><img src="docs/screenshots/diagnostics.png" alt="The Diagnostics page: Save diagnostics and Report a problem, the logs folder, no AI cleanup problems in the last 7 days, and how long each step takes with the Parakeet speech model" /></a><br />
<b>Diagnostics.</b> How long speech recognition and AI cleanup take on your PC, typically and for 19 in 20 dictations, and Save diagnostics for a bug report.
</td>
</tr>
</table>

And a few more things:

- **The tray.** Right-click the Scribe icon to open Settings, add a word from a recent dictation to your
  dictionary, copy any of your last five dictations, switch microphones, turn AI cleanup on or off, or
  pause dictation. Add to dictionary also has **Save and copy** in its footer: it saves your correction,
  copies the corrected dictation and keeps the window open. After saving, **Copy dictation** copies it again.
- **Mouse buttons.** Use the middle, Back or Forward button as a shortcut, or any other button through the
  key your mouse's software sends for it, such as F13. A button bound on its own stops doing its usual job
  in other apps unless you hold Ctrl, Shift, Alt or Win.
- **Remote Desktop and virtual machines.** In Remote Desktop, Azure Virtual Desktop, Windows 365, Hyper-V,
  VMware, VirtualBox and Citrix windows, Scribe moves its keyboard hook ahead of the remote client's so your
  shortcut reaches Scribe first, though a press in the moment right before or after a move can still reach
  the remote session. It types your text there in small batches, never pasting it, which adds about a
  quarter of a second to a 180-character dictation.
- **Your Windows settings.** Settings and the recording indicator follow your Windows text size, and the
  recording indicator follows your contrast theme and animation setting.

### App-aware formatting on Windows

In **Settings > Dictation**, **Use app-aware formatting** is on, with **Plain text** as its default.
It is on for every install: an install that had it off from an earlier version, when it started off,
has it turned on once, and turning it off afterwards stays off.

In apps Scribe knows write Markdown (such as Claude, GitHub Copilot, Visual Studio Code, Obsidian,
Notion and Slack) without an **App profile** of their own, Scribe pastes a dictation as literal
Markdown in one go rather than typing it line by line, so the app does not continue a bullet or
numbered list with markers of its own ("2. 2."). In Teams, Microsoft Copilot and Codex (the ChatGPT
app), which show pasted Markdown as typed, Scribe pastes **Markdown with formatting**: the same
Markdown text plus a formatted copy of it, so lists, bold, links, code and tables arrive as
formatting. A dictation without Markdown in it pastes as plain text there, as before. Whatever is on your clipboard, a screenshot,
formatted text or copied files included, is kept in memory for the paste and put back afterwards. If
something on it can't be put back exactly (content only the app that copied it can draw, or more than
128 MB), Scribe leaves your clipboard alone and types the text instead.

The first matching **App profile** can inherit the default format or choose Plain text, **Literal
Markdown source** or **Markdown with formatting**, plus its own typing method and typed Enter or
Shift+Enter. Other apps use plain
text. Save applies these choices; Close, then Discard changes, drops unsaved edits.
Turning it off ignores all of these choices, not the existing writing styles or line-break rules.
It never turns AI cleanup on.

Literal Markdown source keeps characters already supplied by recognition, cleanup, your dictionary
or a snippet. It does not convert prose, recover missing bullets, number a list, invent links or add
code fences. Plain text also keeps existing markers. Cleanup can still change code or URLs, strip
fences or join chunks with spaces before this step; this setting does not undo that. Markdown with
formatting renders that same text to HTML on this PC for the paste only (backslashes, entities and
any markup you dictate stay as typed); a typed delivery types the Markdown. There is no RTF paste
mode.

Both Markdown formats need preserved line breaks. In Excel, **Automatic** line breaks keep a
dictation on one line, because a line break there leaves the cell (Shift+Enter selects the cell
above). Save rejects known one-line conflicts; an
inherited conflict at dictation time uses the previous plain-text behavior and typing method, with
a notice. Choose Plain text, or Keep line breaks and check delivery in the target app yourself.
A program match cannot tell a document from a message box, a command window or a different field in
the same window. Teams, Copilot and Scout message boxes are not certified for multiline delivery.
Remote Desktop and virtual machine clients are still always typed into, never pasted into.
**Try dictation** shows the selected format and requested delivery beside the result.

The tray's **Use plain text once** shows an armed check and tooltip, takes only the next recording
Scribe accepts, and expires after 60 seconds. Choose it again to cancel. It does not bypass AI cleanup,
your dictionary or snippets, and is never saved. Choices are captured when recording starts, so a
later Save affects the next recording. Older builds ignore the new settings; saving there can lose
these choices.

## AI cleanup, if you want it

AI cleanup is off until you turn it on. It fixes punctuation and capitalization, drops fillers such as
"um", keeps only what you meant when you correct yourself, and writes a list when you list things, before
the text is typed. You choose where it runs:

- **On this PC.** Your text stays on your PC. Choose how to run it:
  - **Let Scribe manage it,** with [Foundry Local](https://learn.microsoft.com/azure/ai-foundry/foundry-local/).
    Setting it up downloads the AI runtime for your PC and the model you pick, which can take several GB,
    and Scribe removes them if you move AI cleanup elsewhere. Scribe turns off Foundry Local's optional
    telemetry; Foundry Local still sends Microsoft one startup event a session, with none of your text (see
    [Privacy](#privacy)).
  - **Ollama**, **LM Studio** or **TensorSharp**, if you already have one. Scribe lists the models you have in it and
    shows how much memory the loaded model uses. For Ollama and LM Studio, Scribe has the app free that memory after the
    time you set without a dictation, when you pause dictation, when AI cleanup stops using the model, and when you choose
    **Free memory** (which unloads it for any other app that uses the same model too); TensorSharp keeps its hosted GGUF
    model in memory while its server runs and lets you choose which hardware backend (`GGML CUDA`, `Direct CUDA`, `GGML
    Vulkan`, `GGML CPU`, `Pure C# CPU`) and thinking effort to run it with. A small open model does the job: Gemma 4 E2B
    cleans a dictation in about a third of a second on a recent NVIDIA graphics card. If you set LM Studio or TensorSharp
    to require an API key, choose **Another AI service** instead and enter its address and key there.
  - Each app's own settings, folded away under it, choose its **Context size** (how much the model reads at
    once) and whether to **Send your whole vocabulary when it fits** rather than just the words a dictation
    mentions. Every request is kept to what the model's context holds, your dictation first.
  - On Windows, **Free memory when Scribe isn't used** is on AI cleanup under **On this PC**, and on
    **Advanced**. It is one shared choice for speech and AI models: **5 to 60 minutes in 5-minute steps**,
    or **Never**, with existing custom times still supported. Save applies the choice. With Never,
    each new request asks Ollama to keep its model loaded indefinitely; another app or an Ollama
    restart can still free it. LM Studio can still follow its own idle policy. Free memory, pausing
    and switching cleanup off still work.
  - The first dictation after the model was freed waits up to 30 seconds for it to start; a slower start
    leaves that dictation as heard. The recording indicator says **Starting local model** when the
    load is known at the end of recording.
  - A failed or timed-out local model preparation keeps that dictation as heard instead of starting a
    fresh cleanup request and retry behind the same failed load. The next recording checks again.
    Ollama or LM Studio server errors say to check that app; Scribe does not silently change the model,
    context size or GPU settings.
  - A failed setup is a problem, not a model that is still starting. Scribe keeps Ollama's explanation,
    including a model-process crash, and shows it in **Diagnostics** before you change settings. The
    recording indicator's instruction, cleanup failure notification and Try dictation's problem action
    lead there. Opening Diagnostics again refreshes the recorded problems; the current setup failure
    appears even before a dictation has been attempted.
  - Preparation reads only a starting part of the whole vocabulary, at most **4,096 estimated vocabulary
    tokens**, even with a large context selected. Actual dictations still receive their full selected
    vocabulary in the original format. This bounds optional preparation work rather than changing
    the model's memory allocation, and does not repair a native model-loader crash.
  - **Experimental vocabulary compaction** (`SCRIBE_PERF_FLAGS=CompactLocalGlossary`, off by default)
    groups different spoken forms of the same exact spelling on one line, without removing any selected
    spelling or spoken form. The saved context size, Never retention, dictionary entries and word packs
    are unchanged. It remains opt-in: a 25-case local comparison found repeatable rewriting and vocabulary
    regressions despite smaller prompts. `UnboundedLocalPreparation` restores the previous preparation
    vocabulary budget for comparison; it does not change actual dictation requests.
- **Microsoft Foundry,** with your Azure CLI sign-in or an app registration. [Set up a Foundry
  resource](docs/foundry-setup.md) or [use a service principal](docs/service-principal-setup.md). Scribe asks
  the model not to spend time reasoning, which cleans a dictation faster at the same quality. Turning
  off **Let Microsoft Foundry cache what Scribe sends** asks Microsoft Foundry not to use its prompt cache
  for new cleanup requests (see [Privacy](#privacy)).
  - In direct installs (`Scribe-win-x64-Setup.exe` and `Scribe-win-arm64-Setup.exe`, or with
    `SCRIBE_PERF_FLAGS=MaiTranscribeSpeech`), you can also choose **MAI-Transcribe-2** under
    **Settings > Advanced > Speech model** to run speech recognition across 60 languages through your
    Microsoft Foundry connection with vocabulary biasing and automatic fallback to Parakeet on this PC.
    See the **[MAI-Transcribe-2 setup walkthrough with screenshots](docs/mai-transcribe-setup.md)** for
    step-by-step setup with Azure CLI or a service principal.
  - On **Copilot+ PCs** with a Qualcomm Hexagon, Intel AI Boost or AMD XDNA NPU, Foundry Local runs
    NPU-quantized models on the NPU via Windows ML (`QNN`, `OpenVINO`, `Vitis AI`), starts first-time
    setup on `Phi-4 Mini` when no 8 GB+ NVIDIA RTX card is present, and automatically falls back from
    any failed `-npu` build to its CPU counterpart.
- **GitHub Copilot,** with your own Copilot subscription, through the GitHub Copilot command-line tool.
  Each cleanup uses a fresh session and attempts to delete its local session data afterward.
  This is best-effort and does not change GitHub's own retention policy.
- **Another AI service** that works like the OpenAI API, such as OpenRouter, OpenAI, or a server on another
  computer. Choose whether it takes **Chat Completions** or **Responses**; an address that ends in
  `/chat/completions` or `/responses` is used as it is. With Responses, Scribe asks the service not to store
  responses.

Requests using Scribe's OpenAI client also include client language/version, operating system,
processor architecture, runtime name/version and Microsoft.Extensions.AI version headers, sent to the same AI
service. Requests to
Microsoft Foundry also name Microsoft Agent Framework and its version; Scribe removes the list of framework
features Agent Framework would add to them.

Settings doesn't recommend a model. The [local model benchmark](docs/local-model-benchmark.md) compares open
models across Ollama, LM Studio, TensorSharp and Foundry Local, on a graphics card and on the processor
alone, for quality and time, and the [model leaderboard](docs/model-leaderboard.md) ranks the cloud models
against the best of them.

If Microsoft Foundry or another AI service fails its connection check with a temporary connection error,
throttling or a server error, Scribe makes one automatic reconnect at a later recording, once 30 seconds
have passed. It does not poll while idle. A failed reconnect needs a manual retry in Settings; sign-in,
configuration and recognized model-load failures do not trigger this automatic retry.

With Ollama, keep its Windows app running in the background. Seeing a model in Settings isn't proof that
it has loaded or can answer. Ollama chooses where its model runs; Scribe doesn't force CPU mode or set
how many model layers use the GPU. After a model loads, `ollama ps` shows whether it runs on the GPU,
the CPU, or both. This is separate from speech recognition, which runs on the CPU.

On Windows, **Download another model** below Ollama's model list links to its catalog and takes a model
name, such as `deepseek-r1`, `gemma4:12b` or `VicRodger27/Writex:4b`. You can also paste the catalog's
`ollama run` or `ollama pull` command; Scribe uses only its model name, never executes the pasted command,
and refuses extra options or instructions. Keep the publisher and tag when the catalog shows them:
an untagged name asks Ollama for `latest`, which some publishers do not offer.
Choose **Download** to have Ollama download it, with progress and a cancel
button. This uses the internet and can take several GB of disk space, but sends no dictation, writing
style or vocabulary. Nothing downloads just by opening Settings. Ollama keeps canceled parts to resume
later. Once the download finishes, Scribe refreshes the list and asks whether to use the model:
**Use model** saves that choice immediately and checks it in the background when AI cleanup is on,
without saving other edits in the window. The AI cleanup status says when it is ready; saving a choice
alone is not proof that the model can answer. No app restart is needed to apply a normal model switch.
**Keep current model** leaves the choice unchanged. Ollama cloud models cannot be downloaded here.
Ollama owns the downloaded files; Scribe does not remove them when AI cleanup is turned off.
Some Ollama models, including the measured DeepSeek-R1 build, still think when asked not to. If the
short readiness check exhausts its answer allowance without usable text, Scribe checks one fixed
synthetic rewrite with more room and keeps up to 2,048 extra answer tokens for that configuration.
The allowance is fitted into the model's context before vocabulary; Scribe never silently increases
your context-size setting. The larger check has the same first-attempt deadline as a dictation.
An unusable rewrite or insufficient context leaves AI cleanup unavailable and dictation still works
without it. Models that answer the ordinary check keep their existing limits. The allowance is bounded,
not a promise that every thinking model can finish every rewrite: a slow or complex answer can still
fall back to what you said.
When an AI service reports that it cut off or filtered an answer, Scribe keeps that part of your
dictation as heard and reports the failure, rather than typing a partial rewrite. A model using the
extra reasoning allowance must also explicitly report a completed answer.

**Start Ollama** starts a local-only server using the installed Ollama app's command-line program.
It becomes **Stop Ollama** for that instance. Closing Settings doesn't stop it or cancel a requested
Start or Stop. It stops when Scribe closes, including update restarts and forced exits. An Ollama
instance already running outside Scribe is shown, but Scribe never stops it. Stopping warns that AI cleanup,
downloads and other apps using that instance will lose access until it starts again.

If Ollama can list models but AI cleanup can't start, check `%LOCALAPPDATA%\Ollama\server.log`. A native
GPU or driver crash can leave model listing working while model loading fails. Restarting Ollama may
not reset the driver: save your work and restart Windows before retrying. If it still fails, follow
[Ollama's GPU troubleshooting guidance](https://docs.ollama.com/troubleshooting).
Restarting Scribe alone does not restart an Ollama instance running outside it. A failed model process
is reported as a crash, with the server's explanation in Settings, Diagnostics; Scribe does not fix a
driver crash by changing your model, context size, retention or GPU placement.

Test connection checks Microsoft Foundry or another AI service before you save. If the model isn't ready
or doesn't answer, Scribe types what it heard, and you can turn AI cleanup on or off from the tray at any
time.

## Scribe for Mac (preview)

This repository also holds a native macOS version of Scribe, in [`macos/`](macos/README.md). It's an early
preview for Apple Silicon Macs running macOS 13 or later, and you get it by building it from the source
here with one script: there's no signed download yet. It passes its builds and tests in CI on macOS 15
and 26, but it hasn't yet been run on a real Mac, so microphone access, the push-to-talk key and typing
into apps are still unproven there. It recognizes speech with Foundry Local, which you install with
Homebrew, and its default speech model is English only.

With the Xcode Command Line Tools installed:

```bash
brew install microsoft/foundrylocal/foundrylocal
./macos/Scribe/scripts/build-app.sh release
open macos/Scribe/dist/Scribe.app
```

[macos/README.md](macos/README.md) says what works today, what's missing and how to keep macOS from asking
for permissions again after each rebuild.

## Performance

Measured on one desktop PC (AMD Ryzen 9 9900X, Windows 11) with Release builds.

| Speech recognition, model already loaded | Time |
|---|---:|
| A four-second sentence | about 0.12 s |
| A 23-second passage | 0.64 s |

These speech times are examples from one Release scenario run on this PC with eight CPU threads and
generated speech. They time speech recognition after silence trimming, excluding model loading, AI
cleanup and typing. Results vary by PC and recording. To run it yourself:
`dotnet run --project tools/Scribe.AsrCheck -c Release -- --scenarios --quick`.

In the benchmark's tests, 0.5.1 uses far less memory than 0.5.0:

| Measured against 0.5.0 on the same PC | 0.5.0 | 0.5.1 |
|---|---:|---:|
| Managed allocation per synthetic 8-second capture, dictionary and history cycle | 9.19 MB | 1.18 MB |
| Full memory collections per 25 such cycles, after the first 25 | 7 to 11 | 0 |
| Private memory after collection in a synthetic idle-release test | 212.6 MiB | 54.1 MiB |
| Your words and every word pack applied to a short dictation | 0.45 ms | 0.22 ms |

These tests do not measure Scribe's total RAM use. The capture, dictionary and history test excludes
speech recognition, AI cleanup and typing. The idle-release test uses a synthetic heap, not the running
app.

The [local performance benchmark](docs/local-performance-benchmark.md) has the full results, the speech
samples included, and how to reproduce them.

## Privacy

- **Local speech keeps audio on your PC.** It's recognized on your PC and discarded, unless you turn on audio
  history, which keeps recordings on your PC for at most 7 days and 250 MB.
- **Cloud speech is an explicit choice.** Selecting MAI-Transcribe-2 sends each dictation's audio and up to
  500 phrases from your dictionary and AI-permitted word packs to your configured Microsoft Foundry resource.
  It is available in direct installs, or in Store installs with `MaiTranscribeSpeech` enabled.
  See the [setup guide](docs/mai-transcribe-setup.md) and [privacy policy](PRIVACY.md). Turning AI cleanup
  off does not turn cloud speech off; select a local speech model to keep audio on your PC.
- **Local speech recognition:** Parakeet runs on your CPU through
  [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx).
- **AI cleanup is optional, and goes where you choose.** AI cleanup never sends audio. On this PC, with Scribe's own model, Ollama, LM
  Studio or TensorSharp, your text, instructions and vocabulary stay on your PC. With Microsoft Foundry, GitHub Copilot or another AI
  service, each cleanup request sends the text Scribe recognized for that dictation (never audio), Scribe's
  cleanup instructions with your writing style, and the words from your dictionary plus the word packs you
  let AI cleanup use that the dictation appears to mention (up to 5,000 words or phrases, or 80 with the
  short instructions, which a server on your PC such as Ollama or LM Studio gets unless you choose
  otherwise). A word whose written text spans more than one line or runs past 100 characters, such as a
  signature, stays out. It goes only to the service you set up. With a server on your PC, starting a
  dictation also sends it the instructions with no dictated text, and none of your vocabulary unless you
  chose to send your whole vocabulary to it, so a model it unloaded is ready by the time you stop talking.
- **Foundry Local's startup event.** Scribe turns off Foundry Local's optional telemetry, but the first time
  Scribe starts Foundry Local in a session, Foundry Local sends Microsoft one startup event that no setting
  turns off: Scribe's name and version, Foundry Local's version, the Windows version, the processor, the
  amount of memory, the PC's maker and model, and an identifier taken from the PC's first network adapter.
  It carries none of your text, vocabulary or audio.
- **Microsoft Foundry.** Scribe asks Microsoft Foundry not to store the response, though Microsoft's abuse
  monitoring can still keep a sample of flagged prompts and responses for review, as its
  [data privacy page](https://learn.microsoft.com/azure/foundry/responsible-ai/openai/data-privacy)
  explains. Its prompt cache may also keep temporary data derived from each request for at least 30
  minutes (up to 24 hours on some models). Turning off **Let Microsoft Foundry cache what Scribe sends**
  asks it not to use that cache for new cleanup requests. That works on GPT-5.6 and later models on
  Standard deployments; earlier models and provisioned deployments can't turn caching off, and Scribe
  can't clear what the cache already holds.
- **Usage and Diagnostics are worked out on your PC.** The Usage page's optional AI summary runs only when
  you ask for it, and sends usage totals and recurring vocabulary from your dictionary and the word packs
  you let AI cleanup use: never your dictations, audio, app names or dictation timestamps.

The [privacy policy](PRIVACY.md) lists what Scribe stores, what each request carries, and how to delete it.

## Build from source

You'll need Windows 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/ChrisMcKee1/scribe.git
cd scribe
pwsh ./scripts/Download-Models.ps1   # one time: the speech models, about 1.2 GB
dotnet build Scribe.slnx -c Debug
dotnet run --project src/Scribe.App
```

The build targets the architecture you're on, and either kind of PC can build the other with
`-r win-x64` or `-r win-arm64`. [CONTRIBUTING.md](CONTRIBUTING.md) covers the project layout, tests and
pull requests, and the [Microsoft Store submission checklist](docs/microsoft-store-submission.md) covers
Store releases.

Questions, ideas or bugs? Open a [GitHub issue](https://github.com/ChrisMcKee1/scribe/issues/new), and
please leave dictations, audio, keys and other private details out of it. If Scribe earns a place in your
day, a star on this repository helps other people find it.

## Licenses & attribution

Scribe is released under the [MIT License](LICENSE). It builds on excellent open work:

- **Parakeet TDT 0.6b v3**: © NVIDIA, [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/)
- **Parakeet Unified 0.6B (English)**: licensed by NVIDIA Corporation under the
  [NVIDIA Open Model License](https://www.nvidia.com/content/dam/en-zz/Solutions/license-agreements/enterprise-software/nvidia-open-model-license-agreements-24-10-2025.pdf).
  The agreement and its Notice ship beside the model, in `models\parakeet-unified-en-0.6b-int8`.
- **Moonshine**: © Useful Sensors, MIT
- **Qwen3-ASR 0.6B** (optional download): © Alibaba Cloud (Qwen team),
  [Apache-2.0](https://www.apache.org/licenses/LICENSE-2.0), in sherpa-onnx's int8 export
- **sherpa-onnx**: Apache-2.0 (Next-gen Kaldi / k2-fsa), with **ONNX Runtime**: © Microsoft, MIT
- **Silero VAD**: MIT
- **Microsoft Agent Framework** (`Microsoft.Agents.AI`, `Microsoft.Agents.AI.GitHub.Copilot`): © Microsoft, MIT
- **GitHub Copilot SDK** (`GitHub.Copilot.SDK`): © GitHub, MIT
- **Also:** WPF UI, NAudio, H.NotifyIcon, Velopack, the OpenAI package for .NET, OllamaSharp, the Foundry
  Local SDK, Microsoft.Extensions.AI, Microsoft.Data.Sqlite and the Azure SDK for .NET (all MIT); SQLitePCLRaw
  and OpenTelemetry .NET (Apache-2.0); Markdig, © Alexandre Mutel (BSD-2-Clause); SQLite (public domain); and
  the Windows App SDK (Microsoft Software License Terms).
