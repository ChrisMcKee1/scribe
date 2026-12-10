# Scribe AI Cleanup & Speech: Model Leaderboard

AI cleanup remeasured December 9 to 10, 2026; speech recognition last measured October 23, 2026. Speed and
quality benchmark of cloud frontier models (Microsoft Foundry in South Central US and GitHub Copilot) against the
top local models on this PC, plus speech recognition benchmarks comparing local **Parakeet TDT 0.6B v3** against
**MAI-Transcribe-2** on Microsoft Foundry. For the full local comparison across Ollama, TensorSharp, LM Studio and
Foundry Local, see the [Local AI Cleanup Benchmark](local-model-benchmark.md).

## TL;DR: What to Use

Cleanup rows are the December 2026 measurements ([evidence](benchmarks/cleanup-models-2026-12-09.json)) unless
marked October. Quality is a blind judge's score out of 100; differences under about 5 points are within its noise.

| Scenario | Recommended Model | Where It Runs | Quality (/100) | Median (P50) | P95 | Why |
|---|---|---|---:|---:|---:|---|
| **Cloud default (best balance)** | **`gpt-6.1-terra`** | Microsoft Foundry (`DataZoneStandard`, South Central US) | **94.8** | **1.14 s** | **1.42 s** | Tied with the top score and the tightest cloud tail measured; no reasoning tokens. |
| **Cloud, highest score** | **`gpt-5.6-terra`** | Microsoft Foundry (`DataZoneStandard`, South Central US) | **95.5** | **1.11 s** | 6.01 s | Top score again, but 6 of 75 requests took 5.7 to 7.8 s in this run. |
| **Cloud, highest fidelity with reasoning** | `gpt-6.1-sol` | Microsoft Foundry (`DataZoneStandard`, South Central US, `low` reasoning) | 94.8 | 2.03 s | 4.52 s | Same score as `gpt-6.1-terra` at nearly twice the latency. |
| **Cloud through GitHub Copilot** | `gemini-4-hydrogen` | GitHub Copilot | 95.1 | 8.85 s | 14.99 s | Top-tier quality, but Copilot sessions are slow; `claude-sonnet-5.5` currently refuses Scribe's sessions (see Key Findings). |
| **Cloud, budget (October, not remeasured)** | `gpt-5.4-mini` | Microsoft Foundry (no longer deployed on the measured resource) | 87.9 | 0.98 s | 1.30 s | October 23 figures; deploy it again to remeasure. |
| **Local, 16 GB GPU (#1 overall)** | **Gemma 4 26B-A4B** (`UD-IQ3_S`) | LM Studio 0.4.30 (`16K` context) or Ollama 0.40.21 (`gemma4:26b-a4b-iq3s`, `32K`) | **93.5 / 93.6** | **0.72 s** / 1.09 s | **1.31 s** / 3.50 s | Cloud-tier quality at no token cost; LM Studio is now the faster runtime for it. |
| **Local, 16 GB GPU (TensorSharp, October, not remeasured)** | Gemma 4 26B-A4B (`UD-IQ3_S`) | TensorSharp (`ggml_cuda`, `16K` context) | 93.7 | 1.09 s | 1.56 s | October 23 figures; TensorSharp was not installed for the December run. |
| **Local, Copilot+ PC NPU** | **`phi-4-mini` / `qwen2.5-1.5b`** | Foundry Local + Windows ML (`QNN`, `OpenVINO`, `Vitis AI`) | 75.6 / 67.6 (GPU builds) | NPU not measured | n/a | Selected automatically on Copilot+ PC NPUs with automatic `-npu` to CPU fallback; the scores are their CUDA and TensorRT-RTX builds on this PC. |
| **Local, zero external install** | **`qwen2.5-7b` / `qwen2.5-1.5b`** | Foundry Local (built in) | 80.3 / 67.6 | **0.55 s / 0.29 s** | 0.90 s / 0.66 s | Shipped defaults. `qwen3.5-9b` (86.8, 0.98 s) and `qwen2.5-14b` (86.0, 1.00 s) scored higher in Foundry Local's catalog. |
| **Speech, offline default** | **`Parakeet TDT 0.6B v3 (INT8)`** | On this PC (`sherpa-onnx` CPU) | **97.7% word cov.** | **0.12 s** (4 s clip) | **0.64 s** (23 s clip) | ~25x realtime across 25 European languages; zero network dependency. |
| **Speech, 60-language cloud** | **`MAI-Transcribe-2`** | Microsoft Foundry (`transcriptions:transcribe` REST) | **60 languages + bias** | **0.71 s** (4 s clip) | **1.57 s** (23 s clip) | Built-in `phraseList` vocabulary biasing, `clean`/`verbatim` style, and offline Parakeet fallback. |

---

## Current 25-Case Leaderboard (December 2026)

Every model below ran Scribe's production `TextCleanupService` (Scribe 0.5.21) across the frozen 25-case suite
([cases](benchmarks/gpt6-astra-2026-09-04.json)), three times each (75 timed rewrites), with Scribe's shipped writing
style, mentioned-vocabulary selection (`VocabularyMentions`), production vocabulary admission and response guards.
All answers, cloud and local, were graded together in identity-blind packets by Claude Sonnet 5.5 across four
dimensions: **45% fidelity, 25% instruction adherence, 20% disfluency removal and 10% mechanics**. The September
`gpt-5.6-terra` answers were regraded in the same pool as an anchor (94.3), so its drift from the October board shows
the judge's spread. Cold is the first request after the model loaded or the client connected, which the medians
exclude. Evidence: [cleanup-models-2026-12-09.json](benchmarks/cleanup-models-2026-12-09.json).

| Rank | Model | Provider & SKU | Quality | 95% CI | Fid / Inst / Disf / Mech | Fallbacks | Cold | Median (P50) | P95 |
|---:|---|---|---:|---|---:|---:|---:|---:|---:|
| 1 | **`gpt-5.6-terra`** | Foundry (`DataZoneStandard`, South Central US) | **95.5** | 93.6 to 97.1 | 94.4 / 95.5 / 97.2 / 96.8 | 0/75 | 1,567 ms | **1,111 ms** | 6,009 ms |
| 2 | `gemini-4-hydrogen` | GitHub Copilot | 95.1 | 92.9 to 97.1 | **95.2** / 94.6 / 95.3 / 95.7 | 0/75 | 12,544 ms | 8,846 ms | 14,992 ms |
| 3 | **`gpt-6.1-terra`** (new) | Foundry (`DataZoneStandard`, South Central US) | **94.8** | 92.7 to 96.7 | 93.9 / 94.3 / 97.1 / 95.9 | 0/75 | 1,411 ms | **1,136 ms** | **1,417 ms** |
| 3 | **`gpt-6.1-sol`** | Foundry (`DataZoneStandard`, South Central US, `low` reasoning) | **94.8** | 92.3 to 96.7 | 93.8 / 94.2 / 97.1 / 95.9 | 0/75 | 3,515 ms | 2,026 ms | 4,519 ms |
| 5 | **Gemma 4 26B-A4B** (`gemma4:26b-a4b-iq3s`) | Local Ollama 0.40.21 (`RTX 5080`, `32K`, MTP) | **93.6** | 90.9 to 96.0 | 92.2 / 93.9 / 95.4 / 95.5 | 0/75 | 1,307 ms | 1,094 ms | 3,499 ms |
| 6 | **Gemma 4 26B-A4B** (`UD-IQ3_S`) | Local LM Studio 0.4.30 (`RTX 5080`, `16K`) | **93.5** | 90.4 to 96.1 | 91.9 / 94.1 / 95.2 / 95.7 | 0/75 | 1,756 ms | **724 ms** | **1,308 ms** |
| 7 | `gpt-6.2-sol` (new) | Foundry (`DataZoneStandard`, South Central US) | 93.3 | 91.5 to 95.0 | 91.7 / 92.8 / 96.6 / 95.3 | 0/75 | 1,827 ms | 1,284 ms | 2,841 ms |
| 8 | `gpt-6-sol` | Foundry (`DataZoneStandard`, South Central US, `none` reasoning) | 93.1 | 91.4 to 94.8 | 91.0 / 92.7 / 96.9 / 95.9 | 0/75 | 1,301 ms | 1,170 ms | 2,791 ms |
| 9 | `gpt-6-luna` | GitHub Copilot | 92.7 | 90.1 to 95.0 | 91.5 / 92.5 / 94.7 / 94.7 | 0/75 | 7,418 ms | 4,756 ms | 6,793 ms |
| 10 | `claude-haiku-5.5` (new) | GitHub Copilot | 85.9 | 79.8 to 91.3 | 83.5 / 85.0 / 89.7 / 91.5 | 0/75 | 3,314 ms | 2,838 ms | 6,174 ms |
| n/a | `claude-sonnet-5.5` | GitHub Copilot | not measured | | | every session refused | | | |

- **Not remeasured:** `gpt-5.4-mini`, `Mistral-Large-3`, `grok-4-1-fast-non-reasoning`, `grok-4.7`, `MAI-Thinking-1`
  and the Phi models are no longer deployed on the measured Microsoft Foundry resource, and `gpt-6-luna` moved to
  GitHub Copilot, where its latency includes Copilot's session overhead. Their October figures are below.
- The full local board, including Foundry Local and the newer local candidates, is in the
  [Local AI Cleanup Benchmark](local-model-benchmark.md).

### October 2026 board (not remeasured in December)

Rows from the October 23 board for models the December run did not measure again, graded in that earlier pool
(Claude Sonnet 5.5 judge); compare them with the December rows only loosely.

| Model | Provider & SKU | Quality | 95% CI | Fallbacks | Median (P50) | P95 |
|---|---|---:|---|---:|---:|---:|
| `claude-sonnet-5.5` | GitHub Copilot | 94.0 | 91.2 to 96.6 | 0/50 | 10,604 ms | 16,050 ms |
| `gpt-6-luna` | Foundry (`DataZoneStandard`, South Central US) | 92.3 | 88.2 to 95.9 | 0/50 | 995 ms | 2,685 ms |
| `MAI-Thinking-1` | Foundry (`GlobalStandard`, South Central US) | 90.7 | 87.4 to 93.6 | 0/50 | 11,944 ms | 21,065 ms |
| `Mistral-Large-3` | Foundry (`DataZoneStandard`, South Central US) | 90.6 | 85.7 to 94.3 | 0/50 | 1,387 ms | 6,683 ms |
| `grok-4-1-fast-non-reasoning` | Foundry (`DataZoneStandard`, South Central US) | 89.3 | 84.0 to 93.7 | 0/50 | 1,381 ms | 2,539 ms |
| `grok-4.7` | Foundry (`DataZoneStandard`, South Central US) | 89.2 | 81.3 to 95.6 | 6/50 | 12,819 ms | 45,024 ms |
| `gpt-5.4-mini` | Foundry (`DataZoneStandard`, South Central US) | 87.9 | 82.0 to 92.7 | 0/50 | 980 ms | 1,303 ms |
| `Phi-4` | Foundry (`GlobalStandard`, South Central US) | 76.3 | 70.5 to 81.7 | 0/50 | 1,874 ms | 3,488 ms |
| `nemotron-3-nano:4b` | Local Ollama 0.40.7 (`RTX 5080`, `32K`) | 71.4 | 64.3 to 78.3 | 0/50 | 321 ms | 544 ms |
| `Phi-4-mini-instruct` | Foundry (`GlobalStandard`, South Central US) | 37.8 | 32.4 to 43.1 | 25/50 | 4,204 ms | 35,197 ms |

*Earlier South Central US comparison note:* `gpt-6-astra` (`DataZoneStandard`, South Central US)
scored within 0.3 points of `gpt-5.6-terra` and `gpt-5.6-sol` across 150 samples, at a 5.53 s
median (8.52 s p95). `gpt-5.6-luna` scored within 1.4 points at a 2.59 s median.

---

## Key Findings

1. **The top of the board is unchanged, and the new `gpt-6.1-terra` ties it with the best tail.** `gpt-5.6-terra`
   (95.5), `gpt-6.1-terra` (94.8), `gpt-6.1-sol` (94.8) and local Gemma 4 26B-A4B (93.5 to 93.6) are statistically
   tied. `gpt-6.1-terra` kept 95% of its 75 answers within 1.42 s, while `gpt-5.6-terra` had six answers of 5.7 to
   7.8 s that took its p95 to 6.0 s. `gpt-6.2-sol` (93.3) is no better than `gpt-6-sol` (93.1).
2. **Gemma 4 26B-A4B is still the best local model, and LM Studio now runs it fastest.** LM Studio 0.4.30 answered in
   724 ms typically (1.31 s p95), against 3.76 s for LM Studio 0.4.25 in October. Ollama 0.40.21 took 1.09 s with the
   MTP draft head and 1.23 s without it, against 0.46 s on Ollama 0.40.7 in October: 0.40.21 runs Gemma 4 through
   `llama-server` with a `chatml` template, and the whole Gemma 4 family slowed by two to three times there, while
   Qwen3 and Granite models kept their speed.
3. **GitHub Copilot is the slow path, and currently a broken one for Claude Sonnet 5.5.** Every Copilot request
   carried 111,000 to 176,000 input tokens, the Copilot runtime's own system prompt and tool definitions around
   Scribe's instructions, against about 1,500 through Microsoft Foundry. `claude-sonnet-5.5` refused every Scribe
   session ("static system messages and tool definitions exceed this model's context budget"), while the blind judge,
   which removes the runtime's tools and replaces its system message, ran on the same model. On this PC the installed
   Copilot command-line tool (1.0.124) also speaks a newer SDK protocol (4) than any published .NET SDK (3), so the
   Copilot rows used the runtime that GitHub.Copilot.SDK 1.0.34 bundles.
4. **Reasoning models still pay a latency tax without improving dictation cleanup.** Scribe negotiates the lowest
   reasoning effort a deployment accepts (`none` for the Terra and `gpt-6-sol` deployments, `low` for `gpt-6.1-sol`);
   `gpt-6.1-sol` scored the same as `gpt-6.1-terra` at nearly twice the median.
5. **Mentioned vocabulary keeps cloud requests small.** Microsoft Foundry requests averaged about 1,500 input tokens,
   about 1,100 of them served from its prompt cache (none for `gpt-6.2-sol`), with `store=false` on every request.

---

## Speech Recognition Leaderboard: Local Parakeet vs. Microsoft Foundry (`MAI-Transcribe-2`)

Measured on October 23, 2026 across all 14 speech fixtures in `tests/fixtures/speech/` (`1.92 s` to
`23.26 s`), comparing Scribe's default on-device **Parakeet TDT 0.6B v3 (INT8)** (`8` CPU threads on
Ryzen 9 9900X) against the **Microsoft Foundry Speech REST API**
(`/speechtotext/transcriptions:transcribe?api-version=2025-10-15`, South Central US resource
`foundry-cmckee` in tenant `12e59739-a641-4820-be41-4d20864d2db7`, with `phraseList` vocabulary
biasing `["Azure DevOps", "Scribe", "GitHub Copilot", "Kubernetes"]`).

