# Stage 5.7 · Build a Thai invitation

See [Stage 5.8](Stage-5.8.md) for the later Debug-only invitation review and local progress tracking.

In Debug, choose **Home → Sample lesson → Build the sentence**. The builder starts from the current invitation, including any changes made in the [Stage 5.3 editor](Stage-5.3.md). **Source sentence** shows that starting pair during each task. Back returns to the lesson. Draft Thai examples and grading rules await Thai review.

1. Rebuild the original from Thai words. Tap a choice to append it. Tap a placed word to return it. Drag a word onto another to insert before it, or onto the end to append.
2. Change the meal. Choose among three meals.
3. Return to the original meal and change the day. Choose among three dates.
4. Combine the new day and meal for the first time in this set.
5. Switch before and after. Type the invitation without blocks. Use **Hint** for English glosses in sentence order if needed.

The [checker](../KhaoJai.Tests/Construction.cs) compares against the local invitation patterns. It accepts spaces and an optional trailing question mark, weekdays first or after the meal, and polite endings where the generated English question matches. Relative dates follow the source pattern at the start. Feedback explains the action, time link, day or question ending. This exercise covers a finite set of examples and cannot judge arbitrary Thai paraphrases.

Correct answers use the accepted wording for [device playback](Stage-5.6.md), including a changed word order or ending. Speed and repeat remain available. The builder offers no recording, network, history, review scheduling or cache writes. Typed answers stay in the page session. The existing source lesson retains its consent controls.

## Verification

[Construction tests](../KhaoJai.Tests/ConstructionTests.cs) exercise courses from all 270 invitations, substitution choices, alternatives, incorrect plans and ordering. See [device checks](Device-checks.md) for simulator results and outstanding manual checks.
