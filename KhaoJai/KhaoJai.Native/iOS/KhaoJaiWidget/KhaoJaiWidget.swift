import AppIntents
import UIKit

enum CaptureTarget: String, AppEnum {
    case say, listen
    static var typeDisplayRepresentation: TypeDisplayRepresentation = "Direction"
    static var caseDisplayRepresentations: [CaptureTarget: DisplayRepresentation] = [
        .say: "How do I say…?", .listen: "Listen to Thai"
    ]
}

struct OpenCapture: OpenIntent {
    static var title: LocalizedStringResource = "Open KhaoJai"
    static var openAppWhenRun = true
    @Parameter(title: "Direction") var target: CaptureTarget
    init() {}
    init(_ target: CaptureTarget) { self.target = target }

    @MainActor func perform() async throws -> some IntentResult {
        #if KHAOJAI_HOST
        NotificationCenter.default.post(name: Notification.Name("KhaoJaiOpenCapture"),
                                        object: target.rawValue as NSString)
        #endif
        return .result()
    }
}

#if KHAOJAI_HOST
struct CaptureShortcuts: AppShortcutsProvider {
    static var appShortcuts: [AppShortcut] {
        AppShortcut(intent: OpenCapture(.say), phrases: ["Say in Thai with \(.applicationName)"],
                    shortTitle: "How do I say…?", systemImageName: "text.bubble")
        AppShortcut(intent: OpenCapture(.listen), phrases: ["Listen to Thai with \(.applicationName)"],
                    shortTitle: "Listen to Thai", systemImageName: "ear")
    }
}
#else
import SwiftUI
import WidgetKit

struct Snippet: Decodable {
    let topic, title, example, question, fact, first, second: String
    let url: URL

    static let groups: [[Snippet]] = {
        guard let resource = Bundle.main.url(forResource: "Snippets", withExtension: "json"),
              let data = try? Data(contentsOf: resource),
              let groups = try? JSONDecoder().decode([[Snippet]].self, from: data),
              groups.count == 3, groups.allSatisfy({ !$0.isEmpty }) else { return [] }
        return groups
    }()
}

enum SnippetTopic: String, AppEnum, CaseIterable {
    case all = "All topics"
    case grammar = "Grammar"
    case system = "How Thai works"
    case tones = "Tone calculation"

    static var typeDisplayRepresentation: TypeDisplayRepresentation = "Topic"
    static var caseDisplayRepresentations: [Self: DisplayRepresentation] = [
        .all: "All topics", .grammar: "Grammar", .system: "How Thai works", .tones: "Tone calculation"
    ]
}

struct SnippetConfiguration: WidgetConfigurationIntent {
    static var title: LocalizedStringResource = "Thai snippets"
    @Parameter(title: "Topic", default: .all) var topic: SnippetTopic
    @Parameter(title: "Quiz mode", default: false) var quiz: Bool
}

struct SnippetEntry: TimelineEntry {
    let date: Date
    let card: Snippet?
    var quiz = false

    // Match DateOnly.DayNumber and the mixed rotation in Snippets.cs, even on Buddhist calendars.
    static func timeline(from now: Date, groups: [[Snippet]] = Snippet.groups,
                         topic: SnippetTopic = .all, quiz: Bool = false) -> [Self] {
        let decks = groups.filter { !$0.isEmpty && (topic == .all || $0.first?.topic == topic.rawValue) }
        guard !decks.isEmpty else { return [Self(date: now, card: nil)] }
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = .current
        // Anchor in the modern era. Foundation's era ordinality includes the Julian cutover.
        guard let epoch = calendar.date(from: DateComponents(year: 1970, month: 1, day: 1)) else {
            return [Self(date: now, card: nil)]
        }
        var entries = [Self]()
        for offset in 0...7 {
            guard let day = calendar.date(byAdding: .day, value: offset, to: calendar.startOfDay(for: now)),
                  let days = calendar.dateComponents([.day], from: epoch, to: day).day else { continue }
            for (slot, hour) in [0,12,18].enumerated() {
                guard let date = calendar.date(bySettingHour: hour, minute: 0, second: 0, of: day) else { continue }
                if date <= now { entries.removeAll() }
                let dayNumber = 719162 + days
                // Single topics advance every slot, with Learn's weekly shift for seven cards.
                let index = decks.count == 1
                    ? dayNumber * 3 + slot + (decks[0].count == 7 ? dayNumber / 7 : 0)
                    : dayNumber * 4 + slot
                let group = decks[index % decks.count]
                let card = group[index / decks.count % group.count]
                entries.append(Self(date: max(date, now), card: card, quiz: quiz))
            }
        }
        return entries.isEmpty ? [Self(date: now, card: nil)] : entries
    }
}

private struct SnippetProvider: AppIntentTimelineProvider {
    func placeholder(in context: Context) -> SnippetEntry { SnippetEntry.timeline(from: Date())[0] }

    func snapshot(for configuration: SnippetConfiguration, in context: Context) async -> SnippetEntry {
        SnippetEntry.timeline(from: Date(), topic: configuration.topic, quiz: configuration.quiz)[0]
    }

    func timeline(for configuration: SnippetConfiguration, in context: Context) async -> Timeline<SnippetEntry> {
        let entries = SnippetEntry.timeline(from: Date(), topic: configuration.topic, quiz: configuration.quiz)
        return Timeline(entries: entries, policy: .atEnd)
    }
}

