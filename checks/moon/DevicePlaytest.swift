import XCTest
import UIKit

class MoonPlayer: XCTestCase {
    let app=XCUIApplication(bundleIdentifier:"studio.gecme.moon")
    func pt(_ x:Double,_ y:Double) -> XCUICoordinate {
        app.coordinate(withNormalizedOffset:CGVector(dx:x/409,dy:y/890))
    }
    func shot(_ name:String) {
        Thread.sleep(forTimeInterval:0.42)
        let attachment=XCTAttachment(screenshot:app.screenshot())
        attachment.name=name
        attachment.lifetime = .keepAlways
        add(attachment)
        if name=="won" || name=="step6" || name.hasSuffix("Won") {
            // The advance button only exists after physical separation of the key.
            let image=app.screenshot().image.cgImage!
            let area=CGRect(x:Double(image.width)*0.22,y:Double(image.height)*0.85,width:6,height:6)
            let sample=image.cropping(to:area)!
            var pixel=[UInt8](repeating:0,count:4)
            let context=CGContext(data:&pixel,width:1,height:1,bitsPerComponent:8,bytesPerRow:4,
                space:CGColorSpaceCreateDeviceRGB(),bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
            context.draw(sample,in:CGRect(x:0,y:0,width:1,height:1))
            XCTAssertTrue(pixel[0]>215 && pixel[1]>180 && pixel[2]<210,"Missing victory button at \(name)")
        }
    }
    func tap(_ x:Double,_ y:Double) {
        pt(x,y).tap()
        Thread.sleep(forTimeInterval:0.3)
    }
    func testLocks(){
        app.launch()
        Thread.sleep(forTimeInterval:2)
        shot("start")
        pt(65,265).press(forDuration:0.1,thenDragTo:pt(195,307))
        shot("orbit")
        tap(214,798)
        shot("home")
        pt(249,430).press(forDuration:0.12,thenDragTo:pt(249,512))
        shot("free")
        tap(53,795)
        shot("undo")
        tap(254,534)
        shot("tap")
        pt(108,408).press(forDuration:0.15,thenDragTo:pt(20,390))
        Thread.sleep(forTimeInterval:0.6)
        shot("won")
        tap(210,773)
        shot("second")
        tap(321,803)
        shot("hint")
        for (i,point) in [(254,522),(81,406),(254,378),(254,544),(179,493),(35,388)].enumerated() {
            tap(Double(point.0),Double(point.1))
            if i<5 {tap(321,803)}
            else {Thread.sleep(forTimeInterval:0.8)}
            shot("step"+String(i+1))
        }
    }
    // Find the actual gold arrow on screen without querying the game or its solver.
    func follow() throws {
        let image=app.screenshot().image.cgImage!
        let width=409, height=890
        var data=[UInt8](repeating:0,count:width*height*4)
        data.withUnsafeMutableBytes { bytes in
            let context=CGContext(data:bytes.baseAddress,width:width,height:height,bitsPerComponent:8,
                bytesPerRow:width*4,space:CGColorSpaceCreateDeviceRGB(),
                bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
            context.draw(image,in:CGRect(x:0,y:0,width:width,height:height))
        }
        var best=(score:0,x:0,y:0)
        for y in stride(from:256,to:675,by:2) {
            for x in stride(from:22,to:388,by:2) {
                var score=0
                for dy in stride(from:-16,through:16,by:4) {
                    for dx in stride(from:-16,through:16,by:4) where dx*dx+dy*dy<=256 {
                        let i=((y+dy)*width+x+dx)*4
                        if data[i]>242 && data[i+1]>221 && data[i+1]<249 && data[i+2]>143 && data[i+2]<212 {
                            score+=1
                        }
                    }
                }
                if score>best.score {best=(score,x,y)}
            }
        }
        XCTAssertGreaterThan(best.score,23)
        tap(Double(best.x),Double(best.y))
    }
    func testNewLocks() throws {
        app.launch()
        Thread.sleep(forTimeInterval:2)
        tap(48,106)
        shot("menu")
        tap(204,455)
        for (id,steps) in [("shadow",4),("tide",6),("maze",8)] {
            shot(id)
            if id=="shadow" {
                pt(28,300).press(forDuration:0.1,thenDragTo:pt(385,300))
                shot("rear")
            }
            if id=="maze" {
                // Drive the actual pin up and left without asking for a hint.
                pt(313,472).press(forDuration:0.1,thenDragTo:pt(310,386))
                shot("vertical")
                pt(313,403).press(forDuration:0.1,thenDragTo:pt(228,401))
                shot("horizontal")
            }
            for step in (id=="maze" ? 3 : 1)...steps {
                tap(321,803)
                if id=="shadow" && step==1 {Thread.sleep(forTimeInterval:0.9)}
                if step==1 || step==3 || step==5 {shot(id+String(step))}
                try follow()
            }
            Thread.sleep(forTimeInterval:0.8)
            shot(id+"Won")
            tap(204,765)
        }
        shot("again")
    }
    func testSecondPage() throws {
        app.launch()
        Thread.sleep(forTimeInterval:2)
        tap(48,106)
        tap(340,245)
        shot("pageTwo")
        tap(204,318)
        for (id,steps) in [("lantern",4),("hook",4),("twins",5),("mosaic",8),("orbit",6)] {
            shot(id)
            if id=="orbit" {
                // Move the inner ring by its upper edge before following the remaining hints.
                pt(240,403).press(forDuration:0.12,thenDragTo:pt(163,407))
                shot("turn")
            }
            for step in (id=="orbit" ? 2 : 1)...steps {
                tap(321,803)
                if step==1 || step==3 || step==steps {shot(id+String(step))}
                try follow()
                if id=="twins" && step==2 {Thread.sleep(forTimeInterval:0.6)}
            }
            Thread.sleep(forTimeInterval:0.8)
            shot(id+"Won")
            tap(204,765)
        }
        shot("restart")
    }
    func testChapterThree() throws {
        app.launch()
        Thread.sleep(forTimeInterval:2)
        tap(48,106)
        tap(68,245)
        shot("pageThree")
        for (index,entry) in [("echo",6),("lift",5),("cocoon",7),("auger",7),("duet",9)].enumerated() {
            let (id,steps)=entry
            if index>0 {tap(48,106)}
            tap(204,318+Double(index)*80)
            shot(id)
            if id=="echo" {tap(130,445)} // Play the first note directly.
            for step in (id=="echo" ? 2 : 1)...steps {
                tap(321,803)
                if step==1 || step==3 || step==steps {shot(id+String(step))}
                try follow()
                if id=="cocoon" {Thread.sleep(forTimeInterval:0.42)}
            }
            Thread.sleep(forTimeInterval:0.8)
            shot(id+"Won")
        }
        tap(204,765)
        shot("backToStart")
    }
}
