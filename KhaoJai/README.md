# KhaoJai · เข้าใจ

**Understand Thai.** A personal iPhone companion for real conversations, tone memory, reading and handwriting. The local solution includes an iPhone-first MAUI foundation and the Aspire backend.

## First steps

On the first ordinary launch, try the five-screen Similan tour. Tap a word, follow the pitch, explore the spelling of ไหน and practise recall. Skip opens Home. Explore the sentence opens the sample in Explore. Replay first steps is at the bottom of Home. The tour keeps only its local dismissal flag. Swipe left and right or use the buttons. No ratings, history, recordings or provider calls are made by the tour. Capture shortcuts bypass it without marking it complete.

## Stage 5 · Learn and write

Open **Learn → Alphabet & writing** and choose any of the 44 consonants. Use **Trace** or **Freehand** in up to four boxes. Switching modes affects empty boxes. **Marks** opens the quick reference without clearing the sheet. **Check sheet** compares each attempt locally with the selected printed letter. Tap a result for a suggestion or the curved arrow to clear only that attempt. Leaving the sheet discards the ink.

**How Thai works** offers seven short lessons. **Grammar** has eleven sentence-building exercises. **Sounds & vowels** compares six mouth positions, with playback from the iPhone Thai voice. Completion stays on the device and can be reset under **More → Settings**. [Scope and checks](Docs/Learn-and-write.md).

## Essential words

Open **Learn → Essential words** or **More → Essential words**. Browse by topic or switch to a frequency range. Search in English or Thai, then open a word and tap an example to practise it. **More → Thai language guide** contains spelling, tone and grammar references.

## Stage 4 · Connected practice

From Home tap the **microphone** or use the Speak sample. Save a pair explicitly, then open **History & due reviews** in Learn to approve it. See [connected practice](Docs/Connected.md) for microphone use, Azure safeguards, review rules and limitations. The [Azure pilot](Docs/Azure-pilot.md) supports approved devices. Open **More → Usage & costs** for the shared allowance. The device ID appears if approval is required. **More → Settings** manages microphone access, online features, pronunciation checks and local data.

## Avoiding repeat AI requests

