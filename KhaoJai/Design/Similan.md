# KhaoJai · Similan

Concept 03 with [Orchid accents](Similan-orchid.png) is the selected light design. [View the four screens](../03-Similan.png) or open the [gallery](Boards.html#similan). The other concepts are reference material. Dark mode remains undecided.

## Learn and write

[See the Learn dashboard, alphabet, writing sheet and guided lessons](DevFlow/index.html#learn). Pale letter shapes on the sheet are tracing guides. Individual boxes keep their selected mode until cleared.

## Native screens

[View the latest DevFlow captures](DevFlow/index.html#practice) for [sentence review](DevFlow/Sentence-review.jpg), [More](DevFlow/More.jpg) and [Settings](DevFlow/Settings.jpg). The example uses simulated pronunciation results. The simulator check switched online features off, relaunched the app and restored the setting. The [word library](DevFlow/index.html#words) groups English headings by topic and opens sentence practice with the chosen Thai form highlighted. [Search](DevFlow/Word-search.jpg) matches alternate English meanings and examples. The earlier comparisons for Home, Explore, Speak and Learn remain below the new screens.

The app uses the native iOS tab bar. Home opens Reference, Practice or offline lookup. A blank lookup opens the example sentence. The microphone shortcut opens Practice without starting a recording. The pitch curve is illustrative and the recall counter tracks position in the exercise.

For local DevFlow capture on the Mac, opt in with `-c Debug -r iossimulator-arm64 -p:KhaoJaiDevFlow=true` on the app build. The agent is excluded from device and Release builds. Use only sample data during capture.

## Visual reference for MAUI

- Use the lower-left lagoon artwork in [andaman.png](andaman.png). Keep the boat visible to the right of the headline. Darken the water behind white type and fade it into the pale background below the capture panel. The scene is AI-generated.
- On learning screens, soften the artwork to 36% opacity and keep Thai text on quiet surfaces.
- Use orchid #80519A for primary actions, selected word outlines and tone feedback. Use lavender #F1E2F9 for selected words, review choices and the Home example. Use the [First Letter icon](Launch/c.svg) and [wordmark](Launch/c-splash.svg) on launch navy #072F42. Keep deep teal #005E58 for navigation and the model pitch line, #073C40 for text, #406666 for secondary text, #E3F6F2 for the background and #D6F4ED for highlights. White panels use 85% opacity, or 70% for home capture.
- Use Manrope for English, Noto Sans Thai Looped for Thai and Lucide icons. Preserve room for stacked vowels and tone marks.
- At the 390 × 844 reference size, use 19 pt side margins, 30 pt panel corners and a floating four-tab bar. Respect safe areas and allow content to scroll above the bar at larger text sizes.

## Screens

Home prioritises text, camera and microphone capture. Explore connects individual words to tone rules. Speak compares model and learner pitch using solid and dashed lines. Learn separates vocabulary recall from tone recall. The scores and curves are illustrative.

## Thai handwriting

Show the Thai consonant name, its learner-friendly spelling and its example word’s meaning in every mode, as in ก ไก่ · Gor Gai · Chicken.

[Try the single-letter writing prototype](../Write.html). The planned entry points are Learn → Writing Thai and a Write action on each symbol in Explore. Keep writing mastery separate from reading, vocabulary and tone recall.

- Watch the pen move along a reviewed path for each stroke. Show start points, direction, pen lifts, replay and speed controls. Begin with standard looped handwriting and later introduce natural variants. The current example is ก. Its start follows the [ThaiABC writing guide](https://thaiabc.app/blog/how-to-write-thai).
- Trace, then write on a blank guide from memory. Use touch samples to check direction, sequence and placement. Offer one specific correction per attempt.
- Photograph a paper attempt or choose an image. Preview the detected ink locally. Ask for another image when the sample is unclear. Compare only visible features. Never infer movement or stroke order from a still photo.
- Extend reviewed exemplars to the 44 consonants, vowels, tone marks, other common marks and Thai numerals. Practise placement above, below, before and after consonants, then combine symbols into familiar words and sentences. Validate examples and feedback with Thai handwriting teachers before using results for mastery.
- The prototype checks a single dark ก on plain paper using rough proportions. It does not recognise letters. Validate with real paper samples, variable lighting, tilted photos and iPhone camera capture before expanding the checker.
