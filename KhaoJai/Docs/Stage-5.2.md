# Stage 5.2 · Native sentence practice

In a Debug build, open **Home → Sample lesson** or enter an exact example and tap **Translate**. Use the language switch before entering Thai. The “Simulated AI lesson” label with the input direction identifies a fixture. The examples are drafts for interaction testing.

| English → Thai | Thai → English | What to check |
| --- | --- | --- |
| Could we meet after lunch on Thursday? | เจอกันหลังอาหารกลางวันวันพฤหัสบดีได้ไหม? | Tap the meal, day and question particle. Compare grammar, alternatives, syllable colours and tone names. |
| Come, come! | มา มา! | The two identical words have different notes at offsets 0 and 3. |
| Hospital | โรงพยาบาล | Keep the gloss and playback. Show Reading unavailable. |
| — | ตากลม | Keep both interpretations available until the learner chooses a split. |

[Debug fixtures](../KhaoJai.Tests/SimulatedPractice.cs) pass through the [Stage 5.1](Stage-5.1.md) JSON validator and local reading projection without calling a service or accessing the response store. The simulated page omits Save sentence to avoid adding a mock response to history. Other text follows existing bundled practice, device lookup and separately confirmed plain translation. Release excludes the fixture file. The single Save lessons on this iPhone preference remains unchanged.

## Simulator evidence · 15 December 2026

The iPhone 17e simulator passed the XCUITest in a Debug arm64 build on Xcode 27.2. The test typed the English question and pressed Return, selected [lunch](../Design/Stage-5.2/english.jpg), went back, switched direction, pasted the Thai question and tapped Translate. It selected [Thursday](../Design/Stage-5.2/thai.jpg) and checked that each selection showed the correct role. It then entered [word practice](../Design/Stage-5.2/practice.jpg) and expanded [pronunciation details](../Design/Stage-5.2/detail.jpg). No recording or upload was performed.

### Synthetic audio follow-up

A second XCUITest on the same simulator exercised Listen, [Record](../Design/Stage-5.2/audio-sentenceRecord.jpg), Stop & keep, local pitch comparison, My take and confirmed discard for the [whole sentence](../Design/Stage-5.2/audio-sentence.jpg), [lunch](../Design/Stage-5.2/audio-lunchResult.jpg) and [Thursday](../Design/Stage-5.2/audio-dayResult.jpg). All three model utterances and replays reported completion. No temporary M4A remained after discard.

A temporary test build replaced microphone permission and AVAudioRecorder with a timed AVAudioFile writer supplied with local Kanya speech at 145 words per minute. It labelled synthetic takes and disabled assessment dispatch. The normal AAC reader, playback and pitch comparison ran locally. Both voices are synthetic and the curves are very similar. Gaps in the model cannot establish a learner error. This test does not verify microphone hardware, audible quality or pronunciation grading.

### Practice redesign · 16 December 2026

The [sentence and word groups](../Design/Stage-5.2/practice-overview.jpg) keep playback near the source text and separate the [word lessons](../Design/Stage-5.2/practice-writing.jpg). The colour of the romanisation indicates tone. During [pronunciation review](../Design/Stage-5.2/practice-review.jpg) each tile has a result, icon and background. The orchid outline marks the selection. The review screenshot uses fixed synthetic scores from a temporary simulator build.

| Action | Simulator evidence | Physical follow-up |
| --- | --- | --- |
| Listen | [Stop replaces Listen](../Design/Stage-5.2/practice-playing.jpg) and the speech completion callback fired | Check the first playback after cold launch and after recording, including silent mode |
| Record | [Speak now](../Design/Stage-5.2/practice-recording.jpg) appeared after capture began | Check onset and microphone routing with a real voice |
| Compare | [Local pitch](../Design/Stage-5.2/practice-compare.jpg), [pending request](../Design/Stage-5.2/practice-pending.jpg) and [word playback](../Design/Stage-5.2/practice-tools.jpg) passed with synthetic input | Verify initial consonants and perceived volume |

The temporary harness supplied local audio and a fixture in place of online assessment. No upload was made. Playback can borrow up to 110 ms before and 60 ms after an aligned word, bounded by adjacent mapped words. Analysis still uses the original range. The simulator test exercised the spinner with Reduce Motion off. VoiceOver order, larger type and Reduce Motion remain manual checks.

## Pending iPhone checks

- Try both directions offline after a cold launch. Check the exact question mark and retained original Thai. Change one word and confirm no simulated answer appears. Verify history and saved lesson counts stay unchanged with saving on and off.
- Check small screens, large text and VoiceOver. Confirm the long Thursday reading wraps, the selected word is announced and tone names remain understandable without colour.
- Try Listen, Hear and Practise word. With recording enabled, record a word, stop, compare the local pitch chart and replay My take. Discard before switching to Whole sentence. Repeat with the whole sentence and cancel any assessment prompt. Confirm no upload. Check microphone denial, interruption and background cleanup.
- Open Write for a consonant and Spelling & pronunciation for a supported syllable. Return to the same selection. Leaving the practice surface closes audio and discards temporary recordings.
- Check ordinary bundled and plain saved translations separately. Avoid approving any live requests during these checks.
