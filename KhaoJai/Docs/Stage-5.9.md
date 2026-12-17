# Stage 5.9 · Thai snippets

Open **Learn → Thai snippets** below How Thai works. Tap a fact or its action button to open the exact guided lesson or the tone calculator prefilled for that syllable. Back returns to the card within the same time slot.

- Use **Topics** to choose All topics, Grammar, How Thai works or Tone calculation. The selected topic stays on this device.
- **Quiz me** switches to a question. **Reveal** shows the explanation. A glance, a reveal and a tap all leave FSRS and lesson completion unchanged.
- **Next fact** starts with recall from yesterday and last week, then browses the remaining examples without duplicates. The labels describe the scheduled cards for those dates, even if you missed a day. Changing the topic reconstructs the rotation for that topic.
- The lead fact changes when Learn opens in a new local time slot, starting at midnight, noon and 6 pm. The app leaves a card in place while you read it.

The [rotation](../KhaoJai.Core/Snippets.cs) uses a local random seed, 11 grammar notes, seven foundation concepts and single-syllable readings with a supported tone result and no listed variant. It excludes the draft invitation course. The card saves only its seed and topic preference. It needs no network, history, recordings, upload permissions or shared cache.

[Rotation and destination tests](../KhaoJai.Tests/SnippetTests.cs) cover all filters, morning, afternoon and evening, a year boundary and exact content mapping. [iOS tests](../KhaoJai.Tests/iOS/SnippetTests.swift) cover guided lessons and the calculator. See [device checks](Device-checks.md).

This stage adds the in-app section. [Stage 5.10](Stage-5.10.md) adds the iPhone widgets.
