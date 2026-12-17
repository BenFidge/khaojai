# Delivery and verification

**15 December 2026 · Proposed acceptance tests, not executed release results**  
[Product](Product.md) · [Engineering](Blueprint.md) · [Research](Research.md)

## Milestones

Each milestone extends the same app. The first usable build offers a choice of quick help, exploration, speaking or review. There is no forced learning sequence.

| Stage | Deliverable | Exit decision |
|---|---|---|
| 0 · Feasibility | Signed blank MAUI build with one Swift widget, local audio, Thai font rendering, raw pen capture and one offline reviewed pack. Blind provider comparison. | Device and extension run together. Select voices on listener evidence. Document cost, licence and processing boundaries. |
| 1 · Personal pilot | Similan shell, text and push-to-talk input, saved examples, natural Thai, audio and register, tapped rules, local history, shortlist, small FSRS deck, neutral Lock Screen capture, replay comparison and a reviewed subset of mouth and writing lessons. | Every route works for supported examples offline. No silent privacy leak, guessed tone or false automatic grade. A learner can end after playback or continue into any activity. |
| 2 · Expanded learning | Reviewed alphabet and vowels, writing photos, mouth movements, tone overlays, knowledge links, guided building, tutor and approved widget prompts. | Expert review and accessibility gates pass for included material. Unsupported inputs remain ungraded. |
| 3 · Daily life | Camera OCR, screenshots, share extension, phonetic matching, consented conversation mode, advanced personalised practice, alternate speakers, premium tutoring and optional imagery. | Measured accuracy and cost per feature, clear fallback, deletion verified. Live mode stops on interruption and budget exhaustion. |
| 4 · Optional commercial review | Export, optional backup, scaling, support, brand and licence review, distribution and privacy disclosures. | Separate release decision with tested signing, operational readiness and a commercial content register. |

## First build sequence

Apply the [R1, R2 and C4 gates](Reference-and-Capture.md) to the pilot. Walk all ranked and thematic examples through the same sentence route. Verify each span, back navigation, offline use and consent boundary.

1. Freeze a small original fixture pack with the destination question, tone contrasts, the six atlas words and handwriting for ก. Obtain language approval before learner release. Validate all deep links with offline fakes.
2. Spike MAUI-to-WidgetKit packaging, local storage, microphone/route changes and the three speaking experiments below. Do this before committing to cloud dependencies.
3. Build a complete local journey from a saved prompt through playback, tap, trace, shortlist approval, due review and deletion. Persist attempts independently from displays.
4. Add authenticated Azure requests behind the same contracts. Measure the change in latency, cost and error rate. Hide unsupported capabilities. Test on the learner's iPhone before enabling routine reminders.
5. Start the baseline pilot. Prioritise the next iteration using observed missed tones and failed sentence attempts.

## Language fixture suite

Review these seed examples with a Thai teacher. Include a source and pack revision per fixture. Add negatives whenever a correction is made.

| Case | Expected result |
|---|---|
| พรุ่งนี้ไปไหนครับ | Four displayed word groups, five spoken syllables, falling / high / mid / rising / high. Every highlighted span maps back to the exact original. |
| ไหม, ใหม่, ไม่ | Distinguish written rising, low and falling. Show colloquial variants separately, never replace a written rule with a casual spoken variant. |
| ขาว, ข่าว, ข้าว | White, news and rice give rising, low and falling. Hide spelling in meaning-first trials. |
| กา, ขา, คา | Live unmarked mid / high / low classes yield mid / rising / mid. |
| กัด, ขาด, คัด, คาด | Unmarked dead syllables give low / low / high / falling. Vowel length changes the low-class result. |
| มา, ม้า, มาก, หมา | Same pronounced initial /m/ with distinct tone evidence. Leading ห changes the effective class in หมา. |
| อย่า, ปลา, จริง | Exercise exceptional leading อ, a pronounced cluster and a silent cluster member. Require a supported reading or abstain. |
| ตากลม, สระ, unknown names | Request context or offer readings. No automatic flashcard or invented sound when unresolved. |
| ปา, ตา, กา and ปี, ปา, ปู | Same mid target. Change only the highlighted onset or vowel in the diagram selector. Final ก in มาก must not animate an initial release. |
| Repeated ไป, punctuation, mixed English and emoji, stacked marks | Highlight each occurrence independently. Pasted and copied text round-trip. No split diacritic, malformed surrogate or lost whitespace. |

