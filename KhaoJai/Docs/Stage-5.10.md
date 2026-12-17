# Stage 5.10 · iPhone Thai snippets

[Using the widgets](iPhone-snippets.md) · [Build instructions](../KhaoJai.Native/iOS/KhaoJaiWidget/README.md) · [Verification record](Device-checks.md)

## Offline deck

The [exporter](../KhaoJai.Native/iOS/ExportSnippets/Program.cs) takes the mixed [Stage 5.9 shuffle](../KhaoJai.Core/Snippets.cs) with seed 510. The extension receives 11 grammar notes, seven language concepts and 55 single-syllable readings. The rectangular view shows a bold Thai example above two short lines. Grammar and How Thai works use explanations keyed to each lesson target. Tone cards show effective class plus the mark or syllable type, then the calculated tone. Unmarked low-class dead syllables also show vowel length. The medium view includes the explanation. Missing or unreadable data falls back to a neutral label.

The [WidgetKit provider](../KhaoJai.Native/iOS/KhaoJaiWidget/KhaoJaiWidget.swift) schedules the current slot and remaining slots through seven more local dates. It anchors Gregorian days to 1 January 1970 to match DateOnly.DayNumber across calendar preferences. The system can defer refresh. Each entry supplies its own widgetURL.

## Navigation and privacy

The v1 URL key consists of a shelf and the lowercase UTF-8 hex of the public lesson target or written syllable. Keep these identifiers stable and unique. Only exact bundled URLs resolve. Unknown keys, extra parameters and fragments do nothing. No index, date, free text or requested operation is interpreted. The [scene delegate](../KhaoJai.App/Platforms/iOS/AppDelegate.cs) waits for a loaded shell and active window. A new pending destination replaces an earlier one. Learn and the widget share the same page factory.

A busy voice panel, recording or held clip blocks lesson navigation and asks the learner to finish first. The existing deactivation policy still stops audio and clears ephemeral input. There is no recording persistence or resume. No App Group, private history, access to learner preferences, grading, microphone action or upload is involved. Existing per-upload consent and Debug-only invitation restrictions remain in place.

## Reproducing checks

For the current configurable widgets, follow [Stage 5.11](Stage-5.11.md), including the AppIntents import.

Run the [Core tests](../KhaoJai.Tests/SnippetTests.cs) and [URL and Learn UI tests](../KhaoJai.Tests/iOS/SnippetTests.swift) against the packaged app. For the [render test](../KhaoJai.Tests/iOS/WidgetRendering.swift), include the Swift declarations from Snippet through SnippetLabel with SwiftUI and WidgetKit imports in the test target. Supply deckData as Data from the installed extension’s Snippets.json. The fixture checks the year boundary and renders both label sizes with ImageRenderer. These renders exclude system chrome and widget background. The URL test invokes the app via XCTest. Actual gallery placement, system refresh and authentication remain device checks.

