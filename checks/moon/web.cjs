// With playwright-core, pngjs, Chrome and Playwright WebKit installed:
// node checks/moon/web.cjs http://localhost:17915/
const assert = require('node:assert/strict');
const {chromium, webkit} = require('playwright-core');
const {PNG} = require('pngjs');

async function check(engine, mobile) {
  const browser = await engine.launch(mobile ? {} : {channel:'chrome'});
  try {
    // At 54vh and DPR 2, 367.1875 CSS pixels round to 734 backing pixels.
    // An intrinsic grid row previously grew by half a pixel every frame.
    const viewport = mobile ? {width:390,height:844} : {width:1336,height:680};
    const page = await browser.newPage({viewport, deviceScaleFactor:2, hasTouch:mobile, isMobile:mobile});
    await page.goto(process.argv[2]);
    await page.waitForSelector('#load', {state:'detached',timeout:60000});
    const canvas = page.locator('#game');
    const box = await canvas.boundingBox();
    const x = viewport.width/2, h = viewport.height, w = box.width;
    const press = (x,y) => mobile ? page.touchscreen.tap(x,y) : page.mouse.click(x,y,{delay:180});
    async function slider(stage) {
      const rect = await canvas.boundingBox();
      assert(Math.abs(rect.y)<1 && Math.abs(rect.height-h)<1, JSON.stringify(rect));
      const shot = await page.screenshot({scale:'css',path:engine.name()+'-'+stage+'.png'});
      const {width,data} = PNG.sync.read(shot);
      let count=0, sum=0;
      for(let row=0;row<h;row++) for(let col=0;col<width;col++) {
        const i=4*(row*width+col);
        if(data[i]>190 && data[i+1]<155 && data[i+2]>75 && data[i+2]<160) {
          count++;
          sum+=row;
        }
      }
      assert(count>w*w*.015, 'Missing red slider');
      console.log(engine.name(),stage,rect.height,sum/count);
      return sum/count;
    }
    await page.waitForTimeout(1500);
    await press(x,h-w*144/390);
    await page.waitForTimeout(1000);
    const start=await slider('start');
    assert(Math.abs(start-h/2)<w*.12);
    await page.waitForTimeout(5000);
    assert(Math.abs(await slider('idle')-start)<2, 'Lock drifted');
    await press(x+w*.12,h/2+w*.19);
    await page.waitForTimeout(1000);
    assert(await slider('move')>start+w*.035, 'Slider did not move down');
  } finally { await browser.close(); }
}
Promise.all([check(chromium,false),check(webkit,true)]).catch(e=>{console.error(e);process.exitCode=1});
