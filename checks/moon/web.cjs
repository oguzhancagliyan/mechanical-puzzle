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
    async function inspect(stage, mode='dawn') {
      const rect = await canvas.boundingBox();
      assert(Math.abs(rect.y)<1 && Math.abs(rect.height-h)<1, JSON.stringify(rect));
      const shot = await page.screenshot({scale:'css',path:engine.name()+'-'+stage+'.png'});
      const {width,data} = PNG.sync.read(shot);
      let count=0, sum=0, sky=0, brass=0, emerald=0, broken=0;
      for(let row=0;row<h;row++) for(let col=0;col<width;col++) {
        const i=4*(row*width+col);
        const r=data[i], g=data[i+1], b=data[i+2];
        if(Math.abs(col-x)>w/2)continue;
        if(r>240 && b>240 && g<20)broken++;
        // Dawn has blue coastal sky; Eclipse has amber/twilight clouds; later locks use deep purple sky.
        if(Math.abs(col-x)>.39*w && Math.abs(row-h/2)<w*.2) {
          if(mode==='dawn' && b>130 && b-r>75)sky++;
          if(mode==='eclipse' && (r>90 && g>70 && b>85))sky++;
          if(mode==='classic' && b>130 && b-r>75)sky++;
        }
        if(Math.abs(row-h/2)>.38*w)continue;
        if(r>165 && g>93 && g<r*.9 && b<g*.75)brass++;
        if(row>h/2+w*.08 && g>95 && g>r*1.6 && b>55)emerald++;
        if(col>x+.04*w && col<x+.22*w && r>170 && r>g*1.65 && r>b*1.65) {
          count++;
          sum+=row;
        }
      }
      assert(broken<5, 'Unity shader fallback');
      if(mode==='dawn') assert(sky>w*w*.016, stage+' backdrop');
      if(mode==='eclipse') {
        assert(sky>w*w*.008, stage+' eclipse backdrop');
        assert(emerald>w*w*.012, stage+' missing emerald slider');
      }
      if(mode==='classic') assert(sky<=w*w*.016, stage+' unexpected bay backdrop');
      assert(brass>w*w*.019,stage+' missing brass key');
      if(mode!=='dawn')return;
      if(stage==='won')return assert(count<w*w*.002,'Slider still visible after release');
      assert(count>w*w*.015, 'Missing red slider');
      console.log(engine.name(),stage,rect.height,sum/count);
      return sum/count;
    }
    await page.waitForTimeout(1500);
    await press(x,h-w*144/390);
    await page.waitForTimeout(1000);
    const start=await inspect('start','dawn');
    assert(Math.abs(start-h/2)<w*.12);
    await page.waitForTimeout(5000);
    assert(Math.abs(await inspect('idle','dawn')-start)<2, 'Lock drifted');
    await press(x+w*.12,h/2+w*.19);
    await page.waitForTimeout(1000);
    assert(await inspect('move','dawn')>start+w*.035, 'Slider did not move down');
    await press(x-w*.37,h/2-w*.15);
    await page.waitForTimeout(1600);
    await inspect('won','dawn');
    await press(x,h-w*94/390);
    await page.waitForTimeout(1000);
    await inspect('eclipse','eclipse');
  } finally { await browser.close(); }
}
Promise.all([check(chromium,false),check(webkit,true)]).catch(e=>{console.error(e);process.exitCode=1});
