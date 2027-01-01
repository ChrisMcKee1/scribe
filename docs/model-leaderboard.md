# Scribe AI Cleanup & Speech: Model Leaderboard

AI cleanup remeasured December 9 to 10, 2026; speech recognition updated January 1, 2027. Speed and quality
benchmark of cloud frontier models (Microsoft Foundry in South Central US and GitHub Copilot) against the top local
models on this PC, plus speech recognition benchmarks for every local speech model (Parakeet, Moonshine and Qwen3-ASR)
and **MAI-Transcribe-2** on Microsoft Foundry. For the full local comparison across Ollama, TensorSharp, LM Studio and
Foundry Local, see the [Local AI Cleanup Benchmark](local-model-benchmark.md).

## TL;DR: What to Use

Cleanup rows are the December 2026 measurements ([evidence](benchmarks/cleanup-models-2026-12-09.json)), every
answer graded in one blind pool. Quality is a blind judge's score out of 100; differences under about 5 points are
within its noise.

| Scenario | Recommended Model | Where It Runs | Quality (/100) | Median (P50) | P95 | Why |
|---|---|---|---:|---:|---:|---|
| **Cloud default (best balance)** | **`gpt-6.1-terra`** | Microsoft Foundry (`DataZoneStandard`, South Central US) | **94.3** | **1.14 s** | **1.42 s** | Statistically tied with the top score and the tightest cloud tail measured; no reasoning tokens. |
| **Cloud, highest score** | **`gpt-5.6-terra`** | Microsoft Foundry (`DataZoneStandard`, South Central US) | **95.5** | **1.11 s** | 6.01 s | Top score again, but 6 of 75 requests took 5.7 to 7.8 s in this run. |
| **Cloud, highest fidelity with reasoning** | `gpt-6.1-sol` | Microsoft Foundry (`DataZoneStandard`, South Central US, `low` reasoning) | 94.8 | 2.03 s | 4.52 s | Same tier as `gpt-6.1-terra` at nearly twice the latency. |
| **Cloud through GitHub Copilot** | `claude-sonnet-5.5` | GitHub Copilot (Scribe 0.6.0 or later) | 94.5 | 6.46 s | 7.78 s | Fastest top-tier Copilot model; `gemini-4-hydrogen` scored 94.9 at 13.1 s. Needs Scribe 0.6.0 or later (see Key Findings). |
| **Cloud, budget** | `gpt-5.4-mini` | Microsoft Foundry (`DataZoneStandard`, South Central US) | 87.8 | 0.85 s | 1.17 s | Fastest cloud model measured, at a visible quality cost. |
| **Local, 16 GB GPU (#1 local)** | **Gemma 4 26B-A4B** (`UD-IQ3_S`) | LM Studio 0.4.30 (`16K` context), Ollama 0.40.21 (`gemma4:26b-a4b-iq3s`, `32K`) or TensorSharp 2026.12.09 (`16K`) | **93.8 / 93.7 / 94.6** | **0.72 s** / 1.09 s / 1.56 s | **1.31 s** / 3.50 s / 2.86 s | Cloud-tier quality at no token cost on all three runtimes; LM Studio is the fastest. |
| **Local, Copilot+ PC NPU** | **`phi-4-mini` / `qwen2.5-1.5b`** | Foundry Local + Windows ML (`QNN`, `OpenVINO`, `Vitis AI`) | 76.1 / 65.6 (GPU builds) | NPU not measured | n/a | Selected automatically on Copilot+ PC NPUs with automatic `-npu` to CPU fallback; the scores are their CUDA and TensorRT-RTX builds on this PC. |
| **Local, zero external install** | **`qwen3.5-9b` / `qwen2.5-7b` / `qwen2.5-1.5b`** | Foundry Local (built in) | 86.9 / 81.3 / 65.6 | **0.98 s / 0.55 s / 0.29 s** | 1.85 s / 0.90 s / 0.66 s | Shipped defaults from 0.6.0: `qwen3.5-9b` on an NVIDIA RTX card with 12 GB or more, `qwen2.5-7b` on 8 to 11 GB, `qwen2.5-1.5b` elsewhere. `qwen2.5-14b` scored 86.0 at 1.00 s. |
| **Speech, offline default** | **`Parakeet Ultra 0.6B (INT8)`** | On this PC (`sherpa-onnx` 2.0.4 CPU) | **6.3% WER** (1,400 recorded English clips) | **0.11 s** (clips under 7 s) | n/a | Not beaten by another 25-language model on any of 19 sets in January 2027, ~47x realtime, 25 European languages; zero network dependency. |
| **Speech, English only** | **`Parakeet Unified 0.6B`** | On this PC (ships with the app) | **6.3% WER** (same 1,400 clips) | **0.16 s** | **0.67 s** | Ties Ultra on clear English, behind it with other voices in the room; writes times as `3:30`. |
| **Speech, smallest and fastest** | **`Moonshine v2 Base` / `Tiny`** | On this PC (download, 111 MB / 30 MB) | **2.9% / 6.3% WER** | **0.09 s / 0.06 s** | 0.74 s / 0.54 s | Tiny is the fastest model but the most likely to mishear. |
| **Speech, non-European languages** | **`Qwen3-ASR 0.6B`** | On this PC (download, 879 MB) | **2.9% WER** (English) | 0.62 s | 3.76 s | 30 languages including Chinese, Japanese, Korean and Arabic; about 6x realtime. |
| **Speech, 60-language cloud** | **`MAI-Transcribe-2`** | Microsoft Foundry (`transcriptions:transcribe` REST) | **60 languages + bias** | **0.71 s** (4 s clip) | **1.57 s** (23 s clip) | Built-in `phraseList` vocabulary biasing, `clean`/`verbatim` style, and offline Parakeet fallback. |

---

## Current 25-Case Leaderboard (December 2026)

Every model below ran Scribe's production `TextCleanupService` (Scribe 0.5.21) across the frozen 25-case suite
([cases](benchmarks/gpt6-astra-2026-09-04.json)), three times each (75 timed rewrites), with Scribe's shipped writing
style, mentioned-vocabulary selection (`VocabularyMentions`), production vocabulary admission and response guards.
The GitHub Copilot rows ran the build from PR #114 (Copilot sessions get no tools and only Scribe's instructions)
with the user's own Copilot settings folder. All answers, cloud and local, were graded together in identity-blind
packets by Claude Sonnet 5.5 across four dimensions: **45% fidelity, 25% instruction adherence, 20% disfluency
removal and 10% mechanics**. The September `gpt-5.6-terra` answers were regraded in the same pool as an anchor (94.3),
and the judge's calibration spread between packets averaged 7.6 points (25.1 at most) over 50 repeated items. Cold
is the first request after the model loaded or the client connected, which the medians exclude. The three local
Gemma 4 26B-A4B rows are included for comparison; the full local board is in the
[Local AI Cleanup Benchmark](local-model-benchmark.md). Evidence:
[cleanup-models-2026-12-09.json](benchmarks/cleanup-models-2026-12-09.json).

| Rank | Model | Provider & SKU | Quality | 95% CI | Fid / Inst / Disf / Mech | Fallbacks | Cold | Median (P50) | P95 |
|---:|---|---|---:|---|---:|---:|---:|---:|---:|
| 1 | `gpt-5.6-terra` | Foundry (`DataZoneStandard`, South Central US) | 95.5 | 93.5 to 97.3 | 94.2 / 95.8 / 97.5 / 97.1 | 0/75 | 1,567 ms | 1,111 ms | 6,009 ms |
| 2 | `gemini-4-hydrogen` | GitHub Copilot (PR #114 build) | 94.9 | 92.8 to 96.8 | 95.2 / 94.5 / 94.3 / 96.0 | 0/75 | 17,373 ms | 13,065 ms | 19,241 ms |
| 3 | `gpt-6.1-sol` | Foundry (`DataZoneStandard`, `low` reasoning, South Central US) | 94.8 | 92.7 to 96.5 | 94.5 / 93.4 / 96.7 / 96.0 | 0/75 | 3,515 ms | 2,026 ms | 4,519 ms |
| 4 | `gemma-4-26B-A4B-it-UD-IQ3_S` | Local TensorSharp 2026.12.09 (`RTX 5080`, `16K`), 10 expert layers on CPU | 94.6 | 92.4 to 96.6 | 93.6 / 94.9 / 95.9 / 95.8 | 0/75 | 3,550 ms | 1,557 ms | 2,857 ms |
| 5 | `claude-sonnet-5.5` | GitHub Copilot (PR #114 build) | 94.5 | 91.9 to 96.8 | 94.2 / 94.4 / 94.6 / 96.0 | 0/75 | 6,817 ms | 6,461 ms | 7,783 ms |
| 6 | `gpt-6.1-terra` | Foundry (`DataZoneStandard`, South Central US) | 94.3 | 91.7 to 96.6 | 93.2 / 93.9 / 96.6 / 95.8 | 0/75 | 1,411 ms | 1,136 ms | 1,417 ms |
| 7 | `gpt-6-luna` | GitHub Copilot (PR #114 build) | 94.0 | 91.8 to 96.1 | 92.3 / 94.1 / 96.7 / 95.9 | 0/75 | 13,440 ms | 8,843 ms | 12,245 ms |
| 8 | `gemma-4-26b-a4b-it@iq3_s` | Local LM Studio 0.4.30 (`RTX 5080`, `16K`) | 93.8 | 90.7 to 96.4 | 92.0 / 94.4 / 96.1 / 95.5 | 0/75 | 1,756 ms | 724 ms | 1,308 ms |
| 9 | `gemma4:26b-a4b-iq3s` | Local Ollama 0.40.21 (`RTX 5080`, `32K`) | 93.7 | 90.6 to 96.3 | 92.0 / 94.3 / 96.0 / 95.8 | 0/75 | 1,307 ms | 1,094 ms | 3,499 ms |
| 10 | `grok-4.7` | Foundry (`DataZoneStandard`, South Central US) | 93.5 | 89.5 to 96.6 | 95.4 / 90.8 / 92.9 / 92.7 | 4/75 | 17,460 ms | 9,094 ms | 29,628 ms |
| 11 | `gpt-6-sol` | Foundry (`DataZoneStandard`, `none` reasoning, South Central US) | 93.1 | 91.3 to 94.8 | 90.7 / 93.2 / 96.7 / 96.1 | 0/75 | 1,301 ms | 1,170 ms | 2,791 ms |
| 12 | `gpt-6.2-sol` | Foundry (`DataZoneStandard`, South Central US) | 92.8 | 90.9 to 94.6 | 91.1 / 91.7 / 97.0 / 94.8 | 0/75 | 1,827 ms | 1,284 ms | 2,841 ms |
| 13 | `MAI-Thinking-1` | Foundry (`GlobalStandard`, South Central US) | 91.7 | 88.4 to 94.4 | 90.7 / 91.3 / 93.2 / 93.7 | 0/75 | 14,971 ms | 12,000 ms | 19,489 ms |
| 14 | `grok-4-1-fast-non-reasoning` | Foundry (`DataZoneStandard`, South Central US) | 90.9 | 86.3 to 94.6 | 91.4 / 90.2 / 89.0 / 94.0 | 0/75 | 3,230 ms | 2,218 ms | 5,804 ms |
| 15 | `Mistral-Large-3` | Foundry (`DataZoneStandard`, South Central US) | 89.7 | 85.4 to 93.5 | 87.5 / 87.9 / 94.9 / 93.1 | 0/75 | 3,023 ms | 1,362 ms | 2,472 ms |
| 16 | `claude-haiku-5.5` | GitHub Copilot (PR #114 build) | 88.8 | 83.2 to 93.7 | 88.5 / 87.7 / 89.1 / 92.5 | 0/75 | 6,705 ms | 6,656 ms | 9,780 ms |
| 17 | `gpt-5.4-mini` | Foundry (`DataZoneStandard`, South Central US) | 87.8 | 82.2 to 92.8 | 90.2 / 85.4 / 83.4 / 91.8 | 0/75 | 1,061 ms | 849 ms | 1,168 ms |
| 18 | `Phi-4` | Foundry (`GlobalStandard`, South Central US) | 78.2 | 72.9 to 83.2 | 73.1 / 77.5 / 85.9 / 88.0 | 0/75 | 3,229 ms | 1,721 ms | 2,837 ms |
| n/a | `Phi-4-mini-instruct` | Foundry (`GlobalStandard`, South Central US) | not measured | | | setup refused | | | |

- **`Phi-4-mini-instruct`** refuses the Responses API ("The requested operation is unsupported"), and Scribe's Chat
  Completions fallback did not pass its readiness check within 120 seconds; of four direct Chat Completions requests,
  three had their connection closed by the service after about a minute. It scored 37.8 with 25 fallbacks in October.
- **`grok-4.7`** kept the raw text for 4 of 75 requests and had a p95 near 30 seconds.
- **`gpt-6-luna`** is not deployed on the measured Microsoft Foundry resource, so it ran through GitHub Copilot, where
  its latency includes Copilot's session overhead (995 ms through Foundry in October).
- Not remeasured: `nemotron-3-nano:4b` (71.4 in October on Ollama 0.40.7), and the October CPU-only local rows.

*Earlier South Central US comparison note:* `gpt-6-astra` (`DataZoneStandard`, South Central US)
scored within 0.3 points of `gpt-5.6-terra` and `gpt-5.6-sol` across 150 samples, at a 5.53 s
median (8.52 s p95). `gpt-5.6-luna` scored within 1.4 points at a 2.59 s median.

---

## Key Findings

1. **The top of the board is a statistical tie of cloud and local models.** `gpt-5.6-terra` (95.5), `gemini-4-hydrogen`
   (94.9), `gpt-6.1-sol` (94.8), Gemma 4 26B-A4B on TensorSharp (94.6), `claude-sonnet-5.5` (94.5) and `gpt-6.1-terra`
   (94.3) all fall inside one another's intervals. `gpt-6.1-terra` kept 95% of its answers within 1.42 s, while
   `gpt-5.6-terra` had six answers of 5.7 to 7.8 s that took its p95 to 6.0 s. `gpt-6.2-sol` (92.8) is no better than
   `gpt-6-sol` (93.1).
2. **Gemma 4 26B-A4B is the best local model on every runtime, and LM Studio runs it fastest.** LM Studio 0.4.30
   answered in 724 ms typically (1.31 s p95), against 3.76 s for LM Studio 0.4.25 in October. TensorSharp 2026.12.09
   took 1.56 s with 10 of its 30 layers' experts held in system RAM, because the desktop held 4.2 GB of the card
   during the run (1.09 s in October with the whole model on the GPU). Ollama 0.40.21 took 1.09 s with the MTP draft
   head and 1.23 s without it, against 0.46 s on 0.40.7 in October: 0.40.21 runs Gemma 4 through `llama-server` with a
   `chatml` template, and the whole Gemma 4 family slowed by two to three times there.
3. **GitHub Copilot works for every model once Scribe stops borrowing the runtime's agent setup (PR #114).** With
   Scribe 0.5.21's agent, the Copilot runtime wrapped its own system prompt and tool definitions around Scribe's
   instructions: 111,000 to 176,000 input tokens a request, and with the user's own Copilot settings folder every
   model refused the session ("static system messages and tool definitions exceed this model's context budget"). The
   first December pass therefore ran with an empty settings folder, where `claude-sonnet-5.5` still refused. With PR
   #114 (no tools, Scribe's instructions in place of the runtime's) and the normal settings folder, all four models
   answered every dictation, at 1,540 to 2,190 input tokens a request. Copilot remains the slow path: 6.5 to 13.1 s
   typically, against about 1.1 s through Microsoft Foundry. On this PC the installed Copilot command-line tool
   (1.0.124) speaks a newer SDK protocol (4) than any published .NET SDK (3), so every Copilot row used the runtime
   GitHub.Copilot.SDK 1.0.34 bundles (1.0.112).
4. **Reasoning models still pay a latency tax without improving dictation cleanup.** Scribe negotiates the lowest
   reasoning effort a deployment accepts (`none` for the Terra and `gpt-6-sol` deployments, `low` for `gpt-6.1-sol`);
   `gpt-6.1-sol` scored with `gpt-6.1-terra` at nearly twice the median, and `MAI-Thinking-1` (91.7) and `grok-4.7`
   (93.5) took 9 to 12 s typically.
5. **Mentioned vocabulary keeps cloud requests small.** Microsoft Foundry requests averaged about 1,500 input tokens,
   about 1,100 of them served from its prompt cache (none for `gpt-6.2-sol` and `Mistral-Large-3`), with `store=false`
   on every request.

---

## Speech Recognition: Parakeet Ultra Replaces v3 (January 2027)

Measured on January 1, 2027 with sherpa-onnx 2.0.4 on the CPU (AMD Ryzen 9 9900X), through the production
`TranscriptionService`, on recorded speech. Evidence, with a 95% interval for every difference:
[speech-models-2027-01-01.json](benchmarks/speech-models-2027-01-01.json).

Word error rate, lower is better:

| Clips | v3, as shipped | v3, re-exported | **Ultra** | Redux (int4) | Unified (English) |
|---|---:|---:|---:|---:|---:|
| English, 5 sets (1,400) | 7.9% | 6.7% | **6.3%** | 7.2% | 6.3% |
| 11 other languages (1,250) | 10.8% | 8.4% | **7.5%** | 9.6% | n/a |
| Other voices in the room (400) | 41.5% | 17.4% | **11.1%** | 14.1% | 16.1% |
| Very quiet speech (200) | 5.7% | 3.7% | **3.5%** | 4.8% | 3.9% |
| Decode, clips under 7 s | 145 ms | not timed | **107 ms** | 165 ms | not timed |
| Memory once loaded | 729 MB | not measured | 730 MB | **433 MB** | not measured |
| Size on disk | 671 MB | 671 MB | 672 MB | **388 MB** | 663 MB |

- **[Parakeet Ultra](https://huggingface.co/moondream/parakeet-ultra) is the default.** No other 25-language model beat it on
  any of the 19 sets (Redux tied on Czech); it punctuates, capitalizes and writes numbers closer to the reference, and decodes
  about a quarter faster than v3.
- **Most of the gap to v3 was the file, not the model.** The int8 export Scribe shipped loses accuracy that the
  sherpa-onnx project's December 25 re-export keeps. Ultra still beats the re-export on every set.
- **v3 could return nothing at all.** With six other voices at 5 to 10 dB below the speaker, v3 gave an empty transcript
  for some dictations it had clear audio for. Ultra did so for 3 clips of 3,250, v3 for 40.
- **[Parakeet Redux](https://huggingface.co/moondream/parakeet-redux) is not offered.** Its 178 MB and its speed need
  Moondream's own runtime, whose kernels are proprietary and may not be redistributed. In ONNX Runtime it is 388 MB, no
  faster than v3, slower than Ultra and less accurate than Ultra. It would suit a PC short of memory.
- **Speech stays on the CPU.** On an RTX 5080 the CUDA build took about 1.1 s for any clip against 0.1 to 0.2 s on the
  CPU, almost all of it in convolutions. With those at zero the rest of the encoder still takes about 110 ms for 8 s of
  audio, against 183 ms on the CPU, and it needs about 5 GB more on disk.

## Speech Recognition Leaderboard: Every Local Model (December 2026)

Measured on December 9, 2026 with sherpa-onnx 2.0.3 on the CPU (AMD Ryzen 9 9900X, automatic thread count),
through the production `TranscriptionService` (`tools/Scribe.AsrCheck --model <id> --fixtures <dir>`).
Evidence: [speech-models-2026-12-09.json](benchmarks/speech-models-2026-12-09.json).

Two clip sets:

- **Synthetic:** the 14 committed clips in `tests/fixtures/speech/` (Windows text-to-speech voices,
  1.9 s to 23.3 s, 172 scored words). Four of them are dictionary clips (`Azure DevOps`, `Kubernetes`,
  `Scribe`, `GitHub Copilot`) that the raw recognizer is expected to get wrong and the dictionary fixes.
- **Recorded:** the 3 LibriSpeech recordings that ship in sherpa-onnx's Moonshine archive (4.8 s to
  16.7 s, 77 words). This is real human speech, but only three clips.

Word error rate (WER) is counted after lowercasing and removing punctuation, so a spelling variant
(`dishonored` for `dishonoured`) counts as an error. `numbers-time` is left out because number
formatting is not a contract. With so few words, one word is 0.6 points on the synthetic set and
1.3 on the recorded one, so differences under about 2 points are noise.

A GPU cleanup benchmark was running on the same machine at the time. To keep the comparison fair, the
seven models were cycled three times in turn, and each clip's median decode is reported. Absolute times
run about 25% above October's quiet-machine numbers (Parakeet v3's 4 s clip: 152 ms against 121 ms), but
the ranking holds.

| Model | Offered | Synthetic WER | Exact (of 13) | Recorded WER | P50 decode | 23.3 s clip | Mean RTF | Load | Download |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| **Parakeet TDT 0.6B v3** (default until January 2027) | No, 25 European languages | **2.3%** | **10** | 2.6% | 152 ms | **638 ms** | 0.04 | 2.0 s | 670 MB |
| **Parakeet Unified 0.6B** | Yes, English, ships with the app | **2.3%** | **10** | **1.3%** | 158 ms | 665 ms | 0.04 | 2.1 s | 663 MB |
| **Moonshine v2 Base** | Yes, English | 2.9% | 9 | 3.9% | 90 ms | 737 ms | **0.02** | 0.7 s | **111 MB** |
| Moonshine v1 Base | Retired (kept for existing users) | 2.9% | 9 | 3.9% | 116 ms | 656 ms | 0.03 | 1.2 s | 251 MB |
| **Qwen3-ASR 0.6B** | Yes, 30 languages | 2.9% | **10** | 3.9% | 624 ms | 3,756 ms | 0.16 | 3.6 s | 879 MB |
| Moonshine v1 Tiny | Retired (kept for existing users) | 3.4% | 9 | 3.9% | 86 ms | **450 ms** | **0.02** | 0.9 s | 108 MB |
| **Moonshine v2 Tiny** | Yes, English | 6.3% | 9 | 3.9% | **56 ms** | 544 ms | **0.01** | **0.5 s** | **30 MB** |

P50 decode is the median across the 14 synthetic clips. RTF is decode time over audio length, so lower
is faster: 0.04 is about 25x realtime. Load is the median cold model load. Every model also decodes
every length from 5 s to 90 s and every noise and reverb case in `AsrCheck --long-audio` and
`--degraded`, with no collapse.

### What the December run changed

- **Parakeet v3 stays the default.** It ties for the best English accuracy, has the fastest long-clip
  decode of the accurate models, and is the only local model that covers 25 European languages.
- **Parakeet Unified is the most accurate English model on real speech.** Its one error on the
  recorded clips is the spelling `dishonored`. It also writes "three thirty" as `3:30`, where Parakeet v3
  writes `330`. It decodes at the same speed. For English-only dictation it is the better choice, as its
  picker text already says.
- **Moonshine v2 Base replaces v1 Base with no accuracy cost.** It makes the same errors on both clip
  sets, decodes short clips about 22% faster (90 ms against 116 ms), loads in about 60% of the time, and
  is under half the download. Its 23 s decode is about 12% slower (737 ms against 656 ms).
- **Moonshine v2 Tiny is the fastest model and the most likely to mishear.** On the synthetic clips it
  garbled one ordinary sentence ("whatever I say" became "watch Everice A"), where v1 Tiny made one slip.
  On the recorded speech it ties v1 Tiny. It decodes about 1.5 times as fast as v1 Tiny and is under a
  third of the download. Its picker text now says it is the most likely to mishear a word.
- **Qwen3-ASR is accurate on English but four to five times slower than Parakeet.** It is the only
  local model that handles Chinese, Cantonese, Japanese and Arabic, where Parakeet types nothing or
  nonsense. On German, Spanish, French and Russian, Parakeet is as accurate and much faster. It spells
  out numbers ("three thirty", "forty two").
- **Every model misses the dictionary terms the same way** (`Azure Devos`, `Cuba Ernets`, `Gethub`).
  Only Qwen3-ASR heard `GitHub` correctly. Vocabulary still depends on the dictionary, not on the choice
  of model.

### Cloud: `MAI-Transcribe-2` (October 23, 2026, not remeasured)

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
  --cloud-models "gpt-5.6-terra,gpt-6.1-terra,gpt-6.1-sol,gpt-6.2-sol,gpt-6-sol,gpt-5.4-mini,Mistral-Large-3,grok-4-1-fast-non-reasoning,grok-4.7,MAI-Thinking-1,Phi-4" `
  --cases-from docs/benchmarks/gpt6-astra-2026-09-04.json `
  --glossary-libraries default --vocabulary mentioned --admitted --clean-timeout 0 `
  --out runs/cloud-foundry

# GitHub Copilot models go in the local roster with a copilot: prefix. If the installed Copilot command-line tool
# speaks a newer protocol than the SDK, point GITHUB_COPILOT_CLI_PATH at a runtime the SDK accepts. Build from PR #114
# or later: Scribe 0.5.21's Copilot agent only works with an empty COPILOT_HOME, and never for claude-sonnet-5.5.
dotnet run -c Release --project tools/Scribe.Evals -- --benchmark --no-cloud --runs 3 --no-judge --no-wav `
  --local-models "copilot:gemini-4-hydrogen,copilot:gpt-6-luna,copilot:claude-haiku-5.5,copilot:claude-sonnet-5.5" `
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
