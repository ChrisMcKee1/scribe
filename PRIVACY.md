# Scribe AI Privacy Policy

**Effective date:** November 1, 2026
**Publisher:** Chris McKee

This Privacy Policy applies to Scribe AI, also known as Scribe, a Windows voice
dictation application.

## Summary

Scribe is designed to perform voice capture and transcription on your Windows
device. Scribe does not require a Scribe account, does not contain advertising,
and does not sell personal information.

The publisher does not operate a service that receives your microphone audio or
dictation history. Scribe does, however, access and store personal information
locally to provide its features. If you choose an online AI provider, certain
text described below is sent to the provider you configure. AI cleanup never sends
audio. Separately, selecting MAI-Transcribe-2 cloud speech sends recorded audio and
vocabulary phrases to your configured Microsoft Foundry resource, as described below.

## Information Scribe accesses and stores

### Microphone audio

Scribe accesses the microphone you select when you start a dictation. Audio is
processed locally to detect speech. A local speech model creates the transcript on
your PC by default; the optional cloud speech model sends audio for transcription.

By default, captured audio is held in memory and discarded after processing. If
you enable audio history, Scribe stores recorded audio locally with the
corresponding history entry for up to seven days, and keeps no more than 250 MB
of recordings in total, removing the oldest first once that limit is reached.
Deleting the entry or clearing your history removes its recording sooner. When a
recording is removed, the entry's text stays, as described under Dictation
history.

Scribe never transmits microphone audio off your device unless you explicitly select the optional `MAI-Transcribe-2` cloud speech model in a direct install (or select it after enabling `MaiTranscribeSpeech` in a Store install), in which case each dictation's recorded audio and up to 500 vocabulary phrases from your dictionary and AI-permitted word packs are sent to your configured Microsoft Foundry resource. AI cleanup never sends audio. Turning AI cleanup off does not turn cloud speech off. Select a local speech model to stop cloud speech requests. Microsoft's service terms and retention policy apply to cloud speech; the `store=false` and prompt-cache choices for AI cleanup do not control speech requests.

Word pack AI permission is checked again immediately before each cloud speech send, including a retry.
A refused hand-off uses local Parakeet instead. Scribe does not follow cloud speech redirects. Sign-in,
requests and response reading share one 25-second deadline; an unsupported transcription response
falls back to local recognition rather than becoming an empty dictation.

### Reporting an AI result

If AI cleanup or a rewrite produces something inappropriate, you can report it
from the History page or from Settings, About. Scribe composes the report and
opens your email app with it, or copies it to your clipboard. Scribe does not
send anything itself, and nothing leaves your device unless you send it.

The report contains the AI result, the model and provider that produced it, your
Scribe version, and the time. It does not include your audio, any other
dictation, or what you originally said, unless you choose to add that yourself
before sending. You can read the whole report before deciding.

Rating a result useful or not useful is stored only on this PC. Those ratings are
never transmitted, and they are separate from Microsoft Store ratings and
reviews, which are handled entirely by the Store.

### Dictation history and usage information

Scribe stores completed transcripts locally so that you can review and recover
recent dictations, view usage information, and receive local dictionary
suggestions. A history entry may include:

- The transcript or final processed text
- The date and time of the dictation
- The name of the application that had focus
- Audio and processing durations
- The speech or AI model used
- Recorded audio, only when audio history is enabled

Transcript history remains on the device for the history retention period you
choose in Settings (90 days unless you change it; 0 keeps history until you
delete it), and you can delete individual entries or clear the history at any
time. If Scribe starts without your saved settings, because they could not be
read or were lost when a damaged database was repaired, it deletes no transcript
history for as long as it runs without them, which after such a repair lasts
until you review and save your settings.

### Dictionary, snippets, profiles, and settings

Scribe locally stores information that you provide, including dictionary terms,
replacement text, snippet templates, per-application profiles, writing-style
instructions, shortcut choices, provider configuration, and other preferences.
Imported dictionaries and word packs are also stored locally.

