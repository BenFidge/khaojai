# KhaoJai · เข้าใจ · Product specification

**15 December 2026 · Personal iPhone edition · Proposed requirements**  
[Research](Research.md) · [Technical blueprint](Blueprint.md) · [Release checks](Verification.md) · [Similan screens](../03-Similan.png)

## Purpose and measure of success

Help an adult living in Thailand say something useful now, understand why it works and later produce a new sentence independently. Start with Central Thai and English. The first learner uses around 50 words, recognises a few symbols and often remembers a meaning without its tone. Support staff conversations, friends, public officials and unfamiliar people without maintaining profiles of them.

The primary outcome is the fraction of familiar meanings spoken with the intended lexical tone on a first unaided attempt after seven days. Also measure successful new sentences, appropriate register, reading without hints, writing from memory, and time to first useful audio. Identify self-ratings separately from externally verified results. The [pilot](Research.md) defines a baseline before setting improvement targets.

The initial build is for personal use. Design for later commercial review. No onboarding paywall, social feed, mandatory account, streak pressure, advertising, contact profiling or public learner data. Dark appearance, public branding clearance and pricing are later decisions.

## One complete encounter

1. On Home, dictate “Where are you going tomorrow?” or paste พรุ่งนี้ไปไหนครับ. Show the transcript for correction. Preserve the input and direction. A spoken question in either language can be replayed after analysis.
2. In a routine polite situation with the ครับ preference, show **พรุ่งนี้ไปไหนครับ** first. The casual version **พรุ่งนี้ไปไหน** can suit a familiar exchange. Show **พรุ่งนี้ไปไหนคะ** as a question-particle alternative when relevant. Avoid assigning the speaker a gender. For an official meeting, ask whether the intention is to ask a destination or confirm an itinerary. These have different social implications. Avoid inventing an obligatory formal translation.
3. Let the learner hear the entire sentence immediately. Then offer an annotated row. In natural text, preserve Thai spacing. A literal gloss such as “tomorrow · go · where · polite particle” explains the missing subject. The second person is inferred here.
4. Tap **ไหน**. Show nǎi, “where”, a rising contour and the audio. Highlight ไ, ห and น in their actual written positions. Explain that ไ appears before the consonant, silent ห makes น follow high-class rules, the ending is live and there is no tone mark. Offer **Hear**, **Mouth**, **Write**, **Why this tone?** and related occurrences. For writing, target individual signs. For articulation, target the pronounced onset /n/ rather than the silent letter. Until that diagram is approved, explain the sound in text.
5. To practise now, hide the answer and ask for the destination question from meaning. Allow a hint, recording or silent self-test. Compare with a reference after the attempt. Offer an optional transformation such as replacing tomorrow with today. Accept natural alternative wordings that preserve intent.
6. Save the encounter to private history. It can be suggested later with the reason “You used this question three times”. Only explicit acceptance creates a scheduled target. Ending the session after step 2 is always valid.

| Written word | Spoken guide | Tone by syllable | Meaning in this context |
|---|---|---|---|
| พรุ่งนี้ | phrûng-níi | falling, high | tomorrow |
| ไป | bpai | mid | go |
| ไหน | nǎi | rising | where |
| ครับ | khráp | high | polite particle |

The guide follows the existing mockup. Provide a pronunciation key and an optional IPA view. Traditional names such as **ก ไก่ · Gor Gai · Chicken** are mnemonic labels. They do not replace the word's tone-bearing pronunciation or the isolated consonant sound.

## Information architecture

**[Reference and iPhone capture](Reference-and-Capture.md)** defines R1–R2 and C4. Include the reference in Explore and Learn, and direct “How do I say…?” and “Listen to Thai” actions outside the app.

Use the four [Similan tabs](../Design/Similan.md). Preserve the active sentence, playback position and scroll context when returning from a detail. Quick activities and deep study are available in any order.

