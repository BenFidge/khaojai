import XCTest
import SwiftUI

// Compile with Snippet, SnippetEntry, SnippetLabel and deckData from the embedded Snippets.json.
@MainActor
final class WidgetRendering: XCTestCase {
    func testRender() throws {
        let groups = try JSONDecoder().decode([[Snippet]].self, from: deckData)
        XCTAssertEqual(groups.count, 3)
        let cards = groups.flatMap { $0 }
        XCTAssertEqual(Set(cards.map(\.url)).count, cards.count)
        XCTAssertEqual(cards.first { $0.title == "Negation" }?.second, "it means “don’t”.")
        XCTAssertEqual(cards.first { $0.title == "Separate sound and class" }?.first, "ข is high class.")
        for card in cards where card.topic == "Tone calculation" {
            XCTAssertTrue(card.fact.contains(String(card.second.dropLast(5))))
            XCTAssertTrue(card.second.hasSuffix(" tone"))
        }
        let calendar = Calendar(identifier: .gregorian)
        let now = try XCTUnwrap(calendar.date(from: DateComponents(year: 2026, month: 12, day: 31, hour: 17)))
        let entries = SnippetEntry.timeline(from: now, groups: groups)
        XCTAssertEqual(entries.count, 23)
        XCTAssertEqual(entries.first?.date, now)
        XCTAssertEqual(entries.prefix(4).map { calendar.component(.hour, from: $0.date) }, [17,18,0,12])
        XCTAssertEqual(entries.prefix(5).compactMap { $0.card?.title }, [
            "Build meaning in blocks", "ป่า · forest", "Direction and viewpoint",
            "ข่าว · news", "Requests and ability"
        ])
        XCTAssertNil(SnippetEntry.timeline(from: now, groups: []).first?.card)
        let defaults = SnippetConfiguration()
        XCTAssertEqual(defaults.topic, .all)
        XCTAssertFalse(defaults.quiz)
        XCTAssertEqual(cards.count, 73)
        for topic in SnippetTopic.allCases {
            let facts = SnippetEntry.timeline(from: now, groups: groups, topic: topic)
            let quizzes = SnippetEntry.timeline(from: now, groups: groups, topic: topic, quiz: true)
            XCTAssertEqual(facts.count, entries.count)
            XCTAssertEqual(facts.map { $0.card?.url }, quizzes.map { $0.card?.url })
            XCTAssertTrue(facts.allSatisfy { !$0.quiz })
            XCTAssertTrue(quizzes.allSatisfy { $0.quiz })
            let topics = Set(facts.compactMap { $0.card?.topic })
            XCTAssertEqual(topics, topic == .all ? Set(cards.map { $0.topic }) : [topic.rawValue])
            XCTAssertEqual(Set(facts.prefix(6).compactMap { $0.card?.url }).count, 6)
        }
        for group in groups {
            for card in group {
                for line in [card.first, card.second] {
                    XCTAssertFalse(line.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty)
                    XCTAssertFalse(line.contains("\n"))
                    let label = Text(line).font(.caption).fixedSize()
                    let width = try XCTUnwrap(ImageRenderer(content: label).uiImage).size.width
                    XCTAssertLessThanOrEqual(width * 0.8, 150, line)
                }
                XCTAssertTrue(card.question.hasSuffix("?"))
                for compact in [true, false] {
                    for quiz in [false, true] {
                        let label = SnippetLabel(card: card, compact: compact, quiz: quiz)
                        if quiz {
                            XCTAssertEqual(label.spokenText, "\(card.example). \(card.question)")
                        }
                        if compact {
                            let image = try XCTUnwrap(ImageRenderer(content: label.frame(width: 150)).uiImage)
                            XCTAssertLessThanOrEqual(image.size.height, 68, card.title)
                        }
                        let size = compact ? CGSize(width: 150, height: 68) : CGSize(width: 306, height: 125)
                        let view = label
                            .frame(width: size.width, height: size.height)
                            .background(Color.white).environment(\.colorScheme, .light)
                        let image = try XCTUnwrap(ImageRenderer(content: view).uiImage)
                        XCTAssertEqual(image.size, size)
                        if card.url == group.first?.url {
                            let attachment = XCTAttachment(image: image)
                            attachment.lifetime = .keepAlways
                            add(attachment)
                        }
                    }
                }
            }
        }
    }
}
