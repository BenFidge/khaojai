# Stage 5.15 · Personal pilot on iPhone

**16 December 2026 · Local implementation, pending signed-device and human review**

## Try the destination question

1. On Home choose English → Thai or Thai → English. Open **Dictate or edit**. The two direct capture actions use the same editor with the direction selected. They never start the microphone. The existing round microphone opens practice. An entered destination question on Home also opens the interactive sentence. Blank Translate retains the Explore shortcut.
2. Type, use the example or record with everyone’s agreement. Check the alternatives and edit the sentence. **Explore text** uses the corrected text. Back returns to the editor for original replay. **Cancel & erase** resets the draft. Leaving the editor or deactivating the app discards it.
3. Use **Style & situation** for พรุ่งนี้ไปไหนครับ, พรุ่งนี้ไปไหนคะ or familiar พรุ่งนี้ไปไหน. A typed Thai ending stays intact until changed. Style applies to this question only. Official meeting asks about the intended task. Confirming a plan has no proposed translation. The gloss explains the inferred subject.
4. Listen, inspect ไหน and hear the isolated word. **Word details** explains ไ ห น and links to the onset /n/. **Handwriting** opens the consonant sheets. Individual vowel tracing and a reviewed diagram remain open. **Try from memory** hides the panel until comparison and offers วันนี้ as a substitution. This produces no rating or delayed evidence.
5. Save the chosen pair, return Home and open History. Explicitly approve it, attempt a review, reveal and rate, then delete the pair. A change of ending creates a separate candidate only if saved. Existing FSRS, challenges, shortlist and planned recall use their previous rules.

## Capture boundary and fallback

[DictationPage](../KhaoJai.App/DictationPage.cs) uses the existing protected [PracticeAudio](../KhaoJai.App/PracticeAudio.cs) recorder. Allow recording must be on. Speech and microphone prompts require a new tap. The app requests en-US or th-TH, checks on-device capability and requires local recognition. Stop or the 30-second limit ends recording. Local recognition has a 20-second timeout. Up to three distinct in-limit suggestions are offered. No recognizer, denial, empty results or timeout leave manual input and the bundled example available. There is no automatic remote fallback, saved audio, upload queue or recoverable draft. Existing optional connected actions have separate consent. A saved pair contains the study text, not the recording.

Cancellation invalidates pending work. Interruption and route changes use the existing audio observer. The temporary audio file is removed on stop and abandoned files are checked on startup. A crash, lock during file removal, backup exclusion and actual microphone shutdown still require device evidence. No automatic start, permanent speaker profile or contact details were added.

## Draft review pack 5.15

| Source | Review with a fluent teacher |
|---|---|
| [Lesson](../KhaoJai.Core/Lesson.cs) and [Product](Product.md) | Three destination forms above, today substitution, omitted subject, official ambiguity and the five tones of the polite example |
| [Verification fixtures](Verification.md) and [Readings](../KhaoJai.Core/Readings.cs) | ขาว ข่าว ข้าว and ไหม ใหม่ ไม่, written rules versus spoken variants |
| [Verification fixtures](Verification.md) | Atlas onset and vowel comparisons ปา ตา กา and ปี ปา ปู, plus ก handwriting and น in ไหน |

All entries are drafts. Record source rights, reviewer, date, revision and corrections before learner use. See [Device checks](Device-checks.md) for executed checks and remaining gates. [DestinationPilotTests](../KhaoJai.Tests/DestinationPilotTests.cs) uses synthetic input and temporary stores. No speech recognition accuracy, private device behaviour or learner improvement follows from these checks.

[Everyday Thai follow-up](Stages-5.17-9.md) reran the pilot, capture, construction, library, selected review, writing and planned recall routes. [Device checks](Device-checks.md) records the exact builds and open signed and human gates. The local follow-up does not close this stage.
