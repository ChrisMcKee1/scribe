# Scribe 0.6.1

Scribe 0.6.1 changes the speech model that comes with the app to one that makes fewer mistakes and is faster, starts quicker, and updates the libraries underneath. Existing settings, dictionary, word packs, snippets and history carry over. The database schema remains at `user_version` 7.

## Speech recognition

- **Parakeet Ultra is the new default speech model.** It is Moondream's further-trained version of NVIDIA's Parakeet v3, for the same 25 languages and about the same size on disk. On recorded speech it made fewer errors than the v3 file Scribe shipped in every one of 19 test sets: 6.3% of words against 7.9% in English, 7.5% against 10.8% across 11 other languages, and 11.1% against 41.5% with other people talking in the background. Punctuation, capitals and numbers are closer to what was said, and a short dictation is transcribed in about 0.11 s instead of 0.15 s on the PC it was measured on.
- **You are moved to it automatically.** If you use Parakeet v3, this update replaces it, and v3 can no longer be selected. Any other speech model you chose stays as it is.
- **Fewer empty dictations.** With other voices in the room, v3 sometimes returned nothing at all for clear speech. In 3,250 test clips that happened 40 times with v3 and 3 times with Parakeet Ultra.
- The two differences listed for 0.6.0 (a voice on only the right channel of a 48 kHz stereo device, and a word lost in a two-minute dictation) no longer appear with the new default model.
- **English only** still uses Parakeet Unified. Settings no longer calls it the most accurate model for English, because Parakeet Ultra now matches it on clear speech and does better with other voices in the room.
- The comparison, including Parakeet Redux and running on a graphics card, is in `docs/model-leaderboard.md`. Speech still runs on the processor, which was faster.

## Speed

- **Scribe starts faster.** The database and the log tracing are ready sooner, and the Store version skips an update step it never needed.
- **AI cleanup after a short pause.** A connection to an AI service is kept for 5 minutes instead of 1, which saves about 0.3 s on a dictation one to two minutes after the last one.
- **Settings.** The Usage page counts faster, History and Diagnostics load when you open them, and a hidden busy indicator no longer keeps the window working.

## Under the hood

- NAudio 3.4, the .NET 11 libraries (Scribe still runs on .NET 10), and newer OpenAI, Agent Framework and OllamaSharp packages. If Ollama reports an error partway through an answer, the dictation is typed as heard.
- 21 performance flags and the unused code behind them are gone, and 11 more became the only way Scribe works. A `SCRIBE_PERF_FLAGS` value that still names one does nothing.

## Good to know

- This update is a larger download than usual, because the speech model file changes.