| Speech Model & Configuration | Languages | Network | Median (P50) | P95 (23.3 s clip) | Mean RTF | Vocabulary Biasing | Offline Fallback |
|---|---|---|---:|---:|---:|---|---|
| **`Parakeet TDT 0.6B v3 (INT8)`** (`sherpa-onnx` CPU, default) | 25 European | None (100% offline) | **121 ms** | **638 ms** | **0.038** (~26x realtime) | Post-processing dictionary + word packs | Native offline |
| **`MAI-Transcribe-2`** (`transcriptions:transcribe`, Microsoft Foundry) | 60 languages | HTTPS multipart WAV + JSON | **710 ms** | **1,571 ms** | **0.168** (~6x to 14.8x realtime) | Built-in `phraseList.phrases` (up to 500 terms) + post-processing | Automatic fallback to local Parakeet |

### Per-Fixture Comparison (Local Parakeet CPU vs. Microsoft Foundry Cloud Speech)

| Fixture | Audio (s) | Local Parakeet Decode (ms) | Local RTF | Foundry Speech Round-Trip (ms) | Foundry RTF | Raw Cloud Output with `phraseList` Biasing |
|---|---:|---:|---:|---:|---:|---|
| `snippet-address.wav` | 2.02 | 76 ms | 0.06 | 588 ms | 0.29 | `Insert my address.` |
| `dict-scribe.wav` | 3.97 | 123 ms | 0.04 | 654 ms | 0.17 | `Scribe types whatever I say into the window that has focus.` |
| `pangram.wav` | 3.38 | 135 ms | 0.05 | 657 ms | 0.20 | `The quick brown fox jumps over the lazy dog.` |
| `sentence.wav` | 4.00 | 119 ms | 0.04 | 665 ms | 0.17 | `Please send the report to the team before Friday afternoon.` |
| `dict-kubernetes.wav` | 4.14 | 129 ms | 0.04 | 669 ms | 0.16 | `The Cuba Ernets cluster restarted overnight after the upgrade.` (repaired by dictionary) |
| `question.wav` | 3.72 | 109 ms | 0.04 | 674 ms | 0.18 | `Can you send me the latest version of the design document?` |
| `snippet-signature.wav` | 1.92 | 76 ms | 0.06 | 686 ms | 0.36 | `Insert my signature.` |
| `list.wav` | 5.07 | 139 ms | 0.03 | 710 ms | 0.14 | `We need milk, eggs, bread, coffee, and a bag of apples.` |
| `dict-azure-devops.wav` | 4.56 | 137 ms | 0.04 | 716 ms | 0.16 | `We track every bug in Azure DevOps and review the board on Monday morning.` |
| `dict-github-copilot.wav` | 3.99 | 117 ms | 0.04 | 740 ms | 0.18 | `Ask GitHub Copilot to explain why the build is failing.` |
| `longer.wav` | 6.26 | 177 ms | 0.03 | 742 ms | 0.12 | `The engineer opened the laptop, checked the microphone, and started dictating a message.` |
| `numbers-time.wav` | 6.10 | 159 ms | 0.03 | 775 ms | 0.13 | `The meeting moved to 330 on Tuesday, and 42 people signed up for the workshop.` |
| `greeting.wav` | 4.16 | 121 ms | 0.04 | 805 ms | 0.19 | `Hello, this is a test of the Scribe dictation system.` |
| `long-passage.wav` | 23.26 | 638 ms | 0.03 | 1,571 ms | 0.07 | `Good morning everyone. Before we start the planning meeting...` (100% match) |

