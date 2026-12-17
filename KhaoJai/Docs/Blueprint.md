# KhaoJai · Technical blueprint

**15 December 2026 · Architecture proposal · Azure pilot deployed with inference disabled**  
[Product](Product.md) · [Evidence](Research.md) · [Verification](Verification.md)

## 1. System boundary

Include the [reference schema and iOS capture router](Reference-and-Capture.md) in the first local journey and signed extension spike. Keep challenge widgets and capture controls separate.

The solution contains a local .NET 10 Aspire AppHost, Azure Functions API and ServiceDefaults. See [local startup](../README.md). The MAUI foundation and optional Swift widget target are local. The [Azure pilot](Azure-pilot.md) is separate from local F5. There is no CI deployment pipeline. The design assumes Visual Studio on Windows, .NET 11 MAUI for iOS, a compatible paired Mac with Xcode, a physical iPhone and a separately signed SwiftUI extension. Validate the SDK, workload, Xcode pairing, extension bundle and minimum iOS version together before pinning the SDK. Propose iOS 18 as the first deployment floor subject to the learner's phone. No Android build in the initial release.

**Backend orchestration.** KhaoJai.AppHost is the source of truth for the backend resource graph. Aspire 13.6.5 registers the Functions worker as api, supplies its host storage via Azurite in run mode and probes /api/health. KhaoJai.ServiceDefaults wires health checks, OpenTelemetry, HTTP resilience and service discovery. Keep shared contracts compatible with .NET 10. The iPhone consumes a configured HTTPS API address and never connects to Aspire service discovery or the dashboard.

For future Azure environments, define the deployment target, managed identity roles, storage and approved provider references in the AppHost. Review generated infrastructure and cost before provisioning. Keep publication separate from local F5. Require authentication and disable automatic unsafe retries for billable calls before adding inference routes. The health endpoint exposes only status.

```mermaid
flowchart LR
    W[SwiftUI widgets] -->|opaque route| A[MAUI Shell]
    A --> U[Use cases and consent]
    U --> L[Thai rules and reviewed assets]
    U --> R[Review and mastery]
    U --> M[iOS audio, camera and ink]
    U --> D[(Private SQLite and files)]
    U -->|approved snapshots| G[App Group]
    G --> W
    U -->|request-scoped input| B[Azure Functions]
    B --> P[Cost and policy checks]
    P --> O[Azure OpenAI]
    P --> S[Azure Speech]
    P -.explicit alternative.-> C[Google Cloud Speech]
```

**Proposed solution.** KhaoJai.App is MAUI XAML with Shell and CommunityToolkit.Mvvm. KhaoJai.Core contains Thai analysis, skill evidence, scheduling contracts and domain tests without platform dependencies. KhaoJai.Infrastructure implements SQLite, audio cache and authenticated clients. KhaoJai.Api uses Azure Functions isolated worker on a supported runtime with versioned DTOs shared through KhaoJai.Contracts. A separate Xcode target handles WidgetKit and App Intents. Keep a content authoring directory and verification tool outside the app. Shared presentation tokens map to MAUI ResourceDictionary and generated Swift constants, with visual comparisons for drift.

Use one local learner initially. Keep learner ID on private records. Use cancellation on new capture or dismissal. Discard stale responses by request ID. Stop playback before recording, handle interruption, Bluetooth route changes and background suspension. Update collections and active controls on the UI thread. Never start microphone capture from a locked background route.

### Syncfusion Essential Studio for MAUI

Use **35.1.46** as the starting version for the .NET 11 iOS client, matching the existing KlmtBookings app. Keep all Syncfusion packages on the same version. Add only the packages used by the client. Start with Charts for the model and learner pitch traces and tone-recall bars. Inputs, Buttons and Picker are available for the reference search, review controls and settings. Keep phonetic analysis and raw pen sampling independent of the UI library.

