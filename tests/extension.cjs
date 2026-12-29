// Load the unpacked MV3 package into an isolated Chrome for Testing profile.
// Route every HTTP request locally. No real portal session or network traffic.
const {chromium}=require('playwright-core');
const {resolve}=require('path');
const {createHash}=require('crypto');
const assert=require('node:assert/strict');
(async()=>{
  const dir=resolve(process.env.QA_EXTENSION || 'web-extension');
  const id=createHash('sha256').update(dir).digest('hex').slice(0,32).replace(/./g,n=>String.fromCharCode(97+parseInt(n,16)));
  const ctx=await chromium.launchPersistentContext('',{
    executablePath:process.env.QA_CHROME,headless:true,
    args:['--disable-background-networking','--disable-extensions-except='+dir,'--load-extension='+dir]
  });
  try {
    await ctx.route(/^https?:/,r=>r.request().url()==='https://kekhaivtvl.dcs.vn/qa-fixture'?
      r.fulfill({status:200,contentType:'text/html; charset=utf-8',
        body:'<table><tr><th>Mã đơn vị</th><th>Tên đơn vị</th></tr><tr><td>XA01</td><td>Kiểm thử</td></tr></table>'}):r.abort());
    const portal=await ctx.newPage();
    await portal.goto('https://kekhaivtvl.dcs.vn/qa-fixture');
    const popup=await ctx.newPage();
    popup.setDefaultTimeout(5000);
    const errors=[];
    popup.on('pageerror',e=>errors.push(String(e)));
    await popup.goto('chrome-extension://'+id+'/popup.html');
    assert.equal(await popup.evaluate(()=>chrome.runtime.getManifest().version),'0.2.2');
    await popup.fill('#unitCode','XA01');
    await popup.fill('#unitName','Khác tên trên cổng');
    await portal.bringToFront();
    await popup.evaluate(()=>document.querySelector('[data-action=scan]').click());
    await popup.waitForFunction(()=>document.getElementById('result').textContent.includes('Khớp 1 dòng'));
    const log=await popup.evaluate(async()=>(await chrome.storage.session.get('log')).log);
    assert.equal(log.length,1);
    assert(!JSON.stringify(log).includes('https:'));
    assert.deepEqual(errors,[]);
    console.log('PASS Chrome MV3: manifest, isolated content script, exact row, session log, no portal requests forwarded');
  }finally{await ctx.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
