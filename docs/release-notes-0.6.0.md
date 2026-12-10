# Scribe 0.6.0

Scribe 0.6.0 moves speech recognition to a new major version of its engine, adds a quick English-only choice and a speech model for languages Parakeet does not cover, applies a new speech model without a restart, fixes AI cleanup through GitHub Copilot, and starts a first Foundry Local setup on large NVIDIA cards with a better model. Existing settings, dictionary, word packs, snippets and history carry over. The database schema remains at `user_version` 7.

## Speech recognition

- **New engine.** Speech recognition now runs on sherpa-onnx 2.0.3 (from 1.13.8), still on the ONNX Runtime 1.30.0 that Foundry Local brings. On the December benchmark Parakeet v3 made the same errors as before (2.3% of words on synthetic clips, 2.6% on recorded speech). Two known differences: a 48 kHz stereo device whose right channel carries a different voice can come back empty (a knife edge of this engine with ONNX Runtime 1.30.0), and a two-minute dictation can lose a word at one chunk seam.
- **Languages you dictate in.** The Dictation page's Speech model card asks which languages you dictate in. **Several languages (recommended)** keeps Parakeet v3, which understands English and about 24 other European languages on its own. **English only** switches to Parakeet Unified, the most accurate model for English: on the benchmark's recorded speech it made 1 error in 77 words against Parakeet v3's 2, tied it on the synthetic clips, and writes times such as 3:30. It ships with Scribe, so there is nothing to download. Find a setting reaches it by "english", "language" or "multilingual".
- **No restart.** A speech model chosen in Settings is used from your next dictation after you save. Processor threads still take effect after a restart.
- **Qwen3-ASR 0.6B**, an optional download of about 880 MB, for languages Parakeet does not cover: Chinese, Japanese, Korean, Arabic and others, 30 in all, found automatically. It is about five times slower than Parakeet, so choose it only for those languages.
- **Moonshine v2** replaces Moonshine v1 as the small English choices (Base and Tiny): smaller downloads and faster decoding. A saved Moonshine v1 choice keeps working and is listed as an older version.
- The speech model leaderboard (`docs/model-leaderboard.md`) ranks every local model on this engine.

## AI cleanup

- **GitHub Copilot works again with a normal Copilot setup.** Every cleanup request carried the Copilot command-line tool's whole coding-agent prompt and tool list, 111,000 to 176,000 input tokens, and models refused it ("static system messages and tool definitions exceed this model's context budget"). Scribe now sends its cleanup instructions in place of that prompt and offers no tools, so a request carries about 2,000 tokens, and all four Copilot models measured answered every dictation, Claude Sonnet 5.5 included. `PRIVACY.md` says what a Copilot request carries. Scribe still cannot use Copilot CLI 1.0.124 or later, which speaks a newer protocol than any published Copilot SDK.
- **Foundry Local on 12 GB+ NVIDIA RTX cards.** A first setup on such a card now starts from Qwen3.5 9B (a 7 GB download), which scored 86.9 against Qwen2.5 7B's 81.3 in the December benchmark, in about 1 s per dictation. Cards with 8 to 11 GB keep Qwen2.5 7B. A model you already chose never changes.
- The cleanup leaderboards (`docs/model-leaderboard.md`, `docs/local-model-benchmark.md`) were rerun in December across Microsoft Foundry, GitHub Copilot, Ollama, LM Studio, TensorSharp and Foundry Local, and graded in one blind pool.

## Validation

- Built warning-free; the unit tests pass on x64 and on the Windows on Arm runner, as do the speech scenario suite's quick checks.
- The English-only switch and the live model change were checked in a running build on a scratch data folder: saving English only released Parakeet v3 and loaded Parakeet Unified about 2 seconds later.
- The Copilot change was checked against the real Copilot runtime (1.0.85 and 1.0.112) with the user's own Copilot settings.
- Not checked before release: downloading Qwen3-ASR through Settings, and Qwen3.5 9B's first setup on a 12 GB card other than the RTX 5080 it was measured on.
