# Stage 5.16 · Expand reliable learning

**16 December 2026 · Local personal pilot. No content or feedback approved for learner release.**

## Try the changes

1. Open Essential words from Learn or Explore. Choose First 100 and search **see**. Open เห็น and an example. The source below the sentence identifies the revision, example and block. Sources & rights opens the guide with the upstream ranking and bundled adaptation hashes. Back returns through the sentence and examples to the same list.
2. In Debug, compare มอง and เห็น within จากที่นี่มองเห็นทะเล. Each link focuses the requested occurrence. Other comparisons use ดู, เจอ, พบ, ผม as speaker or hair, ยังไง and อย่างไร, and ไป and มา. The two senses of เจอ include meeting someone and finding keys. Keep glosses tied to the selected example.
3. In Debug, open Home → Dictate or edit → Use example → Explore text → Build a question. Tap blocks or type a question. Move a block left, remove it by position, or swap a final polite particle. Editing the field switches to free text. Compare the familiar form and the two polite endings. Switch to today and type without tiles. Compare going away with coming towards the speaker. Back preserves the question. Discard any active practice take before opening the exercise.
4. In practice, Speed applies to device speech and My take. The pitch overlay describes separately centred traces and gaps. Replay is descriptive. There is no new score. Speak opens Sounds & vowels. Debug pairs each of six static diagrams with an onset or vowel and IPA. Open a supported syllable through spelling and sound to jump to the matching role. Final stops never link to an onset diagram.
5. In writing, Freehand hides the header glyph and existing trace backgrounds. Check sheet restores the model for comparison. Release offers self-comparison. Debug retains experimental shape hints. There is no stroke-order claim or approved Watch sequence.

## Content and review

[Reference.tsv](../KhaoJai.Core/Reference.tsv) revision th-TH/3.2 freezes 283 example IDs, 1,228 occurrences, 571 forms, 300 ranks and 44 letters. The stable example IDs replace Thai text as library keys. Keep them attached to the same concepts across edits. The [prototype checker](../KhaoJai.Core/import-reference.mjs) now refuses silent renumbering or replacement. Run `node import-reference.mjs` in KhaoJai.Core to compare the initial migration with the offline prototype. After editorial changes reconcile any differences manually. Preserve the [attribution and original download record](Reference-and-Capture.md), [source notes](../Reference/th-frequency-2026-README.txt) and [licence](../Reference/LICENSE-CC-BY-SA-4.0.txt). The bundled reference and sense snapshot were checked locally. The upstream download was not repeated.

[SourceRoute](../KhaoJai.Core/LearningPack.cs) binds an occurrence to the exact pack digest, revision, example ID and zero-based block. The displayed block is one-based. [SenseSnapshot.tsv](../KhaoJai.Core/SenseSnapshot.tsv) assigns 674 opaque draft IDs to the original form/gloss groups. The labels preserve the initial groupings and still need fluent review. Preserve the IDs through wording edits. Update both TSVs together, reconcile splits or merges by hand and repin both hashes. The snapshot must reconstruct the exact base digest. Every route also checks the sense ID and snapshot digest. Legacy routes without those fields fail closed.

A missing or altered base resource falls back to the verified snapshot. A damaged snapshot with an intact base disables sense links. With neither resource verified the startup guard presents an update message before creating the study shell. [Recovery tests](../KhaoJai.Tests/PackRecoveryTests.cs) exercise the data checks in memory. [Selection tests](../KhaoJai.Tests/SelectionTests.cs) interrupt a synthetic v2 upgrade, check that attempts survive rollback and retry through v3. Signed pack delivery and physical upgrades remain open.

A changed pack requires a new review. ReviewSignoff scopes evidence to that source, purpose and asset revision. Record the rights reference, fluent reviewer, relevant specialist, review date and correction history. The register is empty. Test signoffs never enter it. Existing personal reference material remains draft. A signoff alone does not enable a Debug-only feature. Licence and correction references are required alongside the reviewer fields. Verify the underlying records independently before distribution.

| Review unit | Required decision |
|---|---|
| Context 022/128, 006/007, 032/033/010/055/131, 003/062 | Check meaning, selection, natural usage and return for each focus. Review spelling examples 243/244 as possible fragments. |
| Construction 003 with today or tomorrow | Check all six combinations and social intent. The reusable matcher accepts whitespace between intact blocks. Unknown alternatives get no grade. No spoken assessment, adaptive promotion or scheduled review follows. |
| S2 | Check voice rights, actual slow self-replay, alignment, noise, clipping, whispers, pitch gaps and speaker diversity against [Verification](Verification.md). |
| S3 | Review onset ปา ตา กา and vowel ปี ปา ปู separately. Manual steps divide the existing tips and use the accessibility status label. Verify Reduce Motion and VoiceOver on a phone. Timed phases, airflow, specialist approval and approved recordings remain open. |
| W1 | Review ก and น with a teacher. [Debug playback](../KhaoJai.Core/InkPlayback.cs) interpolates synthetic pen samples at 1×, ½× and ¼× without drawing across lifts. No letter path is supplied. Watch stays pending. Teacher-approved timing, directions, acceptable variants, paper capture and held-out writer validation remain open. |

## Local follow-up

Windows builds were clean. Isolated Azurite passed 256 Debug and 253 Release with no failures or skips. The final iPhone 17e simulator Debug build passed eleven native tests at XXX Large, including unaided typed input with a synthetic answer. Two additional altered-resource tests passed after a clean rebuild of the double-damage case. The unsigned Release build succeeded but the loader terminated it with CODESIGNING 2. No Release UI pass. The disposable simulator was deleted and its absence verified.

All [open Stage 5.15 checks](Device-checks.md) carry forward. Keep signed fresh and upgraded phone trials, both language directions, airplane mode, permissions, real speech and replay, storage privacy, recovery and interruptions, every direct entry route and timing, accessibility, rights, fluent and specialist reviews, baseline, genuine first attempts and 7/30-day recall and transfer open. No learner approval or release readiness follows.

## Evidence boundary

[LearningPackTests](../KhaoJai.Tests/LearningPackTests.cs) checks every occurrence, stale links, review scope, exact role mapping, comparisons and typed variants. Native tokenization of an unsupported run provides selectable spans only. Unread parts have no isolated model. Saturated, non-finite or insufficient signals abstain. Gaps prevent a movement comparison. The speed selection also applies to replayable word excerpts. [CheckLearningBuild.ps1](../KhaoJai.Tests/CheckLearningBuild.ps1) inspects Windows-built assembly metadata after both configurations build. Release excludes the linked test fixtures, construction pages and draft comparison data. The test project itself still compiles its own fixtures. See [Device checks](Device-checks.md) for the tested revisions, remaining signed-phone checks and human gates. No change to FSRS, selection, challenge scoring or planned recall.

[Everyday Thai follow-up](Stages-5.17-9.md) reran the pilot, capture, construction, library, selected review, writing and planned recall routes. [Device checks](Device-checks.md) records the exact builds and open signed and human gates. The local follow-up does not close this stage.
