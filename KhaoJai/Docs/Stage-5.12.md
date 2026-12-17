# Stage 5.12 · Daily Thai Challenge

Open **Learn → Daily Thai Challenge** for about a minute of offline practice. Each local day has two tone calculations, two grammar questions and one How Thai works check. Choose one answer to reveal the rule or explanation. **Open lesson** takes you to that exact topic. **Open tone calculator** starts with the spelling’s inputs selected. Back returns to the explanation.

Leave at any point. **Resume challenge** continues at the first unanswered question. After five answers, **View results** shows the total and topic scores. **Review mistakes** asks the missed questions again. **Practise again** starts another round. **Practise by topic** on Learn lets you choose a five-question set. These extra rounds and [widget follow-ups](iPhone-snippets.md) leave the daily score intact.

## How selection and storage work

[ThaiChallenge](../KhaoJai.Core/ThaiChallenge.cs) uses bundled snippet URLs as stable IDs. Tone questions omit glosses and guides. Grammar uses short prompts with curated alternatives. How Thai works reuses the course concept checks. The date seeds selection and choice order. The previous daily deck is avoided first. Within each topic a lower accuracy estimate and more time since the last attempt increase priority, so missed items can return after a break.

[ChallengePage](../KhaoJai.App/ChallengePage.cs) saves the day, deck, first responses and per-item attempts, correct counts and last day in app preferences under `challenge.v1`. Only a valid answer at the current position advances the daily round. A stale question from yesterday reloads the current day on submission. Practice stays in memory. **Settings → Reset Thai challenges** clears the saved challenge data. Guided progress, Learn snippet preferences and word scheduling are independent. No widget configuration, shared storage, network request, recording or learner export is needed.

## Verification

See [Device checks](Device-checks.md), [core tests](../KhaoJai.Tests/ThaiChallengeTests.cs) and [iOS tests](../KhaoJai.Tests/iOS/SnippetTests.swift). On a fresh simulator run testChallenge before changing daily progress. Widget checks use direct URLs. Actual placements and unlock need separate checks.
