# Stage 5.4 · Word revision

16 December 2026 · Local implementation. **More → Settings → Save words to practise** is off by default. Switching it on permits local collection after separately consented pronunciation checks. Switching it off leaves existing words available. Use **Delete revision words** to clear this queue alone. **Delete history and reviews** clears both queues.

Since [Stage 5.13](Stage-5.13.md), new words await individual approval. Open **Learn → Word revision** and approve a word to start scheduling. Try saying the Thai word from its English meaning before revealing it. Listen, repeat and optionally record for local pitch comparison. The revision exercise does not send takes for analysis. Online model speech still requires its own confirmation. Reveal without attempting, skip or practise freely without changing the schedule. After unaided recall, rate the first attempt with Again, Hard, Good or Easy. Again is due in ten minutes.

## Selection and storage

- A physical recorder take and an Azure Speech response without insertions are required. Only the successful Azure adapter sets the new response flag. Older API responses still show feedback but cannot populate revision. The API change has not been deployed.
- Skip simulated or uncertain lessons, unclear or missing scores, ambiguous alignments, unknown readings, variants and unresolved tone rules. Require a voiced aligned Try again segment for every occurrence. Count repeated words once per take. A pitch cue alone never creates a card. The bundled guides remain drafts awaiting Thai review. This is a suggestion to practise, not a diagnosis.
- The private history database keeps a separate word namespace with the bundled meaning, Thai word, retry count and ordinary review data. No recording, transcript of the source sentence, score or pitch trace is added to storage or a shared cache. Subsequent retries increment the count without grading or moving the due date. Suspension blocks collection for that card. Deletion allows later re-entry.

## Verification

Windows Debug and Release solution builds completed with zero warnings and errors. All 153 tests passed, none skipped, including two isolated local Azurite tests. [Revision tests](../KhaoJai.Tests/RevisionTests.cs) use disposable databases only. Build and test logs and native exit codes are under KhaoJai.Tests/obj/stage54-*.

- **Simulator pending** · Check Learn, Settings, empty state, accessibility and offline navigation. Use only a disposable test store for populated UI checks. Confirm the Stage 5.3 invitation checklist independently.
- **Physical iPhone pending** · Check microphone capture and audible playback, the Stage 5.2 audio fixes, cancellation and discard, offline word recall and persistence after relaunch. End-to-end collection needs the updated API and separately authorised real speech use. Confirm that declining upload saves nothing, a qualifying retry adds one word, and suspension, deletion and privacy controls work.