Windows' optional app-aware formatting is off by default. Its format and typing preferences are
ordinary saved settings, matched by the same application process name the existing profiles use.
It does not inspect website addresses, window titles, field contents, password fields or IME state,
and it does not add application names or other target details to AI cleanup requests. Turning it on
does not turn AI cleanup on or make another AI rewrite. Literal Markdown source is still plain text
delivery, not HTML or RTF; it keeps source already produced by the pipeline, without repairing any
changes an earlier cleanup made. Markdown with formatting pastes that same text and adds an HTML
rendering of it to the clipboard item Scribe places for the paste. The rendering is made on this PC,
holds nothing the text does not, carries the same marks that keep Scribe's clipboard writes out of
clipboard history and cloud sync, and is removed when Scribe puts your clipboard back. No RTF is made.

Use plain text once is an in-memory Windows preference, visibly armed for at most 60 seconds and
taken only by the next accepted recording. Refused shortcuts do not take it. Cancellation, expiry
and shutdown clear it. It is not saved and does not bypass recognition, AI cleanup, the dictionary
or snippets. Final text is kept for recovery before insertion; history keeps it only after successful
insertion. Only the target receives the optional space after a dictation.

### Cleanup failure samples

When optional AI cleanup fails, Scribe may retain a shortened sample of the
unprocessed transcript, together with failure details, to help diagnose and
improve the local cleanup configuration. These samples are stored locally and
are deleted automatically after seven days, whether or not later cleanups
succeed. You can also clear them from the application.

### Clipboard, keyboard and mouse access

Scribe listens for the dictation shortcut or key combination you configure. It uses
those key events only to start and stop dictation and does not record the text
you type.

If one of your shortcuts uses a mouse button (the middle, Back or Forward button),
Scribe also watches the mouse through a Windows mouse hook, while such a shortcut
is set and, after you remove one, until it sees a button you were holding let go.
With keys only, Scribe does not watch the mouse. While it does, Windows passes
every mouse event through Scribe, pointer movement included. Scribe acts on the
middle, Back and Forward buttons alone, passes everything else on at once without
reading it, and records no pointer movement and no other clicks. Its logs say
whether each shortcut uses a key or a mouse button, and when the mouse hook is
added, removed or found gone.

If clipboard-paste injection is selected or used as a fallback, Scribe may
temporarily read the existing text clipboard so it can restore that content
after pasting the dictation. When app-aware formatting pastes Markdown into an
app Scribe recognizes, Scribe also reads whatever else is on the clipboard, such
as a screenshot, formatted text or copied files, keeps it in memory only for the
paste, and puts it back; when something on it cannot be put back exactly, Scribe
leaves the clipboard alone and types the text instead. Scribe does not retain or
transmit the previous clipboard content. Scribe restores your previous clipboard text only when it can
confirm the clipboard still holds what Scribe placed there, so anything you copy
during a dictation is kept. Scribe's own clipboard item carries a small random
marker so Scribe can recognize it; the marker contains no data.

Clipboard writes that Scribe performs itself are marked so Windows excludes them
from clipboard history (Win+V) and from cross-device cloud clipboard sync.

### Diagnostic information

The native macOS app also keeps shape-only daily logs in
`~/Library/Application Support/Scribe/Logs`. Its queued writer redacts device and
profile names and paths, and excludes legacy unshaped events entirely. Files are
kept for seven days with soft limits of 16 MB per day and 64 MB total. A day at its
limit takes no more entries; old files are removed on the first event of a new
day and before export, never the active day's file. A write failure cannot stop
dictation. Save diagnostics on Diagnostics or About creates a zip containing
only these redacted logs and a system-shape report, never the database, saved
settings, recordings or Apple's unified logs. Review the archive before sharing.
The Windows-specific historical redaction and retention details below do not
describe the macOS log files.