Supply the native `SyncfusionLicenseKey` through a local build setting or CI secret. Keep the value and external production settings file out of this repository. Never use the separate web key. In `MauiProgram`, call `SyncfusionLicenseProvider.RegisterLicense` before constructing controls and chain `ConfigureSyncfusionCore()` on the builder. Report a missing key without printing it. Check Debug and trimmed Release on device for licence warnings, Thai labels, missing pitch samples and accessible chart alternatives. No Syncfusion dependency is needed in the Aspire host or Functions API.

## 2. Content and Thai analysis

### A reproducible text pipeline

1. Retain raw input. Maintain an NFC lookup string and an index map back to the original. Define spans as half-open UTF-16 offsets. Validate ranges against the source and Thai cluster boundaries. Do not inject spaces into the saved text. Unicode graphemes alone cannot identify a Thai syllable.
2. Match locally reviewed phrases first. Use a lexicon trie to propose alternative word boundaries and readings. Score with curated frequency, context and known register. A provider may suggest context or unknown words. Do not assume longest match, ASR output or a transliteration is authoritative.
3. Resolve a reading to ordered syllables. Each stores written spans, pronounced onset and effective class source, vowel sign sequence and length, final sound, live/dead type, tone mark, calculated tone and any separate reviewed spoken variant. Support noncontiguous spans and shared written consonants. Keep underlying spelling and connected speech distinct.
4. Handle leading ห, restricted อ leads, genuine clusters, implied vowels, silent letters, irregular readings and loanwords through explicit rules or versioned lexicon entries. Distinguish an initial from a final. Treat a final stop as dead even with a long vowel. Long open vowels and sonorant codas are live. Account for unwritten glides and short open glottal closure at the phonological level.
5. If readings conflict, show alternatives with meaning and audio if available. Ask the user to choose or defer. Do not emit a precise rule for an unknown reading. Reject malformed sequences and preserve the raw string for editing. Approved local content wins a conflict with AI. Flag the disagreement for local review.
6. Apply the following table only to a supported resolved reading. Produce a rule ID and English explanation template. Derive IPA and the optional tone-marked learner guide from the same units. Avoid outputting a guessed guide when a required segment is unknown.

| Mark or ending | Mid class | High class | Low class |
|---|---|---|---|
| Unmarked, live | mid | rising | mid |
| Unmarked, dead short | low | low | high |
| Unmarked, dead long | low | low | falling |
| ◌่ | low | low | falling |
| ◌้ | falling | falling | high |
| ◌๊ | high | review | review |
| ◌๋ | rising | review | review |

“Review” means outside the regular supported table. Never silently reinterpret the written mark. Keep dictionary overrides reasoned and versioned. [Rule sources and limits](Research.md).

**Golden path.** พรุ่งนี้ไปไหนครับ resolves to five syllables. In ไหน the initial is /n/ with high-class behaviour from ห, a live glide ending and no tone mark. The result is rising. A tap on ห explains its role. A tap on the sound opens the /n/ onset record. A tap on the spelling opens its component letters. In the diagram example กา routes to /k/ at onset and /aː/ at nucleus. A ก in final position must never reuse the onset release animation.

### Independent content packs

Version each pack with schema, locale, revision, checksum, asset manifest and reviewer status. Pin source and rights per record. Ship a read-only reviewed pack with the app. Validate references, hashes, declared rights, fonts, segmentation and every example against the engine in CI. Stage upgrades, verify signature, then swap an active version pointer atomically. Preserve previous version until successful startup. A pack never executes code.

Authoring states are draft, language reviewed, rights cleared and released. Require phonetics review for articulation and voice exemplars and handwriting-teacher review for paths. A learner's corrected note remains local. Generated analysis is always provisional until resolved and checked. Protected course diagrams, mnemonic stories, branding and recorded lessons are excluded.

## 3. Storage and identity