Home uses bundled examples first. To reuse typed translations in either direction, turn on **More → Settings → Save lessons on this iPhone** once. A repeat of the exact text checks the [local translation cache](Docs/Blueprint.md#lesson-response-cache) before any request to send the text online. Word breakdowns are rebuilt locally. Turning this off clears cached answers and leaves bookmarked history alone.

## Stage 3 · Offline Thai language engine

- Open **Reference** from Explore or Learn. Search Thai or English, browse ranks and everyday topics, or choose a script and grammar chapter. Open an example and tap its blocks. Try เห็น in จากที่นี่มองเห็นทะเล. Back restores the shelf.
- From Explore, choose ไหน and **Explore spelling and sounds**. Open the rule, compare ห with the spoken onset /n/, and change the effective class in the calculator. Learn cycles through meaning-first prompts. Feedback is local practice with no grading history.
- From Home choose **Listen to Thai**, type ไปไป, ตากลม or สระ and check offline. The original stays editable on Home until deactivation. Unknown or ambiguous readings stay open. **How do I say…?** checks all 283 bundled English examples. Try “What is this?” with punctuation.

The [engine and pack notes](Docs/Language-engine.md) describe the draft coverage, provenance and limitations. These stages are separate from the pilot milestones in Verification.

## Stage 2 · Similan design system

[Device checklist](Docs/Device-checks.md) tracks the open Mac and iPhone checks for all stages.

[Similan Orchid](Design/Similan-orchid.png) is the selected colour study. [Similan resources](KhaoJai.App/Resources/Similan.xaml) define colours, typography, page spacing and control styles. The icon, launch screen and Home header share the [First Letter](Design/Launch/c.svg) mark. Home adjusts the lagoon to the headline height. Explore marks the selected word, Speak describes the pitch curve in text and Learn announces feedback. Reduce Transparency switches panels to solid white when the app activates. Reduce Motion disables the feedback fade.

The Windows tests check navigation targets, heading presence, launch configuration and solid colour contrast. They cannot measure rendered contrast over artwork or confirm VoiceOver behaviour.

## Stage 1 · Application foundation

Open [KhaoJai.slnx](KhaoJai.slnx) with .NET 11 and the MAUI iOS workload. Choose **KhaoJai.App** for the iPhone client. The sample works independently of Aspire. iOS 18, portrait and the bundle identifiers are provisional. A Mac with compatible Xcode is needed to launch iOS and verify the extension.

Syncfusion MAUI Charts 35.1.46 uses a native licence file at `%LOCALAPPDATA%\KhaoJai\SyncfusionLicenseKey`. For another build machine set `NativeLicenseFile` to an absolute path outside the checkout containing just the native key. The build embeds it as an app resource. Treat binaries as licensed artifacts. Startup reports a missing or empty file without displaying its contents. Never pass the value on a command line.

Run `dotnet build KhaoJai.slnx`, `dotnet test KhaoJai.Tests` and `dotnet build KhaoJai.slnx -c Release` from this folder. Windows compilation does not validate a signed app. The .NET 10 health DTO mirrors the existing Functions response. The backend remains independent.

1. On Home, enter “Where are you going tomorrow?” or choose **Listen to Thai** and type พรุ่งนี้ไปไหนครับ. **Check offline** opens the same sentence as **Explore sentence**. See Stage 3 for additional offline Thai input. The field clears on deactivation.
2. Tap each of the four groups in Explore. Open the rising tone guide for ไหน, then test recall in Learn. The curve is illustrative. The draft needs Thai review.
3. Add the example to the shortlist, relaunch and remove it in Learn. Only its stable ID goes into SQLite. The shortlist remains separate from approved reviews.
4. Try both app icon shortcuts from cold and warm states. See [WidgetKit setup](KhaoJai.Native/iOS/KhaoJaiWidget/README.md) for the optional Swift target.

The Similan palette, lagoon, Manrope and Noto Sans Thai Looped subsets, waves and Lucide tab icons come from the original design assets. The font files were converted from the board to static TrueType at weight 600. The app uses native Shell tabs and includes the design licences.

This foundation precedes the personal pilot in [Verification](Docs/Verification.md). Device checks still include signed startup, Syncfusion licensing and trimming, VoiceOver, large type, Thai rendering, snapshot privacy, file protection, offline relaunch and widget routing.

## Run the local backend

Open [KhaoJai.slnx](KhaoJai.slnx) in Visual Studio and set KhaoJai.AppHost as the startup project. Start Docker Desktop first. The backend targets .NET 10 and needs Azure Functions Core Tools v4. No Azure subscription or model keys are required for this local run.

From the solution directory, the equivalent command is `dotnet run --project KhaoJai.AppHost`. Open the dashboard URL printed by the host. Select the **api** HTTP endpoint and append `/api/health`. Expect HTTP 200 and `{"status":"healthy"}`. Ports are assigned per run. Stop the AppHost to shut down the local services.

Aspire manages the isolated Functions worker and its development storage in Azurite. The emulator is disposable. The health probe works independently of the disabled pilot routes.

## Start here

| Document | What it answers |
|---|---|
| [Product specification](Docs/Product.md) | What should the learner see and be able to do? |
| [Specification status and roadmap](Docs/Specification-status.md) | Which requirements work today, what is tested and what remains? |
| [Evidence and content decisions](Docs/Research.md) | Which teaching choices are supported, what should be tested, and which resources can be evaluated? |
| [Technical blueprint](Docs/Blueprint.md) | How do MAUI, Thai analysis, visual feedback, FSRS, Azure and iOS fit together? |
| [Delivery and verification](Docs/Verification.md) | What ships first, which examples must work and how will quality be judged? |

## Explore locally

- [Thai reference](Reference/index.html) · First 300 ranked entries, everyday groups, sentence examples and script reference. [Reference and iPhone capture requirements](Docs/Reference-and-Capture.md).

- [Mouth and tongue atlas](Docs/Articulation/index.html) · Filter six original side views by consonant stops or long vowels. Open the HTML file in a browser with its SVG siblings in place.
- [Handwriting demo](Write.html) · Watch, trace, write and photograph ก. The photo check is experimental and limited to one symbol.
- [Similan board](03-Similan.png) · [Visual decisions](Design/Similan.md) · [All five concepts](Design/Boards.html).

![Six original teaching sketches showing lip closure, front and back tongue contact and three long vowel shapes](Docs/Articulation/Overview.png)

## Decision record · 15 December 2026

- Develop in C# and .NET MAUI for iPhone with native extensions. Use Azure first and validate Thai speech independently.
- Keep quick capture and open-ended study available from day one. Prioritise first-attempt tone recall.
- Keep personal history local. The learner approves the study shortlist. Lock Screen display requires separate permission.
- The atlas is a teaching design draft. Its examples need phonetics review. The next development milestone is a small reviewed lesson pack and signed device feasibility tests.

