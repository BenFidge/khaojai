# Stage 5.11 · Personalise Thai snippets

[Using the widgets](iPhone-snippets.md) · [Build instructions](../KhaoJai.Native/iOS/KhaoJaiWidget/README.md) · [Verification](Device-checks.md)

The [Swift extension](../KhaoJai.Native/iOS/KhaoJaiWidget/KhaoJaiWidget.swift) keeps the Stage 5.10 widget kind and both families. WidgetKit owns Topic and Quiz mode for each placement through SnippetConfiguration. Both snapshot and timeline use the instance settings. All topics and Quiz mode off preserve the mixed fact schedule. A single topic selects its shuffled group by name and advances one card per slot, with a weekly shift for the seven-card group. The shuffle stays fixed across installations.

The [exporter](../KhaoJai.Native/iOS/ExportSnippets/Program.cs) and widget-opened guided lessons share [WidgetLesson](../KhaoJai.Core/WidgetLesson.cs). The lesson shows the short answer above the normal lesson body even when the exercise would otherwise hide it. Learn keeps its existing flow. Tone prompts use the existing prefilled calculator and its live rule explanation. Quiz labels omit the title, gloss, answer and rule from both the visible prompt and spoken text. The entry carries its own v1 URL in either mode. The host resolves the public key against the bundled library without consulting the clock, current widget settings or Learn preferences. See [Stage 5.10](Stage-5.10.md) for navigation and recording safeguards.

## Reproduce the simulator checks

Build the extension and host together. Compare the embedded JSON with the exporter output and check the extension App Intents metadata for SnippetConfiguration, Topic and Quiz mode. Compile [WidgetRendering.swift](../KhaoJai.Tests/iOS/WidgetRendering.swift) with AppIntents, WidgetKit, SwiftUI, the extension declarations from Snippet through SnippetLabel and deckData containing the installed Snippets.json bytes. Run testRender and the [route and Learn tests](../KhaoJai.Tests/iOS/SnippetTests.swift). ImageRenderer covers labels only. System placement, editing existing widgets after an upgrade and authentication require separate checks.

