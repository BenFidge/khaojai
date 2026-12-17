---
target: .
total_score: 12
max_score: 20
p0_count: 0
p1_count: 3
p2_count: 6
p3_count: 0
target_identity: "file:D:\\Projects\\Thai App"
timestamp: 2026-12-17T02-55-36Z
slug: project
---
# KhaoJai iPhone audit · 17 December 2026

| Dimension | Score | Key finding |
|---|---:|---|
| Accessibility | 2/4 | The first recall answer is exposed visually and to VoiceOver |
| Performance | 2/4 | History builds the entire matching deck per edit |
| Appearance & Theming | 2/4 | Forced light appearance and duplicated colours |
| Platform Conformance | 3/4 | Practice replaces History in place |
| Adaptivity | 3/4 | Writing and usage layouts have limited room to grow |
| **Total** | **12/20** | **Acceptable · significant work needed** |

## Platform conformance verdict

**Pass.** Native Shell tabs, stack navigation, switches, alerts and safe areas support familiar iPhone behaviour. History's in-place practice transition is the clearest navigation exception.

## Executive summary

Nine findings across the iPhone client. P0 0 · P1 3 · P2 6 · P3 0. Protect unaided recall, improve trace visibility and identify destructive actions first.

Source audit of the shared MAUI styles, five tabs and selected detail flows. Paths below start at KhaoJai/KhaoJai.App. All 19 SimilanTests passed on Windows, zero skipped. Static tests cover navigation, selected accessible names and solid text pairs. No new simulator or device run. Layout and timing risks require measurement. iPhone portrait is the declared scope (Platforms/iOS/Info.plist lines 26–31). Tablet and landscape support were excluded.

## Detailed findings by severity

### P1 · Major

1. **Learn reveals the first tone answer · Accessibility · $impeccable harden**
   
   LessonViewModel.cs lines 47–52 and 118–126, LearnPage.xaml lines 70–89, Controls/ToneCard.xaml lines 18–24. On entry through the Learn command, the first prompt is “Where · asking a destination”. Before the learner answers, the following card shows ไหน, where and rising tone. Its button also announces the pairing. This compromises independent practice and violates the product's hidden-answer rule. Suppress matching clues in both trees until explicit reveal or use a different example. Check the initial prompt and the wrap from the final word. This finding concerns Learn practice only.

2. **Tracing guide lacks contrast · Accessibility · $impeccable colorize**
   
   WritingPage.cs lines 131–143. The essential trace model (#B2DDD6 on #FFFFFF) has a relative luminance contrast ratio of 1.48:1. Learners with low vision may lose loops and stroke turns. Aim for at least 3:1 for the essential shape, preserve contrast with dark ink and test a stronger guide under Increase Contrast. Keep freehand concealment intact. The ratio covers the source colours only.

3. **History actions lack a card identifier · Accessibility · $impeccable harden**
   
   HistoryPage.cs lines 35–36 and 92–128, StudyPage.cs lines 92–96. Multiple buttons share names including Delete pair, Edit meaning or Thai and Approve for review. The delete alert also omits the item. A VoiceOver user jumping between buttons cannot reliably identify the target from the action or confirmation alone. Give each action a contextual accessible name and identify the phrase in the confirmation. Test with two similar entries using button navigation.

### P2 · Minor

4. **Practice loses list context · Platform Conformance · $impeccable harden**
   
   HistoryPage.cs lines 84–107 and 130–131. Practise clears the page body. Back to history reloads it with an empty query. The system back stack has no separate practice entry. Users must find the previous item again. Push a detail page or restore the previous query, row and focus on return. Verify the edge gesture and keep the privacy clear-on-deactivation behaviour.

5. **History search recreates every matching control · Performance · $impeccable optimize**
   
   HistoryPage.cs lines 84–131, ../KhaoJai.Infrastructure/StudyHistory.cs lines 151–165. The query loads the deck. Each TextChanged clears all rows, scans suggestions per card and constructs labels, commands and buttons for every match. This can delay typing and increase allocations as history grows. Index suggestions by ID and recycle or page card rows. Compare typing latency and allocations with 20 and 500 synthetic records. Frame drops have not been measured.

6. **Writing grid has no compact fallback · Adaptivity · $impeccable adapt**
   
   WritingPage.cs lines 22–59 and 149–163. Four equal pads share the height left after four auto-sized rows. The sheet has no scroll fallback or minimum drawing area. At accessibility text sizes, headings and hints can squeeze the writing area and the feedback button shares space with clear. Switch to a scrollable layout with usable pad minimums when space is tight. Verify all four attempts, results and Check sheet on the smallest supported phone with maximum text size.

7. **Usage meter has a fixed budget for variable text · Adaptivity · $impeccable adapt**
   
   UsagePage.cs lines 44–65 and 94–103, ExplorePage.xaml lines 10–14, StudyPage.cs lines 58–72. A 104 pt column in a 44 pt high grid holds a scaling button and bar. The shared button minimum is 48 pt (Resources/Similan.xaml lines 54–55). Longer currency strings may crowd the bar or title. Measure the label, allow a second row in Explore and use a compact labelled navigation action when the title view cannot grow. Test offline, large budget and unavailable states.

8. **Appearance is locked and some roles are duplicated · Appearance & Theming · $impeccable colorize**
   
   App.xaml.cs line 11 and Platforms/iOS/Info.plist line 29 force light mode. SettingsPage.cs line 127, GuidedPage.cs lines 31–40 and MorePage.xaml.cs line 41 repeat Sea, Orchid or Mint as literals. A palette change can leave controls behind. Use shared resources for matching roles. Dark appearance is explicitly undecided, so retain the current light policy until both text and artwork have approved alternatives.

9. **Library validation precedes the first window · Performance · $impeccable optimize**
   
   App.xaml.cs lines 16–20 and ../KhaoJai.Core/ThaiLibrary.cs lines 94–117. Synchronous resource reads, restoration and parsing run before window creation. This exposes launch latency to pack growth. Measure cold launch on hardware first. If significant, display an accessible loading state while validating off the UI thread. Preserve the failure page and keep study and capture routes gated until validation succeeds.

## Patterns and systemic issues

Neighbouring content can undermine an otherwise well-labelled control. Review the entire recall sequence and the list of actions exposed to VoiceOver. In History, replacing the view tree creates both navigation and performance costs. Shared typography scales, but individual containers need room to grow.

## Positive findings

- AppShell.xaml uses five native tabs. All five root pages have a scroll container and a heading.
- Resources/Similan.xaml provides 48 pt action minimums. Controls/WordRows.cs measures complete word groups and wraps them.
- Controls/StatusLabel.cs announces changes on the active page and respects Reduce Motion. Resources/Similan.xaml.cs supplies opaque surfaces under Reduce Transparency.
- Controls/PitchOverlay.cs distinguishes model and learner by line pattern as well as colour. ReferencePage.cs lines 169–185 already shows how to page results.

## Recommended actions

1. **P1 and P2** · $impeccable harden — protect recall and restore identifiable History actions and return state.
2. **P1 and P2** · $impeccable colorize — strengthen the guide and consolidate shared colours.
3. **P2** · $impeccable adapt — exercise writing and usage at maximum Dynamic Type.
4. **P2** · $impeccable optimize — measure launch and bound History rendering.
5. **Final verification** · $impeccable polish — inspect on iPhone with VoiceOver, Increase Contrast, Reduce Motion, Reduce Transparency, keyboard and large text. Check native back gestures and contrast over artwork.
