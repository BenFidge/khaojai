---
name: KhaoJai · Similan
description: The Lagoon Field Guide for spoken and written Thai.
colors:
  Sheet: '#FFFFFF'
  LaunchNavy: '#072F42'
  Sea: '#005E58'
  Ink: '#073C40'
  Muted: '#406666'
  Lagoon: '#E3F6F2'
  Orchid: '#80519A'
  Lavender: '#F1E2F9'
  Mint: '#D6F4ED'
  PanelTint: '#FFFFFFF4'
  CaptureTint: '#F0FFFCE6'
  WordRest: '#F5FAF9'
  WordSelected: '#F6EDFB'
typography:
  Heading:
    fontFamily: Manrope
    fontSize: 30px
  Section:
    fontFamily: Manrope
    fontSize: 20px
  Body:
    fontFamily: Manrope
    fontSize: 16px
  Caption:
    fontFamily: Manrope
    fontSize: 14px
  ThaiText:
    fontFamily: Noto Sans Thai Looped
    fontSize: 28px
    lineHeight: 1.18
  FocusWord:
    fontFamily: Noto Sans Thai Looped
    fontSize: 48px
    lineHeight: 1.18
  Pill:
    fontFamily: Manrope
    fontSize: 15px
rounded:
  Action: 26px
  Panel: 26px
  Microphone: 28px
  WordTile: 16px
spacing:
  PageStack: 14px
  Inset: 17px
  WordGap: 9px
components:
  Action:
    backgroundColor: '{colors.Orchid}'
    textColor: '{colors.Sheet}'
    typography: '{typography.Body}'
    rounded: '{rounded.Action}'
    padding: 11px 15px
  Secondary:
    backgroundColor: '{colors.Mint}'
    textColor: '{colors.Ink}'
    typography: '{typography.Body}'
    rounded: '{rounded.Action}'
    padding: 11px 15px
  ReviewChoice:
    backgroundColor: '{colors.Lavender}'
    textColor: '{colors.Orchid}'
    typography: '{typography.Body}'
    rounded: '{rounded.Action}'
    padding: 11px 15px
  Link:
    textColor: '{colors.Orchid}'
    typography: '{typography.Caption}'
    rounded: '{rounded.Action}'
    padding: 4px 6px
    backgroundColor: transparent
  Pill:
    backgroundColor: '{colors.Sheet}'
    textColor: '{colors.Ink}'
    typography: '{typography.Pill}'
    rounded: '{rounded.Action}'
    padding: 8px 12px
  Panel:
    backgroundColor: '{colors.PanelTint}'
    textColor: '{colors.Ink}'
    typography: '{typography.Body}'
    rounded: '{rounded.Panel}'
    padding: '{spacing.Inset}'
  CaptureGlass:
    backgroundColor: '{colors.CaptureTint}'
    textColor: '{colors.Ink}'
    rounded: '{rounded.Panel}'
    padding: 6px 18px 14px
  Microphone:
    backgroundColor: '{colors.Orchid}'
    textColor: '{colors.Sheet}'
    rounded: '{rounded.Microphone}'
    size: 56px
  TabBar:
    backgroundColor: '{colors.Sheet}'
    textColor: '{colors.Sea}'
  TabBar-unselected:
    backgroundColor: '{colors.Sheet}'
    textColor: '{colors.Muted}'
  WordTile:
    backgroundColor: '{colors.WordRest}'
    rounded: '{rounded.WordTile}'
    padding: 2px 6px 10px
  WordTile-selected:
    backgroundColor: '{colors.WordSelected}'
    rounded: '{rounded.WordTile}'
    padding: 2px 6px 10px
---

# Design System: KhaoJai · Similan

## Overview

**Creative North Star: "The Lagoon Field Guide"**

A boat on the water gives Home a sense of place. Once a learner taps ไหน, the word takes centre stage. Its marks, pronunciation and meaning belong together on a quiet surface.

Keep practice warm, playful and encouraging. A rounded choice, a word the learner can hear again and a gentle invitation to retry do more than a formal classroom scorecard. Give reading surfaces a solid appearance and reserve pronounced lift for key actions.

**Key Characteristics**

- White type over shaded water on Home
- Generous space above and below Thai script
- Orchid selection outlines and labelled pitch traces

The [shared styles](KhaoJai/KhaoJai.App/Resources/Similan.xaml) and screen code govern implementation. The [earlier board](KhaoJai/Design/Similan.md) shows four tabs, wider margins and rounder panels. Dark appearance remains open. Token sizes use px for preview portability. Read each numeric size as a MAUI logical unit on iPhone, before text scaling.

