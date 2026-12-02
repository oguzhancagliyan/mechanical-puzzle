import XCTest

// The host serves the player's read-only JSON observations at /state.
// Every tap and drag below is a real XCTest event delivered by iOS.
final class DevicePlaytest: XCTestCase {
    struct Point: Decodable { var x,y: Double }
    struct Part: Decodable { var x,y,dx,dy,offset: Double; var visible,removed: Bool }
    struct Frame: Decodable {
        var selected,count,touches: Int; var yaw: Double; var won: Bool
        var parts: [Part]; var reset,hint,replay: Point
    }
    struct HintFrame: Decodable {
        var selected,count,touches: Int; var won,hasHint: Bool
        var yaw,hintTarget: Double; var parts: [Part]; var hint,guide,empty: Point
    }
    func hintState(_ ok: (HintFrame)->Bool) throws -> HintFrame {
        let end=Date().addingTimeInterval(10)
        repeat {
            let url=URL(string:"http://127.0.0.1:41937/state?t=\(Date().timeIntervalSince1970)")!
            if let data=try? Data(contentsOf:url),
               let frame=try? JSONDecoder().decode(HintFrame.self,from:data),ok(frame) {return frame}
            Thread.sleep(forTimeInterval:0.2)
        } while Date()<end
        throw NSError(domain:"No matching hint state",code:1)
    }

    func testSixPieceHintsAndEmptyDrag() throws {
        continueAfterFailure=false
        app.launchEnvironment["GECME_QA"]="1"
        app.launchArguments=["-gecmeQA"]
        app.launch()
        var frame=try hintState{$0.parts.count==6 && $0.count==0}
        let camera=frame
        drag(point(0.12,0.51),point(0.42,0.54))
        frame=try hintState{abs($0.yaw-camera.yaw)>2}
        XCTAssertTrue(frame.parts.allSatisfy{$0.offset==0})
        var usedReverse=false
        for turn in 0..<32 {
            if frame.won {break}
            point(frame.hint.x,frame.hint.y).tap()
            frame=try hintState{$0.hasHint}
            let piece=frame.parts[frame.selected]
            let delta=frame.hintTarget-piece.offset
            usedReverse = usedReverse || delta < 0
            XCTAssertGreaterThan(frame.guide.x,0)
            if turn==0 {shot("six-piece-hint")}
            let x=frame.guide.x,y=frame.guide.y
            let dx=piece.dx*(delta + (delta>0 ? 0.13 : -0.13))
            let dy=piece.dy*(delta + (delta>0 ? 0.13 : -0.13))
            let signX=x+dx<0.02 || x+dx>0.98
            if signX {
                // A new hint can be dragged from a nearer grip when the empty anchor is at the edge.
                XCTAssertTrue(piece.visible)
                drag(point(piece.x,piece.y),point(max(0.02,min(0.98,piece.x+dx)),max(0.08,min(0.94,piece.y+dy))))
            } else {
                drag(point(x,y),point(x+dx,max(0.08,min(0.94,y+dy))))
            }
            let old=frame.touches
            frame=try hintState{$0.touches>old}
            Thread.sleep(forTimeInterval:0.45)
            frame=try hintState{_ in true}
        }
        XCTAssertTrue(frame.won)
        XCTAssertTrue(usedReverse)
        shot("six-piece-solved")
    }

    let app = XCUIApplication(bundleIdentifier: "studio.gecme.interlock")

    func state() throws -> Frame {
        let url = URL(string: "http://127.0.0.1:41937/state?t=\(Date().timeIntervalSince1970)")!
        return try JSONDecoder().decode(Frame.self, from: Data(contentsOf: url))
    }
    func point(_ x: Double, _ y: Double) -> XCUICoordinate {
        app.coordinate(withNormalizedOffset: CGVector(dx:x,dy:y))
    }
    func waitState(_ ok: (Frame)->Bool) throws -> Frame {
        let end=Date().addingTimeInterval(12)
        repeat {
            if let f=try? state(), ok(f) {return f}
            Thread.sleep(forTimeInterval: 0.25)
        } while Date()<end
        throw NSError(domain:"No matching game state",code:1)
    }
    func drag(_ start: XCUICoordinate,_ end: XCUICoordinate) {
        start.press(forDuration:0.10,thenDragTo:end,withVelocity:.fast,thenHoldForDuration:0.10)
        Thread.sleep(forTimeInterval:0.40)
    }
    func move(_ i:Int,_ amount:Double) throws {
        let p=try state().parts[i]
        XCTAssertTrue(p.visible,"Piece \(i) needs a reachable onscreen grip")
        let toX=max(0.025,min(0.975,p.x+amount*p.dx))
        let toY=max(0.085,min(0.92,p.y+amount*p.dy))
        drag(point(p.x,p.y),point(toX,toY))
    }
    func shot(_ name: String) {
        let image = XCTAttachment(screenshot: app.screenshot())
        image.name=name; image.lifetime = .keepAlways;add(image)
    }
    func testCompletePuzzleByTouch() throws {
        continueAfterFailure=false
        app.launchEnvironment["GECME_QA"]="1"
        app.launchArguments=["-gecmeQA"]
        app.launch()
        let initial=try waitState{$0.count==0}
        try XCTSkipUnless(initial.parts.count == 3, "Three-piece regression fixture")
        let start=try waitState{$0.parts.allSatisfy{$0.visible}}
        shot("assembled")
        try move(0,1.5)
        var f=try waitState{$0.selected==0 && $0.touches>0}
        XCTAssertEqual(f.parts[0].offset,0,accuracy:0.001)
        drag(point(0.05,0.43),point(0.25,0.46))
        f=try waitState{abs($0.yaw-start.yaw)>2}
        point(f.reset.x,f.reset.y).tap()
        f=try waitState{$0.selected == -1 && abs($0.yaw-start.yaw)<0.5}
        point(f.hint.x,f.hint.y).tap()
        _=try waitState{$0.selected==2}
        try move(2,0.7)
        f=try waitState{$0.parts[2].offset>0.15 && $0.parts[2].offset<1.5}
        let partial=f.parts[2].offset
        try move(2,-0.45)
        _=try waitState{$0.parts[2].offset<partial-0.1}
        for i in [2,1,0] {
            for _ in 0..<10 {
                if try state().parts[i].removed {break}
                try move(i,2.0)
            }
            f=try waitState{$0.parts[i].removed}
            XCTAssertEqual(f.count,3-i)
        }
        XCTAssertTrue(f.won);shot("solved")
        point(f.replay.x,f.replay.y).tap()
        _=try waitState{!$0.won && $0.count==0 && $0.parts.allSatisfy{$0.offset==0}}
    }
}