Use SQLite with parameterised commands, foreign keys, transactions, ordered migrations and a single write queue. Separate the read-only content database from learner data. Keep stable content IDs across pack versions and validate cross-database references in code. Store small assets by relative path, with audio and images in the protected app container. Keep private files and journals out of automatic backups by default. Use iOS file protection and Keychain for credentials. Lock private content on background and redact the task-switcher snapshot.

| Entity group | Key fields and invariants |
|---|---|
| Symbol, Phoneme, Reading, Syllable, Sense | Stable IDs, Thai, traditional name, guide, IPA, letter role, class, reading variants, rule references. Never key a sense exclusively by surface form. |
| Concept, Relation, Example | Typed links such as contains, illustrates, contrasts and prerequisite. Index both directions for “where have I seen this?”. SQLite joins suffice. |
| Articulation, StrokeModel, Media | Phoneme or symbol, position, context, variant, vector geometry, phase, timing, transcript, locale, licence, reviewer and digest. |
| Encounter, Variant, Span | UUID, learner, timestamps, corrected input, source kind, chosen register, output, local analysis version and provisional status. Separate retention and display permissions. |
| Candidate, Card, SourceLink | Explicit pending, approved, postponed, dismissed or suspended state. Unique active target by learner, sense or reading, skill and prompt direction. Multiple encounters can support one card. |
| Attempt, Schedule | Append-only attempt ID until learner deletion, UTC time, local zone, first response, assistance, modality, self or reviewer rating, reliability, scheduler version, stability, difficulty, due time and lapse count. One transition per event ID. |
| Preference, Annotation, MediaRef | Local guide settings, generated or custom mnemonic, per-item Lock Screen grant, saved recordings and user notes. Use reference counts for shared local assets. |
| Usage | Request ID, operation, routing tier, rate revision, units, estimated and settled charges. Do not persist content in billing or telemetry. |

A deletion transaction revokes the widget grant, drops suggestions and associations, removes unreferenced personal media and private cards, clears indexes and rebuilds aggregates without deleted attempts. Prompt before deleting an independently saved note. Shared public examples survive. Regenerate the widget snapshot and request reload. Warn that previously rendered snapshots can persist until iOS refreshes. Provide full local reset, export preview and cancellation. Any later sync must add deletion propagation and conflict tests before it ships.

## 4. Interface contracts

Use async, cancellable C# ports. IReadingResolver returns a set of candidate readings and resolution status. IToneEngine accepts resolved sound facts only. IArticulationCatalog maps sound, position and variant to a reviewed asset or unavailable. IInkEvaluator returns observed features with capture-quality and capability flags. IReviewScheduler accepts state, rating, timestamp and parameter version. IContextPolicy builds a typed outbound allowlist before any network adapter sees the request.

### Lesson response cache

1. Check bundled examples and deterministic analysis first. Home resolves unique full English sentences ignoring case and outer whitespace. It keeps punctuation significant except for the original destination shortcut. No device history is required.
2. For connected lessons, call `LessonResponses.ResolveAsync` with resolved provider, model and prompt revisions. The default is ephemeral. The Save lessons on this iPhone preference grants `DeviceApproved` for plain translation requests, including typed text in either direction. It is off by default. Personal learning summaries, conversations, recordings, photos and situation-specific requests bypass this cache. Never share learner inputs across devices. Omit the submit callback for offline reads. A miss then returns no result and queues nothing.
3. Only an explicitly authorised submission may supply a provider callback. Validate the response, remove request IDs and usage fields and grant a positive permitted lifetime only for complete, reusable results. Errors, uncertainty and incomplete responses must not receive one. Keep usage accounting separate. A successful hit needs no model call. Treat a cache read error as an explicit failure before spending tokens. A failed write must not resubmit a paid request.
4. The device stores the response and expiry in a separate protected, backup-excluded SQLite file. The SHA-256 lookup digest includes length-prefixed exact input, language direction, register, particle, depth, provider, model, prompt, schema and content revisions. Digests are not anonymous. Responses can echo input. Never log either. Expired entries are purged on access. Initial limits are 30 days or the shorter permitted lifetime, 64 KiB of UTF-8 per answer and 256 entries, oldest insertion first. Drain pending requests and call `ILessonResponseStore.ClearAsync` on sign-out, account change or consent withdrawal before enabling a new session. See [Stage 4](Connected.md) for device controls and disabled pilot adapters.