## Colors

### Primary

**Island Orchid** (`Orchid`) marks the main action, selected outlines and the learner’s pitch. **Pale Lilac** (`Lavender`) supports review choices. Sentence tiles use a separate, paler selected fill.

### Secondary

**Deep Teal** (`Sea`) connects the active tab to the model voice. **Sea Foam** (`Mint`) carries supporting actions with Ink labels.

### Neutral

**Lagoon Mist** (`Lagoon`) fills the page. Use Ink for reading, Muted for supporting text and Sheet for white surfaces. Launch Navy frames the [First Letter mark](KhaoJai/Design/Launch/c.svg). PanelTint and CaptureTint use RGBA hex here, converted from MAUI’s alpha-first notation.

## Typography

Manrope carries English labels and controls. The `Thai` alias loads Noto Sans Thai Looped. Both bundled files report weight 600. Heading additionally requests native bold. The Home entry inherits the platform font.

### Hierarchy

- **Heading and Section** mark levels one and two. Body wraps and scales. Caption uses Muted for context.
- **ThaiText and FocusWord** share a generous line height and 4 pt vertical padding. Centre FocusWord for isolated pronunciation. The scale follows individual roles with no fixed ratio.

**The Whole Word Rule.** Keep each Thai word with its guide and meaning, even when the whole group must move to another row.

## Layout

Use a scrolling column within safe areas. PageStack has 17 pt sides, 16 pt above, 100 pt below and 14 pt between groups. Nested grids pair flexible text with intrinsic controls. [WordRows](KhaoJai/KhaoJai.App/Controls/WordRows.cs) leaves 9 pt between tiles and rows, distributes spare width equally and uses the tallest item for row height. Wrapping follows measured content without fixed device breakpoints.

## Elevation & Depth

[Home](KhaoJai/KhaoJai.App/HomePage.xaml) shades the lagoon behind white lettering and fades to the page colour. Explore and Speak use a 330 pt backdrop at 25% opacity. Reduce Transparency switches Glass and CaptureGlass to white.

**Shadow vocabulary** — the shared border casts a soft Sea shadow (10% opacity, 12 pt radius, 5 pt down). The Home microphone casts a stronger Orchid shadow (38%, 9 pt radius, 5 pt down). Sentence tiles have no shadow.

## Shapes

Panels and actions share a 26 pt radius. Panels have a 1 pt white edge at 80% opacity. The 56 pt microphone is circular. Smaller 16 pt corners let adjacent words read as a sentence.

## Components

- **Actions** feel easy to tap. Action, Secondary and ReviewChoice share a 48 pt minimum in both dimensions and wrap their labels. Link is transparent. Pill puts 8 pt between icon and title. Shared styles leave pressed, focus and disabled feedback to native controls.
- **Capture** keeps the phrase editable. A borderless 18 pt entry has a 48 pt minimum height, Muted hint, editing clear button and 160-character limit. Place status below the entry. The microphone opens practice without recording.
- **Panels** group one task with a 17 pt default inset. Home uses a lighter-coloured capture surface with tighter vertical padding.
- **[Sentence tiles](KhaoJai/KhaoJai.App/Controls/SentencePanel.cs)** put a 20 pt word above its guides. Selection changes a 1 pt pale edge to a 2 pt Orchid edge. Assessment fills distinguish matched, review, retry, missing and unclear results. Announce the result alongside selection.
- **[Pitch comparison](KhaoJai/KhaoJai.App/Controls/PitchOverlay.cs)** pairs a solid model trace with a dashed learner trace (5 on, 4 off). Name both voices and explain that height indicates relative pitch. When analysis fails, offer replay or retry.
- **[Status](KhaoJai/KhaoJai.App/Controls/StatusLabel.cs)** disappears when empty. Announce updates on the active page and fade from 55% to full opacity over 160 ms with cubic ease-out. Skip the fade with Reduce Motion.
- **[Navigation](KhaoJai/KhaoJai.App/AppShell.xaml)** uses a native white tab bar for Home, Explore, Speak, Learn and More. Inactive labels use Muted. Keep back gestures available on detail screens.

## Do's and Don'ts

### Do:

- **Do** keep the boat to the right of the Home headline as text scales.
- **Do** let a complete word group wrap to the next row.
- **Do** pair selection and pitch colours with a second cue.

### Don't:

- **Don't** clip vowels or tone marks to align baselines.
- **Don't** expose an unrevealed answer through VoiceOver.
- **Don't** treat an illustrative pitch curve as a grade.
