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
        if name=="won" || name=="step6" {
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
}
