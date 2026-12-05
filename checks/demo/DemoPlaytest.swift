import XCTest

final class DemoPlaytest: XCTestCase {
    struct Point: Decodable { let x,y: Double }
    struct Part: Decodable { let x,y,dx,dy,offset: Double; let visible,removed: Bool }
    struct Frame: Decodable {
        let level,selected,count,touches,blockers: Int
        let won,hasHint,canUndo,menuOpen: Bool
        let menuPage,analyticsEvents: Int
        let hintTarget,yaw,pitch,zoom: Double
        let lang: String
        let completed:[Bool]
        let parts:[Part]
        let levels,first,next,hint,undo,view,guide,reset,pageNext,pagePrev,langButton: Point
        let emptyPoints,levelRows: [Point]
    }
    let app = XCUIApplication(bundleIdentifier:"studio.gecme.interlock")

    func point(_ x:Double,_ y:Double)->XCUICoordinate {
        app.coordinate(withNormalizedOffset:CGVector(dx:x,dy:y))
    }
    func tap(_ p:Point) { point(p.x,p.y).tap() }
    func frame(line: UInt = #line, _ predicate: (Frame)->Bool) throws -> Frame {
        let deadline=Date().addingTimeInterval(10)
        repeat {
            let url=URL(string:"http://127.0.0.1:41937/state?t=\(Date().timeIntervalSince1970)")!
            if let data=try? Data(contentsOf:url),let f=try? JSONDecoder().decode(Frame.self,from:data),
               predicate(f) {return f}
            Thread.sleep(forTimeInterval:0.20)
        } while Date()<deadline
        throw NSError(domain:"Geçme state timeout at line \(line)",code:1)
    }
    func drag(_ x:Double,_ y:Double,_ x2:Double,_ y2:Double) {
        point(x,y).press(forDuration:0.10,thenDragTo:point(x2,y2),withVelocity:.fast,thenHoldForDuration:0.08)
    }
    func capture(_ name:String) {
        let attachment=XCTAttachment(screenshot:app.screenshot())
        attachment.name=name; attachment.lifetime = .keepAlways;add(attachment)
    }
    func testFiveLevels() throws {
        continueAfterFailure=false
        app.launchArguments=["-gecmeQA"]; app.launchEnvironment=["GECME_QA":"1"]; app.launch()
        var f=try frame{_ in true}
        tap(f.levels)
        f=try frame{$0.menuOpen}
        capture("menu-initial-lang-\(f.lang)")
        let firstLang=f.lang
        tap(f.langButton)
        f=try frame{$0.menuOpen && $0.lang != firstLang}
        capture("menu-switched-lang-\(f.lang)")
        tap(f.langButton)
        f=try frame{$0.menuOpen && $0.lang == firstLang}
        f=try turnPage(f,to:0)
        tap(f.first)
        f=try frame{$0.level==0 && $0.count==0}
        capture("first-level-camera-instruction")
        let initial=f
        let locked=f.parts[0]
        XCTAssertTrue(locked.visible)
        tap(Point(x:locked.x,y:locked.y))
        f=try frame{$0.selected==0}
        capture("selected-block")
        drag(f.guide.x,f.guide.y,f.guide.x+locked.dx*0.9,f.guide.y+locked.dy*0.9)
        f=try frame{$0.blockers != 0}
        XCTAssertEqual(f.parts[0].offset,0,accuracy:0.001)
        capture("blocked-contact")
        let empty=try XCTUnwrap(f.emptyPoints.first { $0.x < 0.4 })
        drag(empty.x,empty.y,empty.x+0.25,min(0.75,empty.y+0.06))
        f=try frame{abs($0.yaw-initial.yaw)>5}
        XCTAssertEqual(f.selected,0)
        XCTAssertTrue(f.parts.allSatisfy{$0.offset==0})
        app.pinch(withScale:1.6,velocity:1)
        f=try frame{$0.zoom>1.1}
        XCTAssertEqual(f.selected,0)
        XCTAssertTrue(f.parts.allSatisfy{$0.offset==0})
        let zoomIn=f.zoom
        app.pinch(withScale:0.75,velocity:-1)
        f=try frame{$0.zoom<zoomIn-0.08}
        XCTAssertEqual(f.selected,0)
        tap(f.view)
        f=try frame{abs($0.zoom-1)<0.01 && abs($0.yaw-initial.yaw)<0.5}
        XCTAssertEqual(f.selected,0)
        for _ in 0..<3 {
            if f.pitch>185 && f.pitch<350 { break }
            let underside=try XCTUnwrap(f.emptyPoints.first {
                $0.y>0.6 && $0.x<0.23
            })
            let touches=f.touches
            drag(underside.x,underside.y,underside.x,0.30)
            f=try frame{$0.touches>touches}
        }
        XCTAssertTrue(f.pitch>185 && f.pitch<355, "Camera should reach the underside")
        XCTAssertEqual(f.selected,0)
        XCTAssertTrue(f.parts.allSatisfy{$0.offset==0})
        capture("underside")
        tap(f.reset)
        f=try frame{$0.selected == -1 && $0.count == 0}
        var signedExits=Set<Int>()
        for level in 0..<5 {
            XCTAssertEqual(f.level,level)
            for move in 0..<80 {
                if f.won {break}
                tap(f.hint);f=try frame{$0.hasHint}
                if move==0 {capture("demo-\(level+1)-first-hint")}
                let piece=f.parts[f.selected]
                let delta=f.hintTarget-piece.offset
                let extra=(delta>0 ? 0.18 : -0.18)
                let dx=piece.dx*(delta+extra),dy=piece.dy*(delta+extra)
                let x=f.guide.x,y=f.guide.y
                let last=f.touches
                drag(x,y,max(0.025,min(0.975,x+dx)),max(0.15,min(0.87,y+dy)))
                _=try frame{$0.touches>last}
                Thread.sleep(forTimeInterval:0.32)
                f=try frame{_ in true}
            }
            XCTAssertTrue(f.won)
            XCTAssertTrue(f.completed[level])
            for part in f.parts where part.removed { signedExits.insert(part.offset>0 ? 1 : -1) }
            capture("demo-\(level+1)-cleared")
            if level<4 {tap(f.next);f=try frame{$0.level==level+1 && $0.count==0}}
        }
        XCTAssertEqual(signedExits,Set([-1,1]))
        app.terminate(); app.launch()
        f=try frame{$0.level==4 && $0.completed.count==30}
        XCTAssertTrue(f.completed.prefix(5).allSatisfy{$0})
        // Reopening reloads the solved level at its initial position. Select
        // the second catalog page to verify live hints and Undo on level six.
        tap(f.levels)
        f=try frame{$0.menuOpen && $0.menuPage==0}
        tap(f.pageNext)
        f=try frame{$0.menuPage==1}
        tap(f.first)
        f=try frame{$0.level==5 && !$0.menuOpen && !$0.canUndo}
        tap(f.hint)
        f=try frame{$0.level==5 && $0.hasHint && $0.selected>=0}
        capture("level-six-live-hint")
        let hPiece=f.parts[f.selected]
        let hDelta=f.hintTarget-hPiece.offset
        let hExtra=(hDelta>0 ? 0.18 : -0.18)
        let hdx=hPiece.dx*(hDelta+hExtra),hdy=hPiece.dy*(hDelta+hExtra)
        let hx=f.guide.x,hy=f.guide.y
        let hLast=f.touches
        drag(hx,hy,max(0.025,min(0.975,hx+hdx)),max(0.15,min(0.87,hy+hdy)))
        _=try frame{$0.touches>hLast}
        Thread.sleep(forTimeInterval:0.35)
        f=try frame{$0.canUndo}
        XCTAssertTrue(f.count>0 || f.parts.contains{abs($0.offset)>0.05})
        capture("level-six-before-undo")
        tap(f.undo)
        f=try frame{!$0.canUndo && $0.count==0}
        XCTAssertTrue(f.parts.allSatisfy{!$0.removed && abs($0.offset)<0.001})
        XCTAssertGreaterThanOrEqual(f.analyticsEvents, 5)
        capture("level-six-after-undo")
    }

