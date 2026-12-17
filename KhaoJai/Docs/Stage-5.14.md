# Stage 5.14 · Planned recall

Open **Learn → Daily practice → Planned recall**. Choose a familiar English meaning. The five bundled words cover the five tones. Each starts a separate local plan, even with an empty revision deck. No new tab, recording, permission prompt or connected service is involved.

1. Say the word once. Report any intervening exposure, including practice elsewhere. Choose the first response before seeing the Thai, guide or tone.
2. After an unaided response, optionally judge word meaning and spoken tone separately. Leave either blank or choose Unsure. Done without rating leaves the response unscored. Hints, repeats, retries, refusals, unclear meaning and poor audio allow comparison only. Skip closes the check without revealing.
3. Return on the displayed UTC dates. **My self-reviews** shows correct counts out of scored first responses and last practice. Totals include initial checks. The 7- and 30-day rows separate exposure groups. Empty samples say “No attempts yet”. These are learner reports. Nobody heard or verified the response.

## What the app can establish

[PlannedRecall.cs](../KhaoJai.App/PlannedRecall.cs) uses the existing Daily practice surface. [RecallHistory.cs](../KhaoJai.Infrastructure/RecallHistory.cs) stores a random check ID, bundled Thai key, UTC baseline day, delay, exposure flag, first response category and two nullable judgements. The source is fixed to Learner in [RecallTrial.cs](../KhaoJai.Core/RecallTrial.cs). It calls [ToneRecall.Measure](../KhaoJai.Core/ToneRecall.cs) separately for each skill and exposure group. A wrong tone and right word can coexist. Repeating correctly never replaces the miss. Reading, tone-label choices, widget views, challenge scores, pronunciation signals and FSRS grades cannot supply a judgement.

The initial reveal establishes the baseline and creates both later checks in the same transaction. An initial skip or missed start creates no follow-ups. A day-seven reveal counts as exposure for day 30. A skip alone does not. Saved encounters, matching history lists, revision ratings and Daily word reveals conservatively flag matching text in open plans. A list may include offscreen words. Other surfaces and outside practice rely on the learner’s disclosure. “No reported exposure” cannot prove isolation.

UTC calendar days stay fixed across offset changes. Checks expire on the next read or response after their day. They never become overdue work or failures. Returning the clock cannot reopen a closed check. A wrong device date can expire checks early. Each target has one series until reset. An interrupted prompt is available again that day until the response commits. After commit, restart cannot offer another first try. An interrupted optional review remains unrated. SQLite transactions and conditional writes protect against duplicates and stale review saves.

History schema 3 adds an empty table transactionally. No old rating, encounter or challenge becomes recall evidence. **Settings → Delete planned recall** withdraws participation and deletes these plans and results. **Delete history and reviews** includes them. Deleting revision words alone leaves the separate bundled plans intact. No raw speech or private sentence is copied to this table.

## Evidence and limits

[PlannedRecallTests.cs](../KhaoJai.Tests/PlannedRecallTests.cs) uses disposable databases, synthetic dates and competing connections. [SelectionTests.cs](../KhaoJai.Tests/SelectionTests.cs) covers older schema upgrades, rollback and future versions. See [Device checks](Device-checks.md) for execution evidence. Real delayed recall, fluent review, validated speech scoring and signed-device privacy remain unverified. The five examples do not establish a learning outcome.