### Key Speech & Regional Findings

- **Regional `enhancedMode` availability and automatic Fast Transcription fallback:**
  Microsoft Learn documents `enhancedMode.model = "MAI-Transcribe-2"` as active in six LLM Speech
  regions (`eastus`, `westus`, `westus2`, `northeurope`, `centralindia`, `southeastasia`). When a
  user's Microsoft Foundry resource is in another Speech region (such as `southcentralus`), the first
  request with `enhancedMode` returns HTTP 400 (`"Enhanced mode with model is currently not supported
  yet."`). `MaiTranscribeClient` catches that regional 400, retries immediately with standard Azure
  Fast Transcription and `phraseList` biasing on the same endpoint, and remembers the host for the
  session so every subsequent dictation completes in a single request (~710 ms median).
- **Negligible client overhead (`MaiTranscribeBenchmarks`):**
  In-memory PCM16 WAV encoding (`MaiWavEncoder.EncodePcm16Wav`) takes **66.34 us** (`125.09 KB`) for
  a 4-second clip and **463.91 us** (`718.93 KB`) for a 23-second passage; building the JSON
  definition with 500 bias phrases takes **11.63 us** (`55.20 KB`). See
  [mai-transcribe-setup.md](mai-transcribe-setup.md) for the step-by-step setup guide.

