# Thai reference and instant capture

**15 December 2026 · Product and engineering addendum**  
[Offline prototype](../Reference/index.html) · [Product](Product.md) · [Engineering](Blueprint.md)

## R1 · One library, two entry points

Give Explore a permanent Reference button beside the sentence view. Link Learn to the same library. No due review is required. Preserve the chapter, search, filters and scroll position when returning from a lesson. Download approved packs with the application.

| Shelf | Production coverage |
|---|---|
| Most used | Ranks 1–100, 101–200 and 201–300. Include cumulative views and grow in hundreds through 1,000 after review. Keep personal frequency in its own local view. |
| Everyday Thai | Questions, movement and useful verbs, time, weekdays, months, numbers, quantities, directions, colours, family, body, food, shopping, transport, home, work, polite requests and connectors. Calendar and numbers use natural order. Allow multiple memberships and optional frequency order. |
| Characters | All 44 consonants including obsolete ฃ and ฅ, Thai and learner names, meanings, class, modern initial and final sounds, variants and stroke order. Group by alphabet, class and articulation. Cover simple and compound vowels, spelling changes, implied vowels, four tone marks, cancellation, repetition, abbreviations, numerals, currency, historical and specialist signs. |
| Tones and rules | Five tones with audio, gesture, curve and independent recall. Link mark, effective class, length and ending to the calculator. Include silent leaders, clusters, exceptions and spoken variants. Each rule needs a worked contrast and a self-test. |
| Grammar | Word order, omissions, negatives, questions, modality, time, aspect, quantities, classifiers, comparison, location, relative clauses, noun formation, serial verbs, requests, particles, pronouns and register. Pair examples that change one feature. |
| How Thai works | Original lessons linking the historical grid, mouth, classes, spelling, hand cues, tone derivation and reusable meaning blocks. Open the mouth atlas, handwriting or a matching personal example in context. |

The prototype contains the 44 consonants and selected chapters. Complete native coverage and expert review remain release requirements.

### Native word library

Essential words groups the 571 Thai forms in the 283 bundled examples into 22 topics across five sections. Each form has one primary topic. Each English heading collects the corresponding Thai forms within the current selection. Examples retain the original gloss, occurrence and focus span. Search also checks alternate meanings and shows matching sentences separately. Frequency filters use the original 300 ranks and keep one row per ranked Thai form. A rank says how common the word is in the source collection. It does not indicate learner progress.

The topic order lives in `KhaoJai.Core/WordBook.cs` and links to the adapted Shiberu collection under CC BY-SA 4.0. See the source and licence below. Vocabulary and examples still need Thai review. The search index uses bundled examples only.

## R2 · Link every meaning to a useful situation

- Publish a learner sense only with natural Thai, English, meaning blocks, exact target span and a link into the usual Sentence Explorer. Reuse one sentence for several suitable words. Keep separate senses for ผม as hair and as the speaker.
- Compare ดู (watch), มอง (direct the gaze), เห็น (see), เจอ (meet or find) and พบ (meet or encounter). Offer ยังไง and อย่างไร for “how”. Avoid assigning a single English equivalent to every use.
- Example journey: Daily life → Actions → เห็น → จากที่นี่มองเห็นทะเล. Highlight เห็น while keeping มอง and ทะเล selectable. The full explorer provides literal glosses, audio, syllables, letters, tone derivation, grammar and speaking practice. Back restores the filtered list. Only approved items enter FSRS.
- Characters link to traditional words and examples. Bound forms, rare signs and apparent corpus fragments need honest labels. Do not force a standalone meaning.
- Add FrequencySource(version, licence, hash, method), Rank(source, rank, headwordId), TopicMembership(topic, senseId, sequence) and ExampleFocus(exampleId, senseId, occurrence, startUtf16, lengthUtf16). Route by stable IDs and occurrence. The browser sample uses row numbers and highlights matching blocks. Replace these in production. Reject duplicate ranks, stale focus spans, missing explanations and broken links in the content build.

### Ranking provenance

The first 300 lemmas are from the [Shiberu Thai Word Frequency List 2026 by Shiberu](https://shiberu.app/thai-frequency-list), licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). It combines web, social, film and television subtitle and caption data. It does not isolate spontaneous conversation. The preview selects ranks 1–300, omits rate columns and adds draft glosses, sentences and topics. The adapted vocabulary collection is CC BY-SA 4.0. Retain the [source notes](../Reference/th-frequency-2026-README.txt) and [licence](../Reference/LICENSE-CC-BY-SA-4.0.txt). The downloaded TSV SHA-256 is 326175C7D42F4CB594E5E11D975F3B3A26C56899053ACEF4B5E149EE5801CE0D. Check packaging before commercial release.

Some ranked strings such as บอ and ริ may be fragments. Present them in a spelling context pending review. Keep source rank separate from the reviewed essentials list. An initial [Phupha](https://github.com/PyThaiNLP/Phupha-Word-freq) count sort placed many single letters at the top. It was unsuitable for this purpose without further processing.

## C4 · Two direct iPhone actions

| Control | Destination |
|---|---|
| How do I say…? | English → Thai. Open straight into English input. Dictate or type, check the text, hear natural Thai and open the breakdown. |
| Listen to Thai | Thai → English. Open straight into visible single-turn capture. Stop, check Thai, see natural English, replay, inspect words and choose a reply. |

Offer both as separate iOS 18+ controls for Lock Screen and Control Centre. Also expose Home Screen widgets, Siri and Shortcuts, the supported Action Button and long-press app icon menu. The user places controls in iOS. One invocation opens the chosen tool without a mode picker. Authentication, first-run permissions and the icon long press can require additional interaction.

Default to ready-to-record. Allow explicitly configured immediate capture actions labelled “Dictate English now” and “Record Thai now”. Explain recording and data handling before enabling. Use only with speaker agreement. Require a fresh user invocation, permission and visible unlocked foreground. Show recording state, timer, Cancel and Stop. Stop at 30 seconds by default or on lock, interruption or backgrounding. No pre-roll, background listening or automatic restart. Allow discard before sending. Confirm local language support or disclose the cloud provider and ask before sending audio. Keep conversation audio and transcripts ephemeral unless explicitly saved. Offer protected drafts offline. Never silently upload later.

Implement two ControlWidgetButton definitions and typed OpenIntent destinations in the Swift extension, App Shortcuts and UIApplicationShortcutItem in the MAUI host. Use a common router for cold and warm launches. Pass only allowlisted action, nonce and timestamp. Consume once. Expire immediate start after ten seconds or an intervening permission prompt. No recording through arbitrary URLs. Preserve any active clip on conflicts. Denial offers Settings and typed input.

Use foreground routing first. Adopting AudioRecordingIntent later requires a Live Activity throughout recording. See [Apple controls](https://developer.apple.com/documentation/widgetkit/creating-controls-to-perform-actions-across-the-system), [icon quick actions](https://developer.apple.com/documentation/uikit/uiapplicationshortcutitem), [AudioRecordingIntent](https://developer.apple.com/documentation/appintents/audiorecordingintent) and [App Review Guideline 2.5.14](https://developer.apple.com/app-store/review/guidelines/#software-requirements).

Test every entry point on a signed phone from locked, unlocked, cold and warm states. Target less than two seconds from unlock to ready. Check permission refusal, cancelled authentication, an incoming call, duplicate invocations, route change, an existing recording, offline discard and stale intents. Verify no audio before authorisation or after stop and no private previews. Native checks remain pending.