**Commercial rollout.** Keep the device layer. Add a second database lookup in the authenticated Functions API before paid inference. Implement the store contract behind the API, with server-derived keys, a unique constraint, expiry cleanup and coordination across server instances for concurrent misses. Share only server-verified public catalogue inputs with approved, reusable answers and appropriate content rights. Never upload device caches or trust client flags to publish entries. Keep personal content out of the shared pool. Track hits, misses and actual billed units without logging content. No database service has been provisioned.

### Authenticated service surface

| Operation | Allowed input | Result |
|---|---|---|
| POST /v1/lessons | Submitted text, direction, optional situation, speaker style, requested depth and approved learning summary | Natural and literal meanings, register variants with reasons, candidate spans and readings, ambiguity notices and usage |
| POST /v1/transcriptions | Explicitly submitted clip, locale hint and purpose | Editable alternatives, available timings and quality indicators |
| POST /v1/speech | Requested text, locale, approved voice and style | Audio stream, format, optional word boundaries, cache policy and usage ID |
| POST /v1/tutor/turns | Current turn, selected session context, goal and optional summary | Streamed explanation, referenced local content IDs, proposed exercise and usage |
| POST /v1/illustrations | User-approved mnemonic prompt with no raw personal history | Bounded image result with provider provenance and retention policy |
| POST /v1/live-sessions | Opt-in, session duration limit and language pair | Short-lived scoped connection or relay, expiration and cost ceiling |
| GET /v1/usage | Authenticated installation and period | Budget, settled units, reservations and pricing revision |

Example normal lesson request. A practice history, name, raw recording or photo is absent by construction.

```json
{
  "requestId": "ae9407bc-130c-4852-a940-4a57e7d537c8",
  "text": "Where are you going tomorrow?",
  "direction": "en-th",
  "style": { "register": "polite", "particle": "ครับ" },
  "depth": "quick",
  "learning": { "reading": "beginner", "focus": ["rising-tone-recall"] }
}
```

Require a request ID for billable calls. Scope short-lived idempotency records to installation and operation. Return existing operation status on duplicate rather than double charging. Never store private payloads in the billing ledger. Validate sizes, MIME, duration, locales, span bounds, enumerations and schema version before rendering. Treat OCR, transcripts and model output as untrusted content. No executable instructions, arbitrary network retrieval or write-capable tutor tools. Use plain text and a bounded internal link vocabulary.

On missing input return a field-level correction. For rate limits show retry timing. For uncertainty return candidate data and no graded exercise. On budget refusal return local alternatives. On provider failure preserve the draft, allow explicit retry and never auto-switch to an unapproved provider. Serve cached permitted audio when present. Do not transmit on reconnection without the user submitting again.


## 5. Native learning subsystems

**Mouth assets.** The [offline atlas](Articulation/index.html) contains editable SVGs for p, t, k, ii, aa and uu. These are static concept views. Production data needs separate keyed curves for tongue, upper and lower lips, palate, teeth, jaw, opening, focus, airflow and front view. Match each entry by IPA, syllable role and phase. Keep screen coordinates separate from articulation data. Use a common viewBox and tested transformations in MAUI Graphics. Animate between teacher-approved states with matching control points and audio landmarks. A stop has approach, closure, release and transition. A vowel has onset, sustain and offset. A nasal requires a visible nasal pathway. Never use a generic morph for an unreviewed sound. Reduced Motion replaces animation with labelled steps. Include text alternatives and a replay button. Keep side view, front lips, waveform, duration and pitch independently selectable.

