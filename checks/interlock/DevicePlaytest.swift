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
        let start=try waitState{$0.count==0 && $0.parts.allSatisfy{$0.visible}}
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
