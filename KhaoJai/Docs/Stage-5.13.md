# Stage 5.13 · Learner-selected review

16 December 2026 · Native Similan Orchid, local storage only

## Using the existing screens

Save a sentence and open **Home → History**. **Learn → Word revision** uses the same controls for eligible pronunciation retries. **More → Settings → Save words to practise** defaults off. Turning it on allows collection after a separately authorised check. It never enrols a word. Turning it off keeps the deck.

- **Approve for review** makes just that version eligible for its first recall prompt. **Postpone** keeps it on hold in the searchable list until you approve or dismiss it. There is no automatic return date.
- **Dismiss this version** leaves it searchable for practice and suppresses repeat suggestions. **Edit meaning or Thai** creates a pending replacement and permanently retires the old version with its ratings intact. A blank, unchanged or already saved pair cannot replace another card.
- **Suspend** pauses an active card. **Resume** restores the original schedule, including an overdue date. **Delete** removes that version, its sources, decision and ratings. If you save it again it starts pending. Corrections and old versions can be deleted separately.
- **Suggestion limit** applies across both lists. Choose 0, 4, 8 (default), 12 or 16. The limit controls highlighted suggestions. All saved items remain searchable.
- **Daily practice** still selects up to five active due words. History handles sentence reviews. Only rate after an unaided first try. Practice, skips, retries and decisions never grade an attempt. Again retains its ten-minute interval. The separate Daily Thai Challenge and ToneRecall calculator are unchanged.

## Data and ranking

[StudyHistory](../KhaoJai.Infrastructure/StudyHistory.cs) upgrades history.db from version 1 to 2 inside the same transaction as the first operation. Existing IDs, visit counts, rating events and FSRS values stay in place. State 0 becomes pending. Active and suspended keep their numeric values. Legacy rows get one undated source each. Missing encounter times are never inferred. A newer schema is refused.

A source links to a precise card version by foreign key. The exact trimmed Thai and English pair identifies the sense, including written particles. The existing local deck distinguishes sentence from word recall. Both use English → Thai prompts regardless of capture direction. Identical text with different unwritten registers is not distinguished. New saves record an encounter ID, capture mode and time. Repeated taps in one view share an ID. Pronunciation retains only the eligible word pair, retry event and date alongside the usual counts and decisions. No source sentence, audio, analysis score or trace accompanies a retry. An edit links to its predecessor without copying encounters or attempts. Deleting the predecessor clears that link.

[Suggestions](../KhaoJai.Infrastructure/Suggestions.cs) ranks pending versions using distinct saves or retry checks in the past 30 days, reuse of exact Thai/gloss blocks in bundled examples, recent Again ratings for matching active words and the number of unfamiliar blocks. Each suggestion explains its strongest signal. Unknown sentences receive no easy-vocabulary bonus. This approximates transfer from bundled examples. It does not infer a spoken error or a grammatical pattern from a private sentence.

Changes check the version revision, ratings check the prior schedule and unique attempt ID, and SQLite commits schedule and attempt together. Competing stale writes cannot revive a dismissal or double-grade an answer. Settings can clear just words or both decks.

## Evidence

Windows Debug and Release builds passed and all 218 automated tests passed with isolated Azurite. The final Debug build on the iPhone 17e simulator (iOS 26.5) reported one unidentified warning. The review XCTest passed with no failures, including practice without grading, rating, suspension, correction, dismissal across relaunch and deletion. Word revision opened empty. Synthetic database tests covered eligible retry words and their decisions. The disposable simulator was removed and its absence verified.

See [Device checks](Device-checks.md), [SelectionTests](../KhaoJai.Tests/SelectionTests.cs), [RevisionTests](../KhaoJai.Tests/RevisionTests.cs) and [testSelectedReview](../KhaoJai.Tests/iOS/SnippetTests.swift). No physical device, signing, live provider or deployment is required for the disposable database suite. Physical speech and usability checks remain separate.