**Audio.** Use AVAudioSession and AVAudioEngine behind an iOS adapter. Keep one capture owner. Store native sample rate and timestamps until conversion. Derive mono analysis PCM and a separate playback stream. Use pitch-preserving playback for slow practice. Key permitted cache entries by input digest, locale, voice revision, synthesis settings and provider. Offline cache is separate from licensed bundled audio. Personal raw recordings are discarded after comparison by default. Allow explicit save and delete.

**Pitch.** Prototype a local YIN-family estimator using overlapping windows, initially 40 ms with 10 ms hops. Tune against reference recordings and retain confidence per frame. Reject clipped, noisy and unvoiced sections, leave gaps and guard octave jumps. Compare voiced vowel nuclei only, using individual speaker baselines from sufficient clean voiced audio. Plot 12 × log2(F0 / baseline) for each speaker and normalise horizontal time for the overlay. Show actual duration beside it. Never normalise away absolute register differences by centring each word independently. No baseline means show a labelled unscored trace. Do not grade arbitrary connected speech from an isolated dictionary contour. Separate pitch, duration, aspiration, intelligibility and unprompted retrieval. Cross-check with Thai raters before any grading.

**Camera and ink.** Isolate OCR, handwriting and speech capabilities. Check runtime OCR language availability for Thai. If unavailable offer manual correction or a clearly disclosed remote OCR action for the selected crop only. Strip metadata before transfer. Handwriting stays local by default. In-app input records normalised x, y, monotonic time and pen up/down per stroke. Resample by distance, compare against multiple valid paths, test direction, start location, landmarks, sequence and mark zones with tolerances. Free writing uses layout rules and accepted variants, not the exact tracing path.

For paper, use orientation correction, crop, perspective correction, illumination handling and threshold preview. Detect blur, clipped edges and shadows. Compare robust baseline, proportions, loops and relative mark zones only when observable. Start with a known single target. A mismatch gives “Check the selected letter” rather than a handwriting grade. A correction is a local annotation, never an uploaded training example by default. The browser prototype uses a simple threshold and bounds only. Do not port those heuristics as a calibrated recognition model.

**Scheduling.** Wrap an FSRS-6-compatible scheduler, initial desired retention 0.90, standard parameters pinned to the chosen build. Do not personalise model weights with sparse history. Generate candidates locally, excluding dismissed, private paused and duplicate targets. Rank by distinct recent encounters, pattern reuse, recent unaided misses and manageable novelty. Explain the strongest signal. Limit an initial shortlist to eight and let the learner change this. No automatic acceptance.

For each answer, append the attempt and update the targeted skill card in one transaction. If assistance preceded any attempt, record practice only. If an actual unaided retrieval failed before reveal, offer Again. Never infer failure from noise, a skipped question or viewing a widget. No second rating on replay. Calculate due times in UTC and display in the current zone. Recompute local notification times on zone or quiet-hour changes. Use independent evidence for meaning, listening, tone retrieval, sound production, reading, writing, rule explanation and sentence construction. Do not conflate schedule stability with speech accuracy. Use observed counts and last verified date for each skill. Hide an aid after three consecutive unaided successes across at least two days, restore after a miss and honour manual overrides. This default is a hypothesis for the pilot.

**Widgets and notifications.** MAUI publishes an atomic versioned App Group snapshot with neutral prompt ID, expiry, display-safe text and route. The Swift extension has no access to private SQLite, API keys or raw media. Use a curated public prompt by default. For per-item opt-in supply the minimum display text and mark it privacy sensitive. No private text in URLs or notification logs. Expired or unsupported snapshots show a neutral capture shortcut. Recheck permission after authenticated deep link. Provide a compact quick-capture control and rectangular challenge. Widget refresh follows system budgets. Use local notifications for timed study. A notification is an invitation, never an answer. No APNs backend in the first release.

## 6. Azure, privacy and cost

