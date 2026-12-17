# Stage 5.3 · Change an invitation

16 December 2026 · Local Debug feature. Start with **Home → Sample lesson** or an exact supported invitation in either direction. Use **Day**, **Meal**, **Time** or **Style**. Selecting a word also exposes the relevant change action in its grammar panel. **Restore original** returns to the invitation that opened the screen, including any Thai polite ending.

| Choice | Examples |
| --- | --- |
| Day | Seven weekdays, tomorrow or next week |
| Meal | Breakfast, lunch or dinner |
| Time | Before or after the meal |
| Style | Everyday, casual, polite with ครับ or คะ, or more formal with พบกัน |

The 270 examples are defined in [Invitation.cs](../KhaoJai.Tests/Invitation.cs). English questions shared by several polite endings open with the everyday form. Thai input preserves the chosen ending. The casual Thursday example uses วันพฤหัส. Other casual examples use a direct ไหม invitation. Relative dates move to the start in Thai. These are draft teaching examples awaiting Thai review.

The [editor](../KhaoJai.App/Controls/InvitationControls.cs) validates each changed pair through the existing sentence contract, restores focus by role, and returns playback to the complete sentence. A pending audio operation, recording or retained take blocks changes. Discard explicitly to switch. The editor has no network, history or cache writes. The existing online voice and optional assessment still require their own confirmation. Release excludes the example generator and editor. The two additional local readings, วันพฤหัส and สัปดาห์หน้า, are part of the shared reading pack.

## Windows checks

Debug and Release builds succeeded with zero warnings. All 141 tests passed with local Azurite and no skips. [Invitation tests](../KhaoJai.Tests/InvitationTests.cs) cover every pair, exact reconstruction, grammar placement, reading spans, choices and reversal. The Windows app assemblies were checked for Debug-only simulation and editor symbols.

## Pending on iOS

- Open the sample. Change Thursday to Friday, lunch to dinner and after to before. Expect “Could we meet before dinner on Friday?” and เจอกันก่อนอาหารเย็นวันศุกร์ได้ไหม?
- Choose the polite คะ ending, then tomorrow. Check พรุ่งนี้เจอกันก่อนอาหารเย็นได้ไหมคะ? and the selected date’s explanation. Listen to the new sentence, then practise the changed word.
- Start from Thai with ครับ. Change the style, cancel a second change, then restore the original. Check Thai spelling, particles, word selection and playback after each step.
- Try a change during recording and with a retained take. The target must stay fixed. Confirm discard, change the sentence and check that previous feedback is gone.
- Check the longest labels, action sheet cancellation, Dynamic Type, VoiceOver, Reduce Motion and offline relaunch on iPhone.