Scribe writes diagnostic logs locally. Logs may include application lifecycle
events, the selected audio device, the name of the focused application,
performance measurements, model and provider configuration identifiers, and
error details. Scribe does not write microphone audio, transcripts, dictionary
entries, snippet contents, custom word pack names, custom prompts, API
keys, or service-principal secrets to its diagnostic log files. Configured
endpoint addresses, and Azure deployment, account and subscription names, are
recorded only as configured or unset, never as the value itself. When something
fails in the Scribe app itself (Settings, the tray, quick add and the dictation
pipeline) or in the parts of Scribe that talk to AI providers or handle what they
return, the log records the failure by its kind only: the type of error, status
and error codes, and, for a failure that points to a defect in Scribe, the places
in Scribe's code where it happened. It never records the error's message, which
can quote an endpoint, an account or resource name, or text from a report you
chose to send. The one exception is Foundry Local's own diagnostic messages, which
are kept, with your user profile folder replaced by a placeholder, because they
are needed to diagnose on-device hardware problems. In parts of Scribe that never
talk to a provider, such as audio capture and local storage, the message of a
local error can still appear in the log.

Earlier versions of Scribe wrote some of this information into their logs in a
small number of known formats: the recognized text of each dictation (versions
0.3.11 to 0.4.2), the host name or address of a custom AI cleanup endpoint
(0.1.7 to 0.4.2), Azure deployment, account and subscription names (0.1.0 to
0.4.2), invalid dictionary entries and snippet phrases, dictionary library names
and paths, and per-app profile names (0.1.0 to 0.4.2), failure text returned by
AI providers (0.1.0 to 0.4.2), the error text attached to Settings warnings about
Azure sign-in, subscriptions, deployments, Azure CLI and credential checks (0.2.4
to 0.4.2), and the text of an AI output report when no mail app could open it,
which can include dictation you chose to include in the report (0.3.14 to
0.4.2). Current versions replace those values with a
placeholder wherever they appear in a known format: in log files kept from
earlier days, which Scribe rewrites once, at startup and after midnight, never
while Scribe may still be adding to a file; and in the copies of the logs that
Save diagnostics puts in its zip. A small file named `redaction-ledger.txt` in the
log folder records which log files were already checked, by name, size and time
only. Values written in any other format are not changed.

Diagnostic logs are kept for seven days and then deleted automatically. The log
folder also has soft size budgets of about 16 MB per day and 64 MB in total:
once a day's file passes its budget only warnings and errors are added to it for
the rest of that day, and the oldest days are removed when Scribe starts and at
midnight, so the folder can briefly exceed the total until the next sweep. You
can delete the logs yourself at any time from the folder shown in Settings,
under About.

Settings, under About, includes "Save diagnostics", which writes the kept log
files and a summary of your PC into a single zip file at a location you choose.
That file is intended to be attached to a bug report. It never includes
`scribe.db`, which holds your dictation history and saved credentials. The zip
contains a `report.txt` describing exactly what is inside, so you can read it
before sharing it with anyone. The logs in the zip have the values described
above replaced, and `report.txt` lists the recognized formats, the versions that
wrote them, and how many values of each kind were replaced.

Advanced users may configure an OpenTelemetry endpoint through the
`OTEL_EXPORTER_OTLP_ENDPOINT` environment variable. When configured, Scribe
sends performance traces, which may include the focused application name,
timings, character counts, and error information, to that user-selected
endpoint.

## Optional AI features and data transmission

AI features are optional. The default Foundry Local provider runs on the device,
so the text it cleans, its instructions and your vocabulary stay on the device.

Foundry Local's own runtime collects telemetry for Microsoft, which it turns on
by default. Scribe turns off Foundry Local's non-essential telemetry, so it sends
Microsoft no events about model use, model downloads, the model catalog, your
hardware or sessions. Foundry Local still sends Microsoft one startup event,
which no setting turns off, the first time Scribe starts its runtime in a
session: when you set Foundry Local up, load a model, or use it for cleanup. That
event carries Scribe's name, version and program file name, Foundry Local's
version, the Windows version and build, the processor architecture, the number
of processors, the amount of memory, whether Scribe runs in a virtual machine,
container or emulator, the PC's maker and model as Windows records them, an
identifier that changes every session, and an identifier that Foundry Local's
telemetry component takes from the PC's first network adapter. Microsoft also
receives ordinary network information such as your IP address. The event
carries no dictation, cleanup instructions, vocabulary, model output or audio.
Foundry Local keeps events it has not sent yet in
`%LOCALAPPDATA%\Microsoft\DeveloperTools\.onnxruntime`, a folder other apps that
use Foundry Local or ONNX Runtime can share, so Scribe does not remove it.
Earlier versions of Scribe left Foundry Local's non-essential telemetry on, which
also sends events about which models ran on which hardware, with token counts and
timings, model downloads and catalog requests, with a hashed form of an
identifier Foundry Local keeps in the Windows registry under
`HKEY_CURRENT_USER\Software\Microsoft\DeveloperTools\.onnxruntime`.