- Start with an isolated development resource group. Use managed identity to reach approved Azure services, Key Vault for necessary external secrets and a low-volume Functions host. Private pilot enrolment uses a single-use code delivered out of band to an authenticated owner. Bind it to an installation credential in Keychain, issue short-lived scoped tokens and support revocation. No reusable provider key, function master key or subscription credential in the app. No public unauthenticated inference endpoint.
- Default routes are Azure OpenAI small model for routine tasks and a larger deployment for ambiguous readings, social appropriateness and deeper tutoring. Evaluate GPT-5.4 mini and GPT-5.4 if available. Azure Speech is the initial TTS and STT candidate. Compare Google Chirp on a separate consented benchmark. Use teacher-recorded audio for minimal contrasts where synthetic output is unreliable. Record region, usage rights, model ID and version for every enabled route. Re-run evaluation on provider changes.
- Only send the current submission, relevant known words and weakness summaries. No private conversation history, contacts, names inferred from other sessions, saved photos or recordings in a default request. An explicit selected excerpt applies to the current action only. Minimise retention at the provider, disable body logging and check actual service terms before pilot enrolment. Do not promise zero vendor retention. Local-only mode suppresses network-backed features.
- Application Insights events include opaque correlation ID, operation, latency, error class, provider, billed units and feature version. No text, prompts, answers, audio, EXIF, stack locals, bearer tokens or sensitive URLs. Keep an operator switch per provider and risky scoring feature. Use stage-specific secrets and route permissions. Rotate compromised keys, revoke installations and purge affected logs.
- Keep rate cards on the server with currency, provider, units, tier, revision, effective date and max output. Reserve a conservative charge atomically before a billable request and reconcile with actual billed units. Meter live sessions in bounded chunks. Do not charge twice on retries. If billing is unknown, hold the reservation until reconciliation. Alert at 80%, block new paid work at 100% and keep local features available. This limits authorised model usage. Hosting, taxes and provider adjustments can still affect the invoice.

### Commercial plan · GBP equivalent

Target one subscription at approximately **£20 per month**, including **£15 of AI usage per subscriber per billing month**. Offer additional AI credit through optional in-app purchases. The £5 difference is before store fees, taxes, infrastructure, support and currency movements. Check net proceeds in each storefront and model full allowance usage before setting prices. This replaces the illustrative USD tiers. It does not increase the [shared pilot budget](Azure-pilot.md).

Proposed implementation for the commercial service

- Tie entitlements to a verified subscriber across devices. The current installation fingerprint only authorises pilot access. Grant the monthly allowance once per verified subscription period. Track purchased credit separately and reconcile purchase, renewal, refund and revocation events idempotently.
- Reserve against the subscriber's remaining funds and the service budget together. Use integer micro-GBP, a dated currency conversion and a versioned provider rate card. Reconcile actual usage, including paid speech, against the original reservation. Never debit for local practice, saved lesson hits or replayed requests. Keep lesson content and audio out of the ledger.
- Show included and purchased balances separately. Propose using included funds first. When funds run out, preserve offline study and offer a deliberate top-up. Never auto-purchase. Pack sizes, prices, treatment of unused monthly allowance and exchange-rate policy remain open.
- Keep customer balances distinct from Azure invoices. See [Stage 5.1](Stage-5.1.md) for per-lesson estimates in USD. No subscription, purchase products or funded balances are configured by this plan.

## 7. Build and operations

Prove a signed device build and the native extension on a paired Mac first. Pin tested SDK/workloads, Xcode, package versions and content revisions. Use debug development resources with generated fixtures. Implement clean install, upgrade with migration backup and rollback, content signature rejection and previous-pack fallback. Quarantine incompatible records rather than resetting history. A rollback cannot erase new attempts. Verify recovery against a copy before upgrading the learner's only database.

Build gates are Core fixtures, contract tests with fakes, content lint, privacy checks, iOS simulator UI, signed device verification, accessibility, airplane mode, interruptions, extension entitlement checks, AOT and trimmed Release smoke tests. Recheck versions at release. No branch, push, provisioning, public deployment or App Store submission is part of this documentation task. See [verification matrix](Verification.md).
