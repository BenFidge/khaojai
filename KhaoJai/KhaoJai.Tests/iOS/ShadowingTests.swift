// Run in an iOS UI test target against the installed Debug simulator app.
// Set Dynamic Type to xxx-large for testLargeShadow. No database setup required.
import XCTest
final class ShadowingTests: XCTestCase {
 @MainActor func testShadow() throws {
    continueAfterFailure=false
    let app=XCUIApplication(bundleIdentifier:"com.khaojai.app")
    app.launch()
    if app.buttons["Skip"].waitForExistence(timeout:4) {app.buttons["Skip"].tap()}
    func tap(_ name:String) {
      let b=app.buttons[name].firstMatch
      XCTAssertTrue(b.waitForExistence(timeout:5),name)
      b.tap()
    }
    app.tabBars.buttons["Explore"].tap()
    tap("ModelSpeed")
    tap("0.5×")
    tap("ModelRepeat")
    tap("Loop · 2 s pause")
    tap("ListenSentence")
    let listen=app.buttons["ListenSentence"]
    XCTAssertEqual(listen.label,"Stop")
    let turn=app.staticTexts["Your turn…"]
    XCTAssertTrue(turn.waitForExistence(timeout:20))
    XCTAssertTrue(turn.waitForNonExistence(timeout:5))
    XCTAssertTrue(turn.waitForExistence(timeout:15))
    tap("ListenSentence")
    Thread.sleep(forTimeInterval:2.4)
    XCTAssertEqual(listen.label,"Listen")
    tap("ReadingOptions")
    tap("Hide translation")
    XCTAssertFalse(app.staticTexts["PracticeEnglish"].exists)
    tap("ReadingOptions")
    tap("Hide reading guide")
    tap("ReadingOptions")
    tap("Hide tones")
    tap("ReadingOptions")
    tap("Select Thai text")
    XCTAssertEqual(app.textViews["NaturalThai"].value as? String,"พรุ่งนี้ไปไหนครับ")
    tap("ModelSpeed")
    tap("1.5×")
    tap("ListenWord")
    XCTAssertEqual(app.buttons["ListenWord"].label,"Stop")
    tap("ListenWord")
    tap("PractiseWord")
    tap("ListenSentence")
    XCTAssertTrue(turn.waitForExistence(timeout:10))
    app.tabBars.buttons["Home"].tap()
    app.tabBars.buttons["Explore"].tap()
    XCTAssertEqual(listen.label,"Listen")
    XCTAssertFalse(turn.exists)
 }

 @MainActor func testLargeShadow() throws {
    continueAfterFailure=false
    let app=XCUIApplication(bundleIdentifier:"com.khaojai.app")
    app.launch()
    if app.buttons["Skip"].waitForExistence(timeout:4) {app.buttons["Skip"].tap()}
    func tap(_ name:String) {
      let b=app.buttons[name].firstMatch
      XCTAssertTrue(b.waitForExistence(timeout:5),name)
      b.tap()
    }
    app.tabBars.buttons["Explore"].tap()
    tap("ModelSpeed")
    tap("0.75×")
    tap("ModelRepeat")
    tap("Loop · 5 s pause")
    tap("ListenSentence")
    let turn=app.staticTexts["Your turn…"]
    XCTAssertTrue(turn.waitForExistence(timeout:16))
    tap("ModelRepeat")
    tap("Loop")
    XCTAssertFalse(turn.exists)
    let listen=app.buttons["ListenSentence"]
    XCTAssertEqual(listen.label,"Listen")
    tap("ListenSentence")
    Thread.sleep(forTimeInterval:5)
    XCTAssertEqual(listen.label,"Stop")
    tap("ModelSpeed")
    tap("1.25×")
    XCTAssertEqual(listen.label,"Listen")
    tap("ModelRepeat")
    tap("Play once")
    tap("ListenSentence")
    XCTAssertEqual(listen.label,"Stop")
    Thread.sleep(forTimeInterval:6)
    XCTAssertEqual(listen.label,"Listen")
 }
}