The native macOS app requires Foundry Local's reported cleanup address to be
HTTP or HTTPS on literal loopback or `localhost`, without embedded credentials,
query or fragment. It sends no text to an address outside that boundary.
Its Foundry Local transport bypasses proxies, refuses redirects, and keeps no
cookies or response cache. A rejected address makes cleanup unavailable rather
than changing where the text goes.

A model on this PC, Foundry Local or Ollama or LM Studio at its own address, can
also receive your whole vocabulary. With "Send your whole vocabulary when it
fits" on for that app, each cleanup request carries all of the vocabulary
described below, not just the entries the dictation appears to mention, when it
fits in the model's context with the dictation; when it does not, the entries
the dictation appears to mention go first, then as many others as fit. Every
request to a model on this PC is also kept to what the model's context holds,
the dictation first. None of this leaves this PC.

If you turn on AI cleanup with Microsoft Foundry, another AI service that works
like the OpenAI API, or GitHub Copilot, every cleanup request sends that
provider:

- The text Scribe recognized for the dictation, before your dictionary and
  snippets are applied to it. A long dictation can be sent in several parts,
  each with everything listed below.
- Scribe's cleanup instructions, including your writing style or, when a
  per-application profile matches the focused application, that profile's
  writing style. The name of the application is not sent.
- Your vocabulary: the enabled entries of your dictionary and of the word
  packs you let AI cleanup use that the dictation appears to mention, each as
  its written form and, where that differs, its spoken form. Scribe looks for
  each entry's spoken and written words in what it recognized, including words
  it heard slightly differently, so an entry the dictation does not mention is
  not sent with it. This does not depend on whether "Apply your dictionary and
  snippets" is turned on, since that setting only decides whether the dictionary
  is applied on this PC. An
  entry whose written form spans more than one line or runs past 100
  characters, such as a signature or an address, is not vocabulary: the
  dictionary still applies it on this PC, but it is not sent. Your own entries
  come first, and the list holds up to 5,000 terms and 24,000 characters (80
  terms when AI cleanup uses the short instructions), with each spoken form put on one
  line and shortened to 100 characters. Versions before 0.5.2 sent every entry
  with every request, whether or not the dictation mentioned it.

Each time AI cleanup connects to such a provider, for example when Scribe starts
with AI cleanup on, when you turn AI cleanup on, or when you save a different
provider or model, Scribe first sends a short test request containing the word
"ok" and the cleanup instructions, with none of your vocabulary. If a Microsoft
Foundry deployment does not accept that request's format, Scribe sends the same
test once more in the other format it supports.
For Ollama at its default local address, a test that uses its whole answer
allowance without returning usable text is followed by one larger test of a
fixed, synthetic rewrite. It contains no dictation or vocabulary. Both tests
carry the cleanup instructions and the writing style being checked. Scribe
keeps the extra answer allowance in memory only for that configuration.

