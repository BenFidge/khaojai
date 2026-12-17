import XCTest

@MainActor
final class SnippetTests: XCTestCase {
    let app = XCUIApplication(bundleIdentifier:"com.khaojai.app")

    func tap(_ name:String) {
        let button = app.buttons[name].firstMatch
        XCTAssertTrue(button.waitForExistence(timeout:12),name)
        button.tap()
    }

    func learn() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:12) { tap("Skip") }
        app.tabBars.buttons["Learn"].tap()
        XCTAssertTrue(app.buttons["SnippetTopic"].waitForExistence(timeout:12))
    }

    func testLineInk() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Replay my writing")
        let sheet = app.descendants(matching:.any)["LineInk"].firstMatch
        XCTAssertTrue(sheet.waitForExistence(timeout:8))
        let a = sheet.coordinate(withNormalizedOffset:CGVector(dx:0.1,dy:0.35))
        let b = sheet.coordinate(withNormalizedOffset:CGVector(dx:0.8,dy:0.35))
        a.press(forDuration:0.1,thenDragTo:b)
        b.press(forDuration:0.1,thenDragTo:a)
        tap("Next stroke")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Stroke 1 of 2'")).firstMatch.waitForExistence(timeout:5))
        tap("Replay my strokes")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Stroke 2 of 2'")).firstMatch.waitForExistence(timeout:8))
        tap("Clear ink")
        XCTAssertTrue(app.staticTexts["Ready"].exists)
    }
    func testMotion() {
        app.launchArguments = ["--synthetic-motion"]
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        for title in ["Synthetic ink","Synthetic articulation"] {
            tap(title)
            tap("Next frame")
            tap("Play motion")
            XCTAssertTrue(app.staticTexts["Sequence complete"].waitForExistence(timeout:8))
            app.navigationBars.buttons.firstMatch.tap()
        }
    }

    func testTutor() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Offline tutor")
        let field = app.textFields.firstMatch
        field.tap()
        field.typeText("ไปไหน")
        tap("Explain and practise")
        tap("ไหน")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Different order'")).firstMatch.waitForExistence(timeout:5))
        tap("ไป")
        tap("ไหน")
        XCTAssertTrue(app.buttons["Compare spelling"].waitForExistence(timeout:5))
    }
    func testTurnDictation() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Take turns")
        tap("I agree to this turn")
        tap("Dictate this turn")
        XCTAssertTrue(app.buttons["Record with permission"].waitForExistence(timeout:8))
        tap("Use example")
        tap("Use corrected turn")
        tap("Check or correct")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label CONTAINS 'Tomorrow · go · where'")).firstMatch.waitForExistence(timeout:6))
        tap("Pass phone")
        tap("I agree to this turn")
        tap("Dictate this turn")
        XCTAssertTrue(app.navigationBars["Dictate English"].waitForExistence(timeout:6))
        tap("Use example")
        tap("Use corrected turn")
        tap("Check or correct")
        XCTAssertTrue(app.buttons["Compare pronunciation locally"].waitForExistence(timeout:8))
        tap("Stop and clear")
        XCTAssertEqual(app.textFields.count,0)
    }

    func testFieldAccessibility() throws {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        XCTAssertTrue(app.buttons["Offline tutor"].waitForExistence(timeout:6))
        try app.performAccessibilityAudit(for:[.hitRegion,.sufficientElementDescription,.textClipped])
    }

    #if SYNTHETIC_SIGN
    func testSyntheticSign() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        for title in ["Printed Thai","Paper comparison"] {
            tap(title)
            tap("Choose and crop")
            let date = DateFormatter()
            date.locale = Locale(identifier:"en_GB")
            date.dateFormat = "dd MMMM"
            let photo = app.images.matching(NSPredicate(format:"label BEGINSWITH %@", "Photo, " + date.string(from:Date()) + ",")).firstMatch
            if !photo.waitForExistence(timeout:6) { XCTFail("Synthetic sign missing"); return }
            let center = photo.frame
            app.coordinate(withNormalizedOffset:.zero).withOffset(CGVector(dx:center.midX,dy:center.midY)).tap()
            let choose = app.buttons["Choose"].firstMatch
            if !choose.waitForExistence(timeout:6) { XCTFail("Crop missing"); return }
            choose.tap()
            if title=="Printed Thai" {
                let result = app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'No Thai result' OR label BEGINSWITH 'Unverified text'")).firstMatch
                XCTAssertTrue(result.waitForExistence(timeout:20))
                print("Vision state", result.label)
                XCTAssertEqual(app.textViews.firstMatch.value as? String,"ไปไหน")
            } else {
                XCTAssertFalse(app.buttons["Share corrected text"].exists)
                let target = app.textFields.firstMatch
                target.tap()
                target.typeText("ไปไหน")
                tap("Toggle model")
                let draft = app.textViews.firstMatch
                draft.tap()
                draft.typeText("ไปไหน")
                tap("Compare text")
                XCTAssertTrue(app.staticTexts["Transcription matches the target. Ink ungraded."].waitForExistence(timeout:6))
            }
            tap("Reject and clear")
            app.navigationBars.buttons.firstMatch.tap()
        }
    }
    #endif
    func testLocalShare() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Printed Thai")
        let draft = app.textViews.firstMatch
        draft.tap()
        draft.typeText("ไปไหน")
        tap("Share corrected text")
        let local = app.descendants(matching:.any).matching(NSPredicate(format:"label == 'KhaoJai'")).firstMatch
        if !local.waitForExistence(timeout:5) {
            let more = app.buttons["More"].firstMatch
            if more.exists && more.isHittable { more.tap() }
        }
        guard local.waitForExistence(timeout:5) else { XCTFail("Local share missing"); return }
        local.tap()
        XCTAssertTrue(app.buttons["Copy for 60 seconds"].waitForExistence(timeout:8))
        tap("Discard")
    }
    func testPhotoRecovery() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Printed Thai")
        tap("Use camera")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Source unavailable'")).firstMatch.waitForExistence(timeout:6))
        let field = app.textViews.firstMatch
        field.tap()
        field.typeText("xyz")
        tap("Reject and clear")
        XCTAssertNotEqual(field.value as? String,"xyz")
        tap("Choose and crop")
        let cancel = app.buttons["Cancel"].firstMatch
        XCTAssertTrue(cancel.waitForExistence(timeout:12))
        cancel.tap()
        XCTAssertTrue(app.buttons["Use camera"].waitForExistence(timeout:8))
    }
    func testRevisitOptIn() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Revisit settings")
        XCTAssertTrue(app.staticTexts["Reminders off"].waitForExistence(timeout:6))
        tap("Enable or update")
        let permission = XCUIApplication(bundleIdentifier:"com.apple.springboard").alerts.firstMatch
        if permission.waitForExistence(timeout:6) {
            let allow = permission.buttons["Allow"]
            XCTAssertTrue(allow.exists)
            allow.tap()
        }
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Scheduled through'")).firstMatch.waitForExistence(timeout:10))
        tap("Pause reminders")
        XCTAssertTrue(app.staticTexts["Reminders off"].waitForExistence(timeout:8))
    }
    func testEveryday() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Take turns")
        XCTAssertEqual(app.textFields.count,0)
        tap("I agree to this turn")
        let entry = app.textFields.firstMatch
        entry.tap()
        entry.typeText("xyz")
        tap("Check or correct")
        XCTAssertTrue(app.staticTexts["No unique local translation. Ask the speaker to clarify."].waitForExistence(timeout:5))
        tap("Pass phone")
        XCTAssertEqual(app.textFields.count,0)
        XCTAssertTrue(app.staticTexts["English → Thai"].exists)
        app.navigationBars.buttons.firstMatch.tap()
        tap("Sound lookup")
        app.textFields.firstMatch.tap()
        app.textFields.firstMatch.typeText("bpai")
        tap("Find sounds")
        XCTAssertTrue(app.buttons.matching(NSPredicate(format:"label CONTAINS %@", "ไป")).firstMatch.waitForExistence(timeout:5))
    }

    func testFieldPrivacy() {
        learn()
        app.tabBars.buttons["More"].tap()
        tap("OpenField")
        tap("Printed Thai")
        XCTAssertTrue(app.buttons["Choose and crop"].waitForExistence(timeout:6))
        XCTAssertEqual(app.buttons["Share corrected text"].exists,true)
        app.navigationBars.buttons.firstMatch.tap()
        tap("Paper comparison")
        XCTAssertFalse(app.buttons["Share corrected text"].exists)
        tap("Toggle model")
        tap("Reject and clear")
        app.navigationBars.buttons.firstMatch.tap()
        tap("Revisit settings")
        XCTAssertTrue(app.staticTexts["Reminders off"].waitForExistence(timeout:6))
    }
    func testPlannedRecall() {
        learn()
        app.swipeUp()
        tap("DailyPractice")
        tap("Planned recall")
        tap("Start · go")
        XCTAssertTrue(app.buttons["I spoke unaided · reveal"].waitForExistence(timeout:8))
        XCTAssertFalse(app.staticTexts["ไป"].exists)
        tap("I spoke unaided · reveal")
        XCTAssertTrue(app.staticTexts["ไป"].waitForExistence(timeout:8))
        tap("Done without rating")
        app.terminate()
        learn()
        app.swipeUp()
        tap("DailyPractice")
        tap("Planned recall")
        XCTAssertTrue(app.buttons["My self-reviews"].waitForExistence(timeout:8))
        XCTAssertFalse(app.buttons["Start · go"].exists)
        tap("My self-reviews")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Spoken tone · No attempts yet'")).firstMatch.waitForExistence(timeout:8))
    }

    func testCaptureRoutes() {
        continueAfterFailure = false
        app.terminate()
        app.open(URL(string:"khaojai://say")!)
        XCTAssertTrue(app.navigationBars["Dictate English"].waitForExistence(timeout:15))
        XCTAssertTrue(app.buttons["Start recording"].exists)
        tap("Use example")
        tap("Cancel & erase")
        app.navigationBars.buttons.element(boundBy:0).tap()
        app.open(URL(string:"khaojai://listen")!)
        XCTAssertTrue(app.navigationBars["Dictate Thai"].waitForExistence(timeout:12))
        XCTAssertTrue(app.buttons["Start recording"].exists)
        tap("Use example")
        tap("Explore text")
        XCTAssertTrue(app.staticTexts["พรุ่งนี้ไปไหนครับ"].waitForExistence(timeout:8))
        tap("Style & situation")
        tap("Polite question · คะ")
        XCTAssertTrue(app.staticTexts["พรุ่งนี้ไปไหนคะ"].waitForExistence(timeout:8))
    }

    #if RELEASE_SMOKE
    func testReleaseSmoke() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:10) { tap("Skip") }
        app.tabBars.buttons["Speak"].tap()
        tap("Sounds & vowels")
        XCTAssertTrue(app.staticTexts["Mouth diagrams await phonetics review."].waitForExistence(timeout:6))
        XCTAssertFalse(app.buttons["Sound0"].exists)
        app.navigationBars.buttons.element(boundBy:0).tap()
        app.tabBars.buttons["Home"].tap()
        tap("Dictate")
        tap("Use example")
        tap("Explore text")
        XCTAssertTrue(app.buttons["Style & situation"].waitForExistence(timeout:8))
        XCTAssertFalse(app.buttons["Build a question · draft"].exists)
        tap("ListenSentence")
    }

    #endif

    #if DAMAGED_REFERENCE
    func testSnapshotRecovery() {
        learn()
        app.swipeUp()
        tap("LearnWords")
        tap("WordFilters")
        tap("First 100")
        tap("Word0")
        tap("Example0")
        tap("Sources & rights")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label CONTAINS 'Restored from verified snapshot.'")).firstMatch.waitForExistence(timeout:8))
    }

    func testInvalidResources() {
        continueAfterFailure = false
        app.launch()
        XCTAssertTrue(app.staticTexts["Reference unavailable"].waitForExistence(timeout:10))
        XCTAssertFalse(app.buttons["Dictate"].exists)
    }
    #endif

    func testTypedTransfer() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:5) { tap("Skip") }
        app.tabBars.buttons["Home"].tap()
        tap("Dictate")
        tap("Use example")
        tap("Explore text")
        tap("Build a question · draft")
        tap("Try today from memory")
        XCTAssertFalse(app.buttons["ไหน · where"].exists)
        let entry = app.textFields["BuildAnswer"]
        entry.tap()
        entry.typeText("วันนี้ ไป ไหน คะ")
        tap("Compare meaning")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Today · go · where. คะ'")).firstMatch.waitForExistence(timeout:6))
    }

    func testStyleSourceAndSpeed() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:5) { tap("Skip") }
        app.tabBars.buttons["Home"].tap()
        tap("Dictate")
        tap("Use example")
        tap("Explore text")
        tap("Style & situation")
        tap("Polite question · คะ")
        tap("Build a question · draft")
        tap("Source · going away")
        XCTAssertTrue(app.staticTexts["พรุ่งนี้ไปไหนคะ"].waitForExistence(timeout:6))
        XCTAssertTrue(app.staticTexts["Learn ไหน"].waitForExistence(timeout:6))
        tap("ModelSpeed")
        tap("0.5×")
        XCTAssertEqual(app.buttons["ModelSpeed"].label,"Speed 0.5×")
        tap("ListenSentence")
        app.navigationBars.buttons.element(boundBy:0).tap()
        XCTAssertTrue(app.textFields["BuildAnswer"].waitForExistence(timeout:6))
    }

    func testAtlasRoles() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:5) { tap("Skip") }
        app.tabBars.buttons["Speak"].tap()
        tap("Sounds & vowels")
        tap("Sound2")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Onset /k/'")).firstMatch.waitForExistence(timeout:5))
        tap("Step through position")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Step 1 of'")).firstMatch.waitForExistence(timeout:5))
        tap("Sound4")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Vowel /'")).firstMatch.waitForExistence(timeout:5))
        app.navigationBars.buttons.element(boundBy:0).tap()
        XCTAssertTrue(app.buttons["Sounds & vowels"].waitForExistence(timeout:5))
    }

    func testExploreScroll() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:5) { tap("Skip") }
        app.tabBars.buttons["Explore"].tap()
        tap("Reference")
        tap("WordFilters")
        tap("Ranks 101–200")
        app.swipeUp()
        let visible = app.buttons.allElementsBoundByIndex.filter {
            $0.identifier.hasPrefix("Word") && $0.frame.midY > 220 && $0.frame.midY < 560 && $0.isHittable
        }
        guard let row = visible.last else { return XCTFail("No visible rank") }
        let key = row.identifier
        let y = row.frame.midY
        row.tap()
        XCTAssertTrue(app.buttons["Example0"].waitForExistence(timeout:6))
        app.navigationBars.buttons.element(boundBy:0).tap()
        XCTAssertTrue(app.buttons[key].waitForExistence(timeout:6))
        XCTAssertEqual(app.buttons[key].frame.midY,y,accuracy:2)
        XCTAssertEqual(app.buttons["WordFilters"].label,"Ranks 101–200")
    }

    func testLibraryReturn() {
        learn()
        app.swipeUp()
        tap("LearnWords")
        tap("WordFilters")
        tap("First 100")
        let query = app.textFields["WordSearch"]
        query.tap()
        query.typeText("see")
        tap("Word0")
        tap("Example0")
        XCTAssertTrue(app.buttons["ListenSentence"].waitForExistence(timeout:8))
        tap("Compare มอง · look out · I can see the sea from here.")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label CONTAINS 'example/033 · block 3 · sense/0120 · มอง'")).firstMatch.waitForExistence(timeout:6))
        XCTAssertTrue(app.staticTexts["Learn มอง"].waitForExistence(timeout:5))
        XCTAssertTrue(app.staticTexts["จากที่นี่มองเห็นทะเล"].waitForExistence(timeout:8))
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("Sources & rights")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'th-TH/3.2'")).firstMatch.waitForExistence(timeout:8))
        for _ in 0..<3 { app.navigationBars.buttons.element(boundBy:0).tap() }
        XCTAssertTrue(query.waitForExistence(timeout:5))
        XCTAssertEqual(query.value as? String,"see")
        XCTAssertEqual(app.buttons["WordFilters"].label,"First 100")
    }

    func testLearningPack() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:8) { tap("Skip") }
        app.tabBars.buttons["Home"].tap()
        tap("Dictate")
        tap("Use example")
        tap("Explore text")
        tap("Build a question · draft")
        tap("ไป · go")
        tap("พรุ่งนี้ · tomorrow")
        tap("Move left · block 2 · พรุ่งนี้")
        tap("Remove block 2 · ไป")
        tap("ไป · go")
        tap("ไหน · where")
        tap("ครับ · polite")
        tap("Change polite ending")
        tap("Compare meaning")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Tomorrow · go · where. คะ'")).firstMatch.waitForExistence(timeout:5))
        tap("Try today from memory")
        XCTAssertFalse(app.buttons["ไป · go"].exists)
        let input = app.textFields["BuildAnswer"]
        input.tap()
        input.typeText("unknown")
        tap("Compare meaning")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label ENDSWITH 'No grade.'")).firstMatch.waitForExistence(timeout:5))
        tap("Compare · coming here")
        XCTAssertTrue(app.buttons["ListenSentence"].waitForExistence(timeout:8))
        app.navigationBars.buttons.element(boundBy:0).tap()
        XCTAssertTrue(app.buttons["Return to tomorrow"].waitForExistence(timeout:5))
        app.navigationBars.buttons.element(boundBy:0).tap()
        XCTAssertTrue(app.buttons["Style & situation"].waitForExistence(timeout:5))
    }

    func testJourney() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:5) { tap("Skip") }
        app.tabBars.buttons["Home"].tap()
        tap("Dictate")
        tap("Use example")
        tap("Explore text")
        tap("Style & situation")
        tap("Familiar · no ending")
        XCTAssertTrue(app.staticTexts["พรุ่งนี้ไปไหน"].waitForExistence(timeout:5))
        tap("ListenSentence")
        app.swipeUp()
        tap("ListenWord")
        tap("WordWriting")
        tap("Practise writing น")
        tap("FreeMode")
        XCTAssertFalse(app.staticTexts["WritingModel"].exists)
        let start = app.coordinate(withNormalizedOffset:CGVector(dx:0.22,dy:0.43))
        start.press(forDuration:0.2,thenDragTo:app.coordinate(withNormalizedOffset:CGVector(dx:0.30,dy:0.50)))
        tap("CheckSheet")
        XCTAssertTrue(app.buttons["RetryInk1"].waitForExistence(timeout:5))
        XCTAssertTrue(app.staticTexts["WritingModel"].exists)
        tap("RetryInk1")
        XCTAssertFalse(app.staticTexts["WritingModel"].exists)
        tap("TraceMode")
        start.press(forDuration:0.2,thenDragTo:app.coordinate(withNormalizedOffset:CGVector(dx:0.30,dy:0.50)))
        tap("FreeMode")
        XCTAssertFalse(app.staticTexts["WritingModel"].exists)
        XCTAssertTrue(app.buttons["RetryInk1"].exists)
        let second = app.coordinate(withNormalizedOffset:CGVector(dx:0.72,dy:0.43))
        second.press(forDuration:0.2,thenDragTo:app.coordinate(withNormalizedOffset:CGVector(dx:0.80,dy:0.50)))
        XCTAssertTrue(app.buttons["RetryInk2"].waitForExistence(timeout:5))
        tap("CheckSheet")
        tap("RetryInk2")
        XCTAssertFalse(app.staticTexts["WritingModel"].exists)
        XCTAssertTrue(app.buttons["RetryInk1"].exists)
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("SaveSentence")
        XCTAssertTrue(app.staticTexts["Saved to history. Choose reviews in History."].waitForExistence(timeout:8))
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("Cancel & erase")
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("OpenHistory")
        tap("Approve for review")
        tap("Review next · English to Thai")
        tap("I tried unaided · reveal")
        tap("Good")
        tap("Delete pair…")
        app.alerts.buttons["Delete"].tap()
        XCTAssertTrue(app.staticTexts["Your first review"].waitForExistence(timeout:8))
    }

    func testPilot() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:8) { tap("Skip") }
        app.tabBars.buttons["Home"].tap()
        tap("Dictate")
        tap("Use example")
        let draft = app.textFields["Transcript"]
        XCTAssertEqual(draft.value as? String,"Where are you going tomorrow?")
        draft.tap()
        draft.typeText("x")
        tap("Cancel & erase")
        XCTAssertFalse((draft.value as? String ?? "").hasSuffix("x"))
        tap("Use example")
        tap("Explore text")
        tap("Style & situation")
        tap("Polite question · คะ")
        XCTAssertTrue(app.staticTexts["พรุ่งนี้ไปไหนคะ"].waitForExistence(timeout:5))
        tap("Style & situation")
        tap("Official meeting")
        tap("Confirm an itinerary")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'This asks where'")).firstMatch.exists)
        tap("ListenSentence")
        app.swipeUp()
        tap("WordWriting")
        tap("Practise writing น")
        tap("FreeMode")
        tap("TraceMode")
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("Try from memory")
        XCTAssertFalse(app.staticTexts["พรุ่งนี้ไปไหนคะ"].exists)
        tap("Compare answer")
        XCTAssertTrue(app.staticTexts["พรุ่งนี้ไปไหนคะ"].exists)
        app.navigationBars.buttons.element(boundBy:0).tap()
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("SwitchInput")
        tap("Dictate")
        tap("Use example")
        tap("Explore text")
        XCTAssertTrue(app.staticTexts["Where are you going tomorrow?"].waitForExistence(timeout:6))
        tap("Style & situation")
        tap("Familiar · no ending")
        XCTAssertTrue(app.staticTexts["พรุ่งนี้ไปไหน"].waitForExistence(timeout:6))
    }

    func testSelectedReview() {
        continueAfterFailure = false
        app.launch()
        if app.buttons["Skip"].waitForExistence(timeout:8) { tap("Skip") }
        app.tabBars.buttons["Home"].tap()
        tap("OpenPractice")
        tap("SaveSentence")
        XCTAssertTrue(app.staticTexts["Saved to history. Choose reviews in History."].waitForExistence(timeout:8))
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("OpenHistory")
        XCTAssertTrue(app.buttons["Approve for review"].waitForExistence(timeout:8))
        XCTAssertFalse(app.buttons["Review next · English to Thai"].exists)
        tap("Postpone")
        XCTAssertTrue(app.staticTexts["On hold until you approve or dismiss it."].waitForExistence(timeout:8))
        tap("Approve for review")
        tap("Review next · English to Thai")
        tap("Show answer · practice only")
        XCTAssertFalse(app.buttons["Again"].exists)
        tap("Back without rating")
        tap("Review next · English to Thai")
        tap("I tried unaided · reveal")
        tap("Good")
        tap("Suspend")
        tap("Resume")
        tap("Edit meaning or Thai")
        let field = app.textFields.firstMatch
        XCTAssertTrue(field.waitForExistence(timeout:8))
        field.tap()
        field.typeText(" today")
        tap("Save correction")
        tap("Dismiss this version")
        let dismissed = app.staticTexts.matching(NSPredicate(format:"label ENDSWITH 'Dismissed'")).firstMatch
        XCTAssertTrue(dismissed.waitForExistence(timeout:8))
        app.terminate()
        app.launch()
        tap("OpenHistory")
        XCTAssertTrue(dismissed.waitForExistence(timeout:8))
        XCTAssertFalse(app.buttons["Approve for review"].exists)
        for _ in 0..<2 {
            tap("Delete pair…")
            app.alerts.buttons["Delete"].tap()
        }
        XCTAssertTrue(app.staticTexts["Your first review"].waitForExistence(timeout:8))
        app.navigationBars.buttons.element(boundBy:0).tap()
        app.tabBars.buttons["Learn"].tap()
        tap("WordRevision")
        XCTAssertTrue(app.staticTexts["0 due · 0 saved"].waitForExistence(timeout:8))
    }

    func testChallenge() {
        learn()
        tap("ChallengeStart")
        XCTAssertTrue(app.buttons["ChallengeChoice4"].waitForExistence(timeout:10))
        XCTAssertFalse(app.buttons["Open tone calculator"].exists)
        tap("ChallengeChoice0")
        tap("Open tone calculator")
        XCTAssertTrue(app.staticTexts.matching(NSPredicate(format:"label BEGINSWITH 'Starting from '")).firstMatch.waitForExistence(timeout:10))
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("ChallengeNext")
        app.terminate()
        learn()
        XCTAssertEqual(app.buttons["ChallengeStart"].firstMatch.label,"Resume challenge")
        tap("ChallengeStart")
        for i in 2...5 {
            tap("ChallengeChoice0")
            if i == 2 {
                tap("Open lesson")
                XCTAssertTrue(app.buttons["NextLesson"].exists || app.navigationBars["Grammar"].waitForExistence(timeout:10))
                app.navigationBars.buttons.element(boundBy:0).tap()
            }
            tap("ChallengeNext")
        }
        let total = app.staticTexts.matching(NSPredicate(format:"label ENDSWITH 'of 5 correct'")).firstMatch
        XCTAssertTrue(total.waitForExistence(timeout:10))
        let score = total.label
        if app.buttons["ChallengeReview"].exists {
            tap("ChallengeReview")
            tap("ChallengeChoice0")
            app.navigationBars.buttons.element(boundBy:0).tap()
            tap("ChallengeStart")
        }
        tap("ChallengeAgain")
        tap("ChallengeChoice0")
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("ChallengeStart")
        XCTAssertTrue(total.waitForExistence(timeout:10))
        XCTAssertEqual(total.label,score)
        app.navigationBars.buttons.element(boundBy:0).tap()
        tap("ChallengeTopic")
        tap("Grammar")
        tap("ChallengeChoice0")
        XCTAssertTrue(app.buttons["Open lesson"].waitForExistence(timeout:10))
    }

    func testLesson() {
        learn()
        tap("SnippetTopic")
        tap("Grammar")
        let title = app.staticTexts["SnippetTitle"].firstMatch.label
        let body = app.staticTexts["SnippetBody"].firstMatch
        let original = body.label
        tap("SnippetReveal")
        XCTAssertNotEqual(original,body.label)
        tap("SnippetReveal")
        XCTAssertEqual(original,body.label)
        tap("SnippetNext")
        XCTAssertNotEqual(title,app.staticTexts["SnippetTitle"].firstMatch.label)
        XCTAssertEqual(app.buttons["SnippetReveal"].firstMatch.label,"Reveal")
        let lesson = app.staticTexts["SnippetTitle"].firstMatch.label
        tap("SnippetOpen")
        XCTAssertTrue(app.staticTexts[lesson].firstMatch.waitForExistence(timeout:10))
    }

    func testWidgetRoutes() {
        continueAfterFailure = false
        app.terminate()
        func open(_ key: String, _ heading: String) {
            app.open(URL(string: "khaojai://snippet/v1/" + key)!)
            XCTAssertTrue(app.staticTexts[heading].firstMatch.waitForExistence(timeout: 15), heading)
        }
        open("grammar-e0b8ade0b8a2e0b988e0b8b2", "Negation")
        XCTAssertTrue(app.staticTexts["Before a verb, it means “don’t”."].firstMatch.waitForExistence(timeout: 5))
        tap("Try another question")
        XCTAssertTrue(app.buttons["ChallengeChoice0"].waitForExistence(timeout:10))
        open("system-e0b882e0b8b2", "Separate sound and class")
        XCTAssertTrue(app.staticTexts["ข is high class. ค is low class."].firstMatch.waitForExistence(timeout: 5))
        open("tone-e0b89be0b8b9", "Starting from ปู")
        XCTAssertTrue(app.staticTexts["Mid class · long vowel · live · no mark → Mid"].firstMatch.waitForExistence(timeout: 5))
        app.open(URL(string: "khaojai://snippet/v1/grammar-deadbeef")!)
        XCTAssertTrue(app.staticTexts["Starting from ปู"].firstMatch.exists)
        tap("Try another question")
        XCTAssertTrue(app.buttons["ChallengeChoice4"].waitForExistence(timeout:10))
    }

    func testLarge() {
        learn()
        tap("SnippetTopic")
        tap("Tone calculation")
        let word = app.staticTexts["SnippetTitle"].firstMatch.label.components(separatedBy:" · ")[0]
        app.staticTexts["SnippetBody"].firstMatch.tap()
        XCTAssertTrue(app.staticTexts["Starting from "+word].firstMatch.waitForExistence(timeout:10))
    }
}