---

## Broader Golden-Suite Reference (Earlier 6-Case Cloud Survey)

For reference on older or secondary Azure deployments tested on the 6-case Golden Suite (`gpt-4.1`
golden judge):

| Model | Quality (/100) | Grade | Median | Notes |
|---|---:|---|---:|---|
| `gpt-5.2` | 90 | A- | 2.86 s | High quality, superseded by `gpt-5.6-terra` and `gpt-6.1-sol`. |
| `gpt-5.4` | 87 | B+ | 1.82 s | Superseded by `gpt-6-luna` (995 ms) and `gpt-5.6-terra` (1.30 s). |
| `gpt-chat-latest` | 86 | B | 1.70 s | Fast non-reasoning chat deployment. |
| `gpt-5.1` | 86 | B | 2.30 s | Older reasoning generation. |
| `gpt-4.1` | 85 | B | 1.95 s | Reliable non-reasoning baseline. |
| `DeepSeek-V4-Flash` | 85 | B | 2.46 s | Fast when warm; South Central `DataZoneStandard` cold-start can exceed 30 s. |
| `gpt-5.3-codex` | 82 | B- | 1.41 s | Code-tuned; occasionally alters prose quotes. |
| `gpt-4o` | 82 | B- | 1.52 s | Legacy baseline. |
| `DeepSeek-V3.2` | 81 | B- | 2.57 s | Superseded by V4. |
| `cohere-command-a` | 80 | B- | 2.61 s | Solid mechanics, weaker on self-corrections. |
| `gpt-4.1-mini` / `gpt-5.4-nano` | 79 / 77 | C+ | 1.88 s / 1.69 s | Slower and no better than `gpt-5.4-mini` (980 ms). |
| `Llama-3.3-70B-Instruct` | 71 | C- | 2.61 s | Outperformed by local `gemma4:12b` and `gemma4:26b-a4b-iq3s`. |
| `Kimi-K2.5` / `Kimi-K2.6` / `Llama-4-Maverick-17B` | 8 to 14 | F | 3.5 to 6.5 s | Unchanged or unusable output; Scribe falls back to raw transcript. |