| Surface | Primary actions | Secondary routes |
|---|---|---|
| Home | Type, speak, camera, photo library, reverse direction | Conversation, AI tutor, optional suggestion, recent and searchable history, settings |
| Explore | Current sentence, playback, register and word details | Library, personal dictionary, examples, spelling, rule calculator, related patterns |
| Speak | Listen, shadow, record, replay and compare | Mouth atlas, discrimination, vowel length, aspiration, five-tone drills |
| Learn | Due reviews, study shortlist and personal progress | Writing, interactive Thai system, optional lessons, tutor and review controls |

First launch opens capture. Offer optional spoken-style preferences, annotation controls, prior vocabulary check and quiet hours. Request mic, camera and notification access only when used. A denied permission leaves text, manual entry or self-review available. Private history can be paused before capture. Restore previous drafts only within an active private session.

## Functional requirements

**C1 · Capture and understanding.** Accept English or Thai text, dictation, explicitly shared text or images, a photographed sign, screenshots and approximate sound spellings with optional context. Never read the clipboard automatically. Show editable OCR or speech text and uncertain alternatives. For approximate input rank plausible matches by sound and situation, play examples and require selection before study. Separate literal meaning, likely intent and ambiguity. A photo for reading a sign and a photo for evaluating penmanship use different tools.

**C2 · Conversation.** Start with visible, alternating push-to-talk turns. Show language, transcript, correction, likely replies and register. Stop immediately on demand. Ask the learner to obtain participants' permission before recording. Keep turns ephemeral and let the learner explicitly choose excerpts for personal history. No background listening. Premium live sessions add interruption and visible elapsed cost. Resubmitting a past turn for an explanation requires selection.

**C3 · Social use.** Casual, polite and formal alternatives appear only when there is a material difference. Explain directness, role, titles, particles and pronoun omissions in a sentence or two. Separate warmth from formality. If a request risks unintentionally sounding like an order, explain why and offer a softened version. No remembered identity of the other speaker.

**E1 · Sentence explorer.** Play at 0.5–1.5× with pitch preservation, loop a word, syllable or sentence and insert a repeat pause for shadowing. Clearly label isolated examples versus excerpts of connected speech. When timings are unreliable, play the whole word or a verified isolated clip. Show/hide script aids independently. Keep the actual Thai line selectable. Large type wraps annotated units rather than separating a combining mark from its base.

**E2 · Dictionary and system.** Index reviewed senses, spoken readings, written forms, variants, recordings, personal examples, mnemonic, attempts and related constructions. One spelling can have several readings. Offer the 44 consonants with names, classes, initials/finals and place of articulation, vowel map, live/dead endings, tone rules, calculator, particles, classifiers, time/aspect, directional patterns and optional concept mastery. Teach ไป and มา in paired scenes with a visible reference point. Teach grammatical functions in context. Do not assume every apparent component has an independent literal translation.

**E3 · Sentence building.** Offer movable labelled blocks with an accessible tap alternative, then substitutions, then free spoken or typed production. Begin with known words. Test a novel combination. If several answers fit, explain the difference and count correct alternatives. Every task can open the source sentence.

**S1 · Tone memory.** Start with a meaning and context, hiding Thai, model audio, mnemonic, tone colour and contour. The learner can speak, reveal the tone or select one of five labelled curves. Log first unaided production separately from recognition, imitation, correct labels and reading. When meaning is correct but tone is missed, schedule the relevant tone only after approval. Keep gestures, story, illustrations, personal associations, rule cues and “Help me remember” optional. Test later without the aid.

**S2 · Pronunciation.** Allow model/self playback, overlay and slow replay. Show solid and dashed lines with named speakers, duration and gaps in unreliable audio. Offer one actionable cue and retry. Silence, noise or uncertain alignment gives a recording tip without a negative grade. Avoid claims about exact larynx or tongue movements from sound alone. Automated scoring stays off until validated.