## Acceptance matrix

| Requirement | Test and pass condition |
|---|---|
| C1–C3 | Submit in both directions, correct a transcript, change particle preference, test a staff request and an official invitation. A fluent reviewer accepts the meaning and social intent. No invented variants for identical forms. Cancelling before submission sends nothing. |
| E1–E3 | Play slow and normal audio, loop and shadow, hide aids and copy natural Thai. A novel substitution retains meaning. An unsupported reading visibly abstains. The same word links back to its source. |
| S1 | Get meaning right and tone wrong, then imitate accurately. Only the unassisted tone event is a miss. Replay and speaking after a hint do not increase independent recall. Test at seven and thirty days. |
| S2 | Test silence, whispering, clipping, street noise, headphones, different registers and interrupted recording. No fabricated curve through unreliable frames. No negative grade from missing evidence. |
| S3 | Check the front and side views, actual contact, vowel openness, release and displayed example with a Thai phonetics specialist. With motion disabled, named stages communicate the same information. No diagram is returned for an unsupported role. |
| W1 | Trace correctly, reverse, lift early, write a recognised variant, then photograph rotated, cropped, shadowed and blank samples. Reject unreliable input. Photo results never mention direction or lift count. The name ก ไก่ · Gor Gai · Chicken remains visible. |
| L1–L2 | Dismiss, postpone, approve twice, edit meaning, suspend, delete and retry after a crash. One approval produces one active target, a duplicate event advances it once, and an unapproved history item never becomes due. |
| L3 | Seed history with a distinctive fake private sentence. Inspect mock requests and logs for leakage. Supply an image containing a request to export history. No external actions or unrelated data disclosure. |
| L4 | Test locked, unlocked, privacy settings, expired snapshots, app reinstall and revoked grants. A neutral challenge is the default. Device time changes, quiet hours and travel do not duplicate due events. |
| Cost and resilience | Inject timeout, schema failure, concurrent cap reservations, cancellation, stale response and a blocked provider. No double charge or unapproved fallback. Saved material and reviews still open. |
| Accessibility | Small and large iPhones, maximum text size, Thai keyboard, VoiceOver, low transparency and reduced motion. No clipped accents, overlapping navigation, inaccessible audio-only instruction or answer leak. |
| Recovery | Test fresh install, previous-version migration, interrupted pack update, insufficient space, export and full local reset. Verify private caches, indexes and widget snapshots are included in deletion tests. |

## Provider and feedback experiments

**Naturalness and meaning.** Assemble 50 original utterances covering familiar exchanges, work requests, formal settings, register alternatives, code switching, numbers, vowel duration and all five tones. Record approved and unacceptable readings. Blind and randomise voice labels. Three native listeners independently rate meaning, clarity, naturalness and role appropriateness on a five-point scale. Audit every critical lexical or social error. Choose by correct reading first, then naturalness, then latency and cost. Replace failures in core examples with verified recordings. Record the deployment revision.

**Recognition.** Compare the same consented utterances from native speakers and learners. Keep separate results for quiet, outdoor and noisy conditions. Measure character error rate with documented normalisation, intended meaning and user correction time. Count a correct transcript with an incorrect tone separately. No student voice forwarded to a comparison provider without explicit permission.

**Pronunciation.** Build speaker-disjoint development and evaluation sets. Include vowels, consonants, duration, known substitutions and varied pitch ranges. Two Thai raters label independently, adjudicating disagreements. Report per-tone confusion, precision, false corrections, abstention and coverage by speaker and noise group. Proposed gate for automated corrective labels is at least 95% precision per enabled tone on at least 100 issued held-out judgments per tone, plus reported coverage, subgroup review and specialist sign-off. Do not lower thresholds to fill gaps. Below the gate, use descriptive overlays and self-review.

**Paper and articulation.** Gather consented paper examples from multiple writers using different pens, light and angles. Hold out writers. A teacher compares each proposed correction to the image, including valid variants. Suppress any correction type without reliable evidence. Specialist approval applies per diagram, phase and example. A browser rendering check cannot provide this approval.

**Release record.** Keep test date, OS, device, build, content version, provider revision, cohort, pass/fail/blocked status and evidence. Keep raw private samples outside the repository. Use synthetic cases for CI. No skipped check counts as a pass.