When AI cleanup uses a server on this PC, such as Ollama or LM Studio at a
`localhost` address, starting a dictation also sends that server the cleanup
instructions with no dictated text, unless it answered in the last 30 seconds
and still holds the model at the size AI cleanup uses.
It carries none of your vocabulary, unless "Send your whole vocabulary when it
fits" is on for that app, when it also carries as much of your vocabulary as
fits. Preparation carries only a starting part of the vocabulary, at most
4,096 estimated vocabulary tokens; the actual dictation keeps its full selected
vocabulary in the original format. UnboundedLocalPreparation restores the
previous preparation budget for comparison. With the optional experimental
CompactLocalGlossary performance flag, repeated written spellings can share a
line with all their selected spoken forms instead. These choices change no
saved context, retention choice, dictionary entry or word pack.
A server like this unloads a model it has not used for a
while, and this request readies it while you speak. It
can also be sent before cleanup if the model was freed after the recording's
readying request, with the same instructions and vocabulary rules. It goes only
to that server on this PC, never to a service elsewhere. When AI
cleanup runs on Ollama or LM Studio at its own address on this PC (choosing it
under "On this PC" saves that address), Scribe also asks that app, including as
each dictation starts, which models it has, which it holds in memory and how
much each reads at once, and asks it to free a model's memory when
AI cleanup stops using the model or you shorten the time Scribe keeps models,
when you choose Free memory, and when you pause dictation. Each cleanup request
also asks the app to free the model after the time you set without a dictation.
In the Windows app, Never instead asks Ollama to keep its model loaded
indefinitely with each new request; LM Studio keeps its own policy with Never.
Another app or a restart of Ollama can still free the model.
With a context size chosen for LM Studio, Scribe asks LM Studio to load the
model at that size with a request holding the word "ok", which it asks LM Studio
not to keep, and frees that copy itself after the time you set without a
dictation, and when Scribe closes, unless that time is Never. Test connection
loads the model that way too, to check that size, and Scribe frees a copy it
loaded only for a test, or for settings you have since changed, once it is not
needed, whatever that time. These requests go
only to that app on this PC and carry nothing you said, only an API key you
saved for that address, if any: the one saved now, as cleanup requests carry, or,
to free a copy Scribe loaded with a key you have since replaced, that earlier key.
With TensorSharp at its own address on this PC, Scribe asks which models and
hardware options it has, which model is loaded and how much it reads at once, and,
when nothing is loaded or a hardware option is chosen in TensorSharp settings,
asks TensorSharp to load the model on that hardware; TensorSharp keeps its hosted
model in memory while its server runs.

On macOS, with a context size chosen for Ollama, each native cleanup or readying
request first asks the configured local address for that model's context limit.
This metadata request carries only the model name and any key saved for that
address, not dictated text, instructions or vocabulary. Scribe caps the chosen
size at that limit and refuses to send the text if the full request does not fit,
or if Ollama does not report a limit.
After the answer, Scribe reads Ollama's loaded-model list at that same address
with no request body, only that address's saved key if any. A smaller reported
context caps later requests by that provider. An answer whose request did not
fit the observed context, or whose loaded size cannot be confirmed, is refused
and Scribe keeps the recognized text. This check cannot prevent a first request
from meeting a previously unknown runtime cap, nor exclude changes another app
makes to the shared model while the requests run.

On macOS, LM Studio's own-size mode checks the actual loaded context before
sending user content, just as a chosen size does. If no copy is held, Scribe
first sends only a fixed one-token "ok" request with fixed instructions to load
it, then reads the loaded size again. That request carries no dictated text,
vocabulary or user instructions. An unknown, unreadable or insufficient size
refuses the actual completion. An omitted output ceiling becomes an enforced
4,096-token limit so the reserved output is bounded on the wire too. This
cannot exclude another app changing the shared copy between the read and send.

On macOS, Ollama at its own size keeps Chat Completions. Scribe checks that the
full request fits the smaller of the reported loaded size and a conservative
4,096-token default before sending user content. If nothing is held, only the
fixed one-token readying request loads it before a fresh size reading. A larger
copy another app loaded does not enlarge this budget. Actual requests carry an
output ceiling and their answers are checked against a fresh loaded-size read;
unknown or insufficient context refuses the answer and keeps recognized text.
Ollama's own default can be below the assumed size, and another app can replace
the copy between reads. The after-answer check cannot retract already sent text.

AI cleanup never sends audio, your snippet templates, your dictation history, or
the name of the focused application.

