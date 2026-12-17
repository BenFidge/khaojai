import XCTest

@MainActor
final class ConstructionTests: XCTestCase {
    let app = XCUIApplication(bundleIdentifier:"com.khaojai.app")
    func tap(_ name:String) {
        let b = app.buttons[name].firstMatch
        XCTAssertTrue(b.waitForExistence(timeout:10),name)
        b.tap()
    }
    func openLesson() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:10) { tap("Skip") }
        tap("Sample lesson")
        tap("BuildSentence")
    }
    func testCourse() {
        openLesson()
        tap("BuildSource")
        tap("Close")
        tap("BuildHint")
        tap("Bank-กัน")
        tap("CheckBuild")
        XCTAssertTrue(app.staticTexts["BuildFeedback"].label.contains("กัน"))
        tap("Placed-กัน")
        for (i,pair) in [("อาหารกลางวัน","วันพฤหัสบดี"),("อาหารเย็น","วันพฤหัสบดี"),
                         ("อาหารกลางวัน","วันศุกร์"),("อาหารเย็น","วันศุกร์")].enumerated() {
            var words = ["เจอ","กัน","หลัง",pair.0,pair.1,"ได้","ไหม"]
            if i == 3 { words.insert(words.remove(at:4),at:0) }
            for word in words { tap("Bank-"+word) }
            tap("CheckBuild")
            XCTAssertTrue(app.staticTexts["BuildFeedback"].label.contains("Correct"))
            if i == 0 {
                XCTAssertFalse(app.buttons["RecordTake"].exists)
                tap("ListenSentence")
                XCTAssertEqual(app.buttons["ListenSentence"].label,"Stop")
                tap("ListenSentence")
            }
            tap("NextBuild")
        }
        let field = app.textViews["TypedThai"].firstMatch
        XCTAssertTrue(field.waitForExistence(timeout:4))
        field.tap()
        field.typeText("เจอกันก่อนอาหารเย็นวันศุกร์ได้ไหมคะ")
        tap("CheckBuild")
        XCTAssertTrue(app.staticTexts["BuildFeedback"].label.contains("คะ"))
        tap("NextBuild")
        XCTAssertTrue(app.buttons["BuildSentence"].waitForExistence(timeout:10))
    }

    func testDaily() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:10) { tap("Skip") }
        app.tabBars.buttons["Learn"].tap()
        tap("DailyPractice")
        tap("DailyBuild")
        let field = app.textViews["TypedThai"].firstMatch
        XCTAssertTrue(field.waitForExistence(timeout:10))
        field.tap()
        field.typeText("กัน")
        tap("CheckBuild")
        tap("Rate Again")
        let feedback = app.staticTexts["BuildFeedback"].firstMatch
        XCTAssertTrue(feedback.waitForExistence(timeout:10))
        XCTAssertTrue(feedback.label.contains("Again"))
        tap("TranslateBuild")
        tap("BuildMode")
        tap("Bank-กัน")
        tap("CheckBuild")
        XCTAssertFalse(app.buttons["Rate Again"].exists)
    }

    func testLarge() {
        openLesson()
        tap("Bank-กัน")
        let from = app.buttons["Bank-เจอ"]
        let to = app.buttons["Placed-กัน"]
        from.press(forDuration:1.1,thenDragTo:to)
        XCTAssertTrue(app.buttons["Placed-เจอ"].waitForExistence(timeout:4))
        for word in ["หลัง","อาหารกลางวัน","วันพฤหัสบดี","ได้","ไหม"] { tap("Bank-"+word) }
        tap("CheckBuild")
        tap("ModelSpeed")
        tap("0.75×")
        tap("ListenSentence")
        XCTAssertEqual(app.buttons["ListenSentence"].label,"Stop")
        tap("NextBuild")
        XCTAssertTrue(app.buttons["Bank-อาหารเย็น"].waitForExistence(timeout:10))
    }
}