---

## Reproduce

```powershell
# Set SCRIBE_DATA_DIR to a scratch folder first. Benchmark cloud deployments against the 25 frozen cases
dotnet run -c Release --project tools/Scribe.Evals -- --benchmark --no-local --runs 3 --no-judge --no-wav `
  --endpoint https://<resource>.cognitiveservices.azure.com/ `
  --subscription <subscription-id> --tenant <tenant-id> `
  --cloud-models "gpt-5.6-terra,gpt-6.1-terra,gpt-6.1-sol,gpt-6.2-sol,gpt-6-sol" `
  --cases-from docs/benchmarks/gpt6-astra-2026-09-04.json `
  --glossary-libraries default --vocabulary mentioned --admitted --clean-timeout 0 `
  --out runs/cloud-foundry

# GitHub Copilot models go in the local roster with a copilot: prefix. If the installed Copilot command-line tool
# speaks a newer protocol than the SDK, point GITHUB_COPILOT_CLI_PATH at a runtime the SDK accepts, and set
# COPILOT_HOME to an empty folder so no MCP servers or plugins add to each request.
dotnet run -c Release --project tools/Scribe.Evals -- --benchmark --no-cloud --runs 3 --no-judge --no-wav `
  --local-models "copilot:gemini-4-hydrogen,copilot:gpt-6-luna,copilot:claude-haiku-5.5" `
  --cases-from docs/benchmarks/gpt6-astra-2026-09-04.json `
  --glossary-libraries default --vocabulary mentioned --admitted --clean-timeout 0 `
  --out runs/cloud-copilot

# Grade all outputs together with the identity-blind judge, with the September answers as an anchor
dotnet run -c Release --project tools/Scribe.Evals -- --blind-judge `
  --judge-model claude-sonnet-5.5 `
  --judge-results runs/cloud-foundry/results.json,runs/cloud-copilot/results.json `
  --judge-anchors "docs/benchmarks/gpt6-astra-2026-09-04.json:gpt-5.6-terra@1" `
  --out runs/cloud-judge
```