If you request AI dictionary suggestions while AI cleanup runs anywhere but on
this PC, Scribe first asks, naming where the request goes, then sends its
standard suggestion request and up to 6,000 characters of your most recent
dictations as they were inserted, which can include text your dictionary and
snippets added. It sends them only to the provider it named: if where AI cleanup
runs changes before the request goes out, nothing is sent. It does not send
your dictionary itself or your writing style. When you also choose a context
size and turn on "Send your whole vocabulary when it fits", AI cleanup fits your
whole vocabulary into that context size with each cleanup request, and
requesting AI dictionary suggestions sends your dictionary, the word packs you
let AI cleanup use, and as much of your dictation history as fits in that
context window. The native macOS app sends the same standard suggestion
request from your saved dictation history and asks first unless AI cleanup
runs in Foundry Local on the Mac; it has no full-context suggestion request.
If you request an AI usage insight,
Scribe sends aggregate usage totals and the labels of recurring terms your
dictionary covers, leaving out any label whose replacement text spans more than
one line or is longer than 100 characters. It sends no transcripts, audio,
focused application names, or dictation timestamps.

The remote provider processes this information under the account, terms, data
retention settings, and privacy policy associated with that provider. Depending
on your configuration, the provider may be Microsoft, GitHub, or whoever runs the
other AI service you set up. The publisher of Scribe does not receive this
information. For Microsoft Foundry, Scribe asks the service not to store its
responses, but Microsoft's abuse monitoring can still keep a sample of prompts
and responses it flags for review, as Microsoft's data privacy documentation for
Foundry models describes. For another AI service you set up to use the
Responses API, Scribe asks it not to store responses too; with Chat Completions,
Scribe never asks it to store anything. What that service keeps otherwise
follows its own policy.