**S3 · Mouth and tongue atlas.** Open from Speak or a selected pronounced segment. [View six sample diagrams](Articulation/index.html). The diagram faces left with a front inset, annotated contact or height, Thai example, IPA, text alternative and listening control when reviewed audio is available. Pair ปา / ตา / กา to shift closure and ปี / ปา / ปู to shift vowels. Later compare กา and ขา for release with an explicit warning that their tones also differ. For tightly controlled aspiration use ปา and พา, both mid tone. Provide slow motion through rest, approach, closure or narrowing, release and vowel. For vowels show sustained position and length. Link to tone separately. Prioritise common initials, finals, nasals, vowel pairs and diphthongs, then complete the reviewed Standard Thai inventory. Reuse a sound across letters only when their phonetic role matches. Show “Diagram pending review” rather than guessing.

**W1 · Handwriting.** [Prototype](../Write.html). Watch, Trace, Write and Photo retain the letter name and meaning. Show start, direction, curves, lifts and positioning at normal, half and quarter speed. Free writing hides the path and can hide the model. Accept recognised natural variants. On paper, show crop, ink preview and the target alongside the attempt. Give one bounded comparison with an overlay and retry. Reject unclear captures without penalty. No direction or stroke-order conclusions from a still image. Expand to all consonants, vowels, marks, digits, familiar combinations and finally sentences. Multiple letters and full-page feedback require separate segmentation validation.

**L1 · Personal collection.** Search, edit, tag, play, delete or exclude history. Group repeated encounters while preserving sense and register. Generate a shortlist from frequency, transferable patterns, recall gaps and new vocabulary load. Show a reason for each choice. Approve, edit, postpone or dismiss individually. Dismissal leaves history and blocks repeat suggestions for that version. A correction affecting meaning or tone suspends the obsolete card. Anki export and optional encrypted backup are later opt-ins.

**L2 · Review.** Include scheduled recall, optional listening and speaking practice, short challenges and longer study. Offer Again, Hard, Good and Easy after revealing. A hint marks an attempt assisted. A skipped item is not a failure. Review progress shows counts, sample sizes and last practice by skill. Show “No attempts yet” instead of 0% when data is absent. Learners can suspend or resume any target. No automatic backlog from a busy day.

**L3 · AI tutor.** Support Quick answer, Explain and Teach modes, text or voice, interruption, explanations in English and examples in Thai. Offer “Use my known words”, “Show an example from my history” via a local picker and “Practise this pattern”. The tutor receives only the request and relevant allowed summaries. Confirm any edits to notes or study items. AI-created memory aids are labelled and replaceable. Never rasterise unverified Thai lettering into mnemonic art.

**L4 · Reminders and iPhone surfaces.** Opt in to fixed times, adaptive suggestions and short challenges with quiet hours, pause and daily cap. Default to one daily reminder after opt-in. Provide quick capture and rotating neutral Lock Screen prompts. A sentence needs separate per-item display permission even if already approved for study. Redact sensitive details while locked. Authenticate before private playback, grading or reveal. Home widgets, App Intents, Siri, Action Button and Watch access follow the same privacy boundary.

## Controls and quality

- Keep the [Similan visual tokens](../Design/Similan.md). Aim for 44 pt minimum interactive targets, 4.5:1 normal text contrast, 3:1 large text and meaningful visual control boundaries. Provide opaque high-contrast fallback, VoiceOver labels, reduced motion, Dynamic Type and no colour-only answers. Do not read a hidden answer in the accessibility label.
- Offline access covers saved lessons, approved local diagrams, downloaded permitted audio, calculator for supported readings, handwriting and review. Never silently queue private content for later upload. Keep drafts local and request a retry when connected.
- Default Balanced with a proposed USD 25 monthly cap. Economy favours local assets. Premium unlocks approved higher-cost services. Show estimated spend before a costly session, warnings and usable offline study after the cap.
- Prototype scores are illustrative. Do not infer mastery from viewing, a failed API call or audio quality. Review the [release criteria](Verification.md) before enabling learner-facing scores.