    func turnPage(_ current:Frame,to target:Int) throws -> Frame {
        var f=current
        while f.menuPage != target {
            let forward=f.menuPage<target
            let page=f.menuPage+(forward ? 1 : -1)
            tap(forward ? f.pageNext : f.pagePrev)
            f=try frame{$0.menuOpen && $0.menuPage==page}
        }
        return f
    }

    func testTwentyLevelCatalog() throws {
        continueAfterFailure=false
        app.launchArguments=["-gecmeQA"]; app.launchEnvironment=["GECME_QA":"1"]; app.launch()
        var f=try frame{$0.completed.count==30}
        // Navigate across all three collections (pages 1..5: levels 6..30).
        for level in [5, 10, 14, 19, 20, 24, 29] {
            tap(f.levels)
            f=try frame{$0.menuOpen}
            f=try turnPage(f,to:level/5)
            tap(f.levelRows[level%5])
            f=try frame{$0.level==level && !$0.menuOpen}
            XCTAssertFalse(f.hasHint)
            XCTAssertGreaterThanOrEqual(f.parts.count,3)
            XCTAssertTrue(f.parts.allSatisfy{!$0.removed && $0.offset==0})
            if level==20 {
                // Tap Hint on L21 (Corner) so we visually verify the 2-axis Corner Slide indicator!
                tap(f.hint)
                f=try frame{$0.level==20 && $0.hasHint && $0.selected>=0}
                capture("catalog-level-21-corner-hint")
            } else if level==10 || level==19 || level==29 {
                capture("catalog-level-\(level+1)")
            }
        }
    }
}
