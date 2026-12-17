# Stage 3 · Offline Thai

## Content register

Schema 1, locale th-TH, revision 3.1. All entries inherit draft status. No language or phonetics reviewer has signed off. Use locally for development. Learner release and commercial packaging remain open. There is no approved content lane active in this build.

| Records | Origin and changes |
|---|---|
| 71 explicit readings, tone rules and script notes | KhaoJai draft based on [Verification](Verification.md), [Blueprint](Blueprint.md), [Product](Product.md) and the local script preview. The class comes from the specified spelling's first consonant for this finite set. Pronounced onset, vowel and coda are supplied separately. |
| 44 consonants, 18 teaching notes and 283 examples | [Local preview](../Reference/index.html), SHA-256 A55173A9207CC3705E3D197D704C4A3482D3B397FA9E19E1EB3070D63D1B6F99. Extracted literal data, expanded underscores, specified missing calendar and number targets, indexed each occurrence by example, sense and ordinal. |
| Ranks 1–300 and adapted vocabulary | [Shiberu Thai Word Frequency List 2026 by Shiberu](https://shiberu.app/thai-frequency-list). Source TSV SHA-256 326175C7D42F4CB594E5E11D975F3B3A26C56899053ACEF4B5E149EE5801CE0D per [source record](Reference-and-Capture.md). Mixed web, social and subtitle sources. Rates omitted, topics, glosses, examples and links added. Adapted vocabulary collection under [CC BY-SA 4.0](../Reference/LICENSE-CC-BY-SA-4.0.txt). The app includes that licence and [source notes](../Reference/th-frequency-2026-README.txt) in Licenses. |

The content asset is [Reference.tsv](../KhaoJai.Core/Reference.tsv). Run `node import-reference.mjs` inside KhaoJai.Core to rebuild from the unchanged preview. SHA-256 with LF line endings is 7DD445E5E9B6B02464F46DDC2315ED18B4B7373F69325E97C386D9D9A7BD5273. Review changes before updating the pinned checksum and revision in ThaiLibrary. The native app loads the embedded data without executing scripts. No downloaded pack or update mechanism is enabled.

## Reading boundaries

The 300 ranks do not imply 300 pronunciations. The draft readings include all seven weekday names and three meals. When a longer reading covers exactly the same spelling as a series of shorter parts, prefer the known compound. Keep competing segmentations that cross its boundary. Preserve the source offsets for every syllable, including the shared ส in พฤหัสบดี. The app can insert a visual line break at a word boundary without changing speech or assessment text. Punctuation remains in the full sentence and has no separate word button.

Pronunciation cross-checks for [พฤหัสบดี](https://en.wiktionary.org/wiki/พฤหัสบดี#Thai), [อาหารกลางวัน](https://en.wiktionary.org/wiki/อาหารกลางวัน#Thai) and [เจอ](https://en.wiktionary.org/wiki/เจอ#Thai) use Wiktionary. The learner guide and rule explanations are generated locally. These examples still need Thai review.

A contextual gloss can be available with no sound. Exact example blocks take priority. Other Thai runs use a trie with a limit of 256 UTF-16 units and up to two complete candidate paths. A choice changes only the displayed segmentation. สระ has meaning suggestions only. Unknown runs stay intact. The calculator operates on supplied evidence independently of the dictionary. Unsupported marks return a review state.

Offsets use half-open UTF-16 ranges in the original string. NFC lookup maps grapheme boundaries back to that source. Changed Thai runs are left unresolved. The current syllable fixtures use contiguous spans. No general spelling parser, contextual ranking model, shared-consonant inference, audio or automatic assessment is claimed.

## Verification

Windows checks passed on 15 December 2026 with .NET SDK 11.0.101. Debug and Release solution builds and both managed ios-arm64 app builds had zero warnings and errors. All 57 tests passed. Logs and native exit codes are in KhaoJai.Tests/obj/stage3 until cleaned. See [open device checks](Device-checks.md) for native verification.