struct SnippetLabel: View {
    let card: Snippet
    let compact: Bool
    var quiz = false

    var spokenText: String {
        if quiz { return "\(card.example). \(card.question)" }
        return compact
            ? "\(card.example). \(card.first) \(card.second)"
            : "\(card.topic). \(card.title). \(card.fact)"
    }

    var body: some View {
        VStack(alignment: .leading, spacing: compact ? 1 : 5) {
            if !compact {
                HStack {
                    Text(card.topic)
                    Spacer()
                    Image(systemName: "arrow.up.right")
                }
                .font(.caption.bold())
                .foregroundStyle(Color(red: 0.4, green: 0.19, blue: 0.55))
            }
            if quiz {
                Text(card.example).font(compact ? .headline.bold() : .title2.bold())
                Text(card.question).font(compact ? .caption : .subheadline).lineLimit(2)
                if !compact {
                    Text("Tap to reveal").font(.caption.bold()).foregroundStyle(.secondary)
                }
            } else if !compact {
                Text(card.title)
                    .font(.headline).lineLimit(1).minimumScaleFactor(0.75).layoutPriority(1)
                Text(card.fact)
                    .font(.subheadline).lineLimit(4).minimumScaleFactor(0.8)
            } else {
                Text(card.example).font(.headline.bold())
                Text(card.first)
                Text(card.second)
            }
        }
        .font(.caption)
        .lineLimit(compact ? 1 : nil)
        .minimumScaleFactor(0.8)
        .frame(maxWidth: .infinity, alignment: .leading)
        .accessibilityElement(children: .ignore)
        .accessibilityLabel(spokenText)
        .accessibilityHint(quiz ? "Tap to reveal the answer" : "Open the worked example")
    }
}

private struct SnippetView: View {
    @Environment(\.widgetFamily) var family
    let entry: SnippetEntry

    var body: some View {
        let compact = family == .accessoryRectangular
        Group {
            if let card = entry.card {
                SnippetLabel(card: card, compact: compact, quiz: entry.quiz)
            } else {
                Text("Thai snippets")
            }
        }
        .environment(\.colorScheme, compact ? .dark : .light)
        .widgetURL(entry.card?.url.appending(queryItems: [
            URLQueryItem(name: "slot", value: String(Int(entry.date.timeIntervalSince1970)))
        ]))
        .containerBackground(for: .widget) {
            LinearGradient(colors: [Color(red: 0.88, green: 0.98, blue: 0.96), Color(red: 0.97, green: 0.93, blue: 1)],
                           startPoint: .topLeading, endPoint: .bottomTrailing)
        }
    }
}

private struct ThaiSnippetsWidget: Widget {
    var body: some WidgetConfiguration {
        AppIntentConfiguration(kind: "KhaoJaiThaiSnippets", intent: SnippetConfiguration.self, provider: SnippetProvider()) { entry in
            SnippetView(entry: entry)
        }
        .configurationDisplayName("Thai snippets")
        .description("Choose a topic and show facts or quiz questions.")
        .supportedFamilies([.systemMedium, .accessoryRectangular])
    }
}

private struct Prompt: TimelineEntry {
    let date = Date()
}

private struct Provider: TimelineProvider {
    func placeholder(in context: Context) -> Prompt { Prompt() }

    func getSnapshot(in context: Context, completion: @escaping (Prompt) -> Void) {
        completion(Prompt())
    }

    func getTimeline(in context: Context, completion: @escaping (Timeline<Prompt>) -> Void) {
        completion(Timeline(entries: [Prompt()], policy: .never))
    }
}

// Public navigation only. No app group, transcripts, learner state or permission requests.
@main
struct CaptureWidgets: WidgetBundle {
    var body: some Widget {
        KhaoJaiWidget()
        ThaiSnippetsWidget()
        SayControl()
        ListenControl()
    }
}

struct SayControl: ControlWidget {
    var body: some ControlWidgetConfiguration {
        StaticControlConfiguration(kind: "com.khaojai.app.say") {
            ControlWidgetButton(action: OpenCapture(.say)) {
                Label("How do I say…?", systemImage: "text.bubble")
            }
        }.displayName("How do I say…?")
    }
}

struct ListenControl: ControlWidget {
    var body: some ControlWidgetConfiguration {
        StaticControlConfiguration(kind: "com.khaojai.app.listen") {
            ControlWidgetButton(action: OpenCapture(.listen)) {
                Label("Listen to Thai", systemImage: "ear")
            }
        }.displayName("Listen to Thai")
    }
}

struct KhaoJaiWidget: Widget {
    var body: some WidgetConfiguration {
        StaticConfiguration(kind: "KhaoJaiCapture", provider: Provider()) { _ in
            VStack(alignment: .leading, spacing: 6) {
                Link(destination: URL(string: "khaojai://say")!) {
                    Label("How do I say…?", systemImage: "text.bubble")
                }
                Link(destination: URL(string: "khaojai://listen")!) {
                    Label("Listen to Thai", systemImage: "ear")
                }
            }
            .font(.headline)
            .containerBackground(for: .widget) {
                Color(red: 227 / 255, green: 246 / 255, blue: 242 / 255)
            }
        }
        .configurationDisplayName("KhaoJai")
        .description("Open English or Thai input. No automatic recording.")
        .supportedFamilies([.systemMedium, .accessoryRectangular])
    }
}
#endif

