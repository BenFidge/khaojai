# Learn and write

## Local practice

Learn and More share the same alphabet. Tap a consonant to open its four-box sheet or follow a letter’s **Practise writing** link from the language guide. Group by alphabet, tone class or initial articulation. **Marks** shows sample positions with ก. Trace guides use the app’s Noto Sans Thai Looped font. Each Syncfusion Signature Pad owns its ink. The user can switch the remaining boxes to freehand, clear one box or confirm a new sheet after checking.

The device samples the visible guide and ink layers separately into two 96 × 96 masks in memory. The comparison checks how much ink follows the guide and how much of the guide the ink reaches. For freehand, translation and uniform rescaling allow for differences in placement and size. Relative width and height are retained. Empty, tiny or filled-in attempts are handled separately. No handwriting leaves the phone. There is no AI call, file export, photo capture, automatic submission or review rating.

This is a printed-shape comparison. It cannot identify a letter independently, verify stroke order, count loops reliably or grade handwriting proficiency. A teacher should review the exemplars and test the tolerances on real samples, including alternate handwritten styles. Stroke animations and paper capture remain in the [earlier single-letter prototype](../Write.html).

## English and Thai together

The sentence screen pairs the full English meaning with natural Thai text, then displays each Thai block with its English gloss in Thai order. A dictionary meaning remains available when a pronunciation guide is missing. Existing example glosses take priority. An isolated dictionary entry can show more than one possible meaning. Unknown text remains unresolved unless the user chooses a separate word lookup and approves it. The result stays in memory for the current sentence.

Grammar tiles show both languages. The learner’s selected blocks build the Thai sentence and an English word-by-word line in parallel. **Word breakdown & audio** opens the whole example before or after a practice attempt. See [simulator examples](../Design/DevFlow/index.html#breakdown). The custom example used a supplied sentence pair without a live translation call.

## Guided study

Seven How Thai works activities link the existing explanations to a question and examples. The six mouth illustrations come from [the project’s existing artwork](Articulation/index.html). The iPhone voice provides an optional example. The eleven grammar activities use bundled examples and shuffled words. Matching the target order completes an exercise. Other word orders may be valid in a different context. A completed activity indicates practice only. The app keeps a per-lesson completion flag locally without retaining the learner’s answers. Reset in More → Settings. History and spaced review are independent.

## Verification

- Unit tests cover synthetic mask comparisons, lesson coverage, alternative meanings, sentence assembly and undo.
- Simulator tests use generated touch paths. Check mixed-mode drawing, returning from Marks, checking the two populated boxes and retrying one independently.
- Physical checks still needed include real handwriting across all classes, large text, VoiceOver, reachability on compact phones, stroke accuracy and Thai expert review of the content. Do not infer these results from a simulator build.