Asking Microsoft Foundry not to store responses does not turn off its separate
prompt cache. With "Let Microsoft Foundry cache what Scribe sends" on, which is
the default, Microsoft may keep temporary processing data derived from cleanup
requests, including the dictation, the cleanup instructions and your
vocabulary, so that it can reuse it for later requests. How long depends on the
model and deployment: Microsoft documents that newer models keep a cached
prefix for at least 30 minutes and possibly longer, and that some models keep
cached data for up to 24 hours. Microsoft states that prompt caches are not
shared between Azure subscriptions. Scribe cannot clear what the cache already
holds. When you turn the setting off, Scribe asks Microsoft Foundry not to use
its prompt cache for new cleanup requests: every Microsoft Foundry request
Scribe makes, the connection test included, asks for the documented mode that
does not use prompt caching. Microsoft documents that mode for GPT-5.6 and later
models on Standard deployments, and states that earlier models and provisioned
(PTU-M) deployments don't support it, so they can't turn caching off, as its
[prompt caching documentation](https://learn.microsoft.com/azure/foundry/openai/how-to/prompt-caching)
describes. When a deployment refuses the option, AI cleanup does not run and
Scribe types what it heard, and Scribe does not send the request again without
the option. Microsoft's other retention, including abuse monitoring, applies
either way.
Another AI service and GitHub Copilot follow their own caching policy; the
setting does not change what Scribe sends to them.

Requests made through Scribe's OpenAI client also include six `X-Stainless-*`
headers: client language and version, operating system, processor architecture,
and runtime name and version. Their User-Agent header names the OpenAI client and
Microsoft.Extensions.AI with their versions, and the .NET and Windows versions.
Requests to an Azure OpenAI address, which is where Microsoft Foundry requests go (an `openai.azure.com`, `cognitiveservices.azure.com`
or `services.ai.azure.com` address), also name Microsoft Agent Framework and its
version in the User-Agent header. Agent Framework would add a list of the
framework features Scribe has used there too, as usage telemetry for Microsoft;
Scribe removes it from every request before the request is sent. These go to the
same AI service as the request, not to a separate telemetry service. Connections
using Ollama's own API or GitHub Copilot use those clients' own behavior instead.

The GitHub Copilot provider differs from the others in how it connects. There is
no endpoint you configure and no key Scribe stores. Scribe runs the GitHub
Copilot command-line tool that is already installed and signed in on this device, so requests
travel under your own GitHub identity and are processed by GitHub under your
Copilot subscription terms and privacy policy. Scribe never sees or stores a
GitHub token. Asking Settings to list the models your subscription includes also
contacts GitHub. Which model handles a request is whichever one you select, or
your account default when you leave that blank. Each request carries Scribe's
cleanup instructions in place of the command-line tool's own system prompt and
offers the model no tools.

Each Copilot cleanup run uses a fresh local session. Scribe attempts to detach
and explicitly delete its local session state after success, failure or
cancellation, with a two-second wait for each cleanup step. This is
best-effort: failed, canceled or stalled cleanup can leave local session data.
Deletion does not erase anything GitHub may keep under its own policy.

You can stop this transmission at any time by turning off AI cleanup, selecting
Foundry Local, not invoking AI suggestions or insights, or removing the remote
provider configuration. For GitHub Copilot, selecting a different provider stops
Scribe using it; signing out of the GitHub Copilot command-line tool removes its access entirely.

## Provider credentials and account information

If you configure a remote AI provider, Scribe may store endpoint addresses,
deployment and model names, Azure tenant, subscription, resource or application
identifiers, and API credentials locally. API keys and service-principal client
secrets are encrypted at rest using Windows Data Protection API protection
bound to your Windows user account. Scribe keeps what you set up for each place
AI cleanup can run when you choose another, including another AI service's
address, model and API key while you use Ollama or LM Studio, so choosing it
again brings them back; to remove a key, clear its box and save.

When you use Microsoft Foundry setup or discovery, Scribe communicates with
Microsoft services using the credentials and account you select. Microsoft
processes that information according to the terms and privacy policy applicable
to your Microsoft account and services.

## Network downloads and updates

When Scribe checks for or downloads application updates, models, or supporting
components, the service hosting that download may receive ordinary network
information such as your IP address, request time, and requested file. Depending
on the installation and feature used, these services may include Microsoft,
GitHub, or a model publisher's hosting service. No microphone audio or
transcript content is included in these requests.

On Windows, choosing Download under Ollama's model list sends only the entered model name to Ollama
on this PC, which downloads it from its model registry. The registry may receive the requested model
name and ordinary network information, but no dictation, writing style or vocabulary. Opening Settings
does not start a download. The catalog link opens Ollama's website in your browser. Canceling leaves
downloaded parts in Ollama so they can be resumed, and Scribe does not delete the models Ollama stores.
After a successful download, switching to that model is a separate confirmation; only that choice
is saved, not other unsaved Settings edits.
Start Ollama launches its installed command-line program as a server on this PC, with its cloud
features disabled in that child process only. Scribe changes no parent-process environment or Windows
startup preference. Closing Settings does not cancel a requested Start or Stop. Stop Ollama and
Scribe shutdown stop only the process Scribe started and its children; Windows also ends them if
Scribe exits immediately for an update, crashes or is force-killed. An Ollama instance already
running outside Scribe is left alone.

## Storage and security

Scribe stores application data under the current Windows user's local
application-data directory, normally:

`%LOCALAPPDATA%\ScribeData`

Access to these files is controlled by Windows user-account permissions and any
device-encryption protections configured in Windows. Scribe does not separately
encrypt transcript history, optional stored audio, dictionary content, snippets,
profiles, or diagnostic logs. Provider API keys and service-principal secrets
receive the additional Windows Data Protection API protection described above.

When Scribe deletes a history entry, a recording, or a cleanup failure sample,
whether you delete it or its retention period ends, the database overwrites the
deleted content with zeros (SQLite's secure delete). The overwrite is written
to the database's write-ahead log (`scribe.db-wal`) first, so until Scribe
copies that log into `scribe.db` and empties it, either file can still hold an
earlier copy of the deleted content. Storage maintenance does both at the end
of its next pass: normally within a minute of your deleting history or clearing
the cleanup failure samples, and at the end of the pass that removes something
because its retention period ended. When other work in Scribe, such as a
dictation or a settings save, interrupts maintenance, it does not empty the log
until it tries again: two minutes later at first, twice as long after each
further interruption, and never more than an hour later. If the database is in
use at that moment, maintenance tries again shortly after, up to three times,
and then hourly. Scribe also tries to empty the log when it closes normally,
but if the database is still in use then, or the attempt does not succeed, an
earlier copy can stay in the log until the log is next emptied. Secure delete
applies to everything Scribe deletes from its database, dictionary entries,
snippets and profiles included, but Scribe does not empty the log specially
after those deletions, so an earlier copy can stay there until the log is next
emptied.

This has limits. Scribe versions up to 0.4.3 did not overwrite deleted content,
so what they deleted can remain in unused space inside the database file until
the database writes over that space or removes it from the file. And deletion
inside the database does not reach copies made elsewhere, such as the damaged
copies described below, backups, or data the storage device itself keeps.

If Scribe finds its database damaged when it starts, it rebuilds the database
from whatever can still be read and keeps the damaged file beside it, named
`scribe.db.corrupt-` followed by the date and time, so it can be recovered by
hand. The most recent such copy is kept until you delete it. Older copies are
deleted automatically 14 days after Scribe first finds them. These copies can
contain the same history, recordings, settings and saved credentials as the
database itself, with credentials still protected as described above.

If you use Foundry Local, which runs on this PC, the Foundry Local runtime and
models Scribe downloads are stored in `%USERPROFILE%\.Scribe` (for an isolated
profile started with the `SCRIBE_DATA_DIR` environment variable, in a `foundry`
folder inside that data folder instead). Scribe removes them after you save a
different AI cleanup provider; files that are still in use are removed the next
time Scribe starts.

Because dictated material may include confidential, health, financial, or other
sensitive information, you should use the device security and AI-provider
settings appropriate for the material you dictate.

## Your controls and choices

You can:

- Choose when Scribe accesses the microphone by starting and stopping dictation
- Disable AI cleanup or select Foundry Local, which runs on this PC
- Turn off dictionary entries or word packs you do not want sent to a remote AI
  provider as vocabulary (anything you turn off is also no longer applied on this
  PC)
- Keep a word pack out of AI cleanup's vocabulary while still using it on this PC,
  with that word pack's Use in AI cleanup setting (word packs you create or import
  start with it off, and the built-in ones with it on)
- Turn off "Let Microsoft Foundry cache what Scribe sends" so that Scribe asks
  Microsoft Foundry not to use its prompt cache for new cleanup requests (this
  works on GPT-5.6 and later models on Standard deployments; earlier models and
  provisioned deployments can't turn caching off)
- Avoid invoking AI dictionary suggestions and AI usage insights
- Disable audio history
- Review and delete individual history entries
- Clear dictation history and cleanup failure samples
- Change or remove dictionaries, snippets, profiles, credentials, and provider
  settings
- Remove local diagnostic logs and other local application data
- Revoke microphone permission through Windows privacy settings

Uninstalling Scribe may not remove data stored outside the application's package
container. To remove all remaining local Scribe data, delete
`%LOCALAPPDATA%\ScribeData` after closing and uninstalling Scribe. This
permanently removes local history, optional stored audio, settings, credentials,
and logs. If you used Foundry Local, also delete `%USERPROFILE%\.Scribe`, which
holds the Foundry Local runtime and models Scribe downloaded; saving a different
AI cleanup provider also removes them, as described under Storage and security.

Because the publisher does not receive or possess your locally stored content,
the publisher generally cannot view, export, correct, or delete that content for
you. Those actions are performed on your device. Requests concerning
information retained by a remote AI provider must be directed to that provider.

## Sharing and sale

The publisher does not sell personal information and does not share it for
advertising or cross-context behavioral advertising.

Scribe discloses text to a remote AI provider only when you enable or invoke an
optional feature that requires the provider, as described above. Scribe may also
send diagnostic traces to an OpenTelemetry endpoint only when an advanced user
explicitly configures one.

## Children

Scribe is a general-purpose productivity application and is not directed to
children under 13. The publisher does not knowingly collect personal
information from children through a Scribe-operated online service.

## Changes to this policy

This policy may be updated when Scribe's features or data practices change. The
effective date at the top identifies the latest revision. Material changes will
be published at this location.

## Contact

For privacy questions, open an issue at:

<https://github.com/ChrisMcKee1/scribe/issues/new>

Do not include transcripts, audio, credentials, or other sensitive personal
information in a public GitHub issue.
