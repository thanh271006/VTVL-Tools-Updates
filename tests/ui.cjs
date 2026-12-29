const {chromium}=require('playwright-core');
const {resolve}=require('path');
const {pathToFileURL}=require('url');
const assert=require('node:assert/strict');
const fs=require('fs');
const file=name=>pathToFileURL(resolve(name)).href;
const out='artifacts/qa-work';
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.QA_CHROME,headless:true});
 try{
 const errors=[];
 for(const mode of ['password','batch']){
  const page=await browser.newPage();
  page.on('pageerror',err=>errors.push(String(err)));
  await page.addInitScript(()=>{
   window.sent=[];
   window.chrome=window.chrome||{};
   window.chrome.webview={postMessage:x=>sent.push(x),addEventListener:(k,fn)=>window.deliver=(type,data)=>fn({data:{type,data}})};
  });
  await page.goto(file('shared-ui/index.html')+'?mode='+mode);
  assert(await page.isDisabled('#start'));
  await page.evaluate(()=>deliver('state',{busy:false,loaded:false}));
  await page.click('#checkWindow');
  assert.deepEqual(await page.evaluate(()=>sent.at(-1)),{type:'checkWindow'});
  await page.evaluate(()=>{
    deliver('windowCheck',{ok:false,message:'Chưa nhận diện đúng màn đăng nhập.'});
    deliver('state',{busy:false,loaded:true,needsCheck:true});
  });
  assert(await page.isDisabled('#start'));
  assert.equal(await page.innerText('#windowNote'),'Chưa nhận diện đúng màn đăng nhập.');
  await page.evaluate(()=>deliver('windowCheck',{ok:true,message:'Đã nhận diện 2 ô nhập và nút Đăng nhập. Chưa nhập dữ liệu. Giữ nguyên cửa sổ này.'}));
  await page.evaluate(mode=>{
    deliver('state',{busy:false,loaded:true,needsPassword:mode==='password',version:'0.2.2'});
    deliver('file',{name:'Danh sách thử nghiệm.csv',count:2});
  },mode);
  if(mode==='password'){
    assert(await page.isDisabled('#start'));
    await page.fill('#password','qa-only');
  }
  await page.click('#start');
  assert.equal(await page.evaluate(()=>Object.hasOwn(sent.at(-1),'password')),mode==='password');
  assert.equal(await page.inputValue('#password'),'');
  await page.evaluate(()=>{
    deliver('state',{busy:true,loaded:true,canStop:true});
    deliver('status',{text:'Đang xử lý',tone:'busy'});
  });
  assert(await page.isDisabled('#chooseFile') && await page.isDisabled('#start') && await page.isEnabled('#stop'));
  assert(await page.isDisabled('#checkWindow'));
  await page.click('#stop');
  assert.equal(await page.evaluate(()=>sent.at(-1).type),'stop');
  await page.evaluate(()=>{
    deliver('metrics',{metricSuccess:1,metricFailed:1,metricCurrent:'1/2'});
    deliver('row',{code:'XA01',name:'<img src=bad>',status:'Đã dừng',step:'Đối chiếu',line:3,message:'Lỗi kiểm thử',tone:'failed'});
    deliver('status',{text:'Dừng ở dòng 3',tone:'bad'});
    deliver('state',{busy:false,loaded:false,hasReport:true,version:'0.2.2'});
  });
  assert.equal(await page.locator('#rows img').count(),0);
  assert((await page.innerText('#rows')).includes('XA01'));
  assert((await page.innerText('#metricSuccessNote')).includes('50%'));
  assert(await page.isEnabled('#export') && await page.isDisabled('#start'));
  for(const width of [1440,1024,800,540,390]){
    await page.setViewportSize({width,height:850});
    assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),mode+' overflow '+width);
    if(width===1024)await page.screenshot({path:out+'/'+mode+'.png',fullPage:true});
  }
  console.log(mode,'OK: bridge, input, stop, progress, rows, report, 5 widths');
  if (mode==='batch'){
    await page.evaluate(()=>{
      deliver('clear');
      deliver('file',{name:'Ha_Noi_CP-T01X00000.00.U001_Don_vi_thu_nghiem.xlsx',count:1});
      deliver('dossier',{code:'CP-T01X00000.00.U001',name:'Trung tâm thử nghiệm',period:'01/10/2025–30/09/2026',rows:34,warning:'Biểu thiếu dữ liệu. Kiểm tra trong tệp gốc.'});
      deliver('state',{busy:false,loaded:true,version:'0.2.2'});
    });
    await page.click('#portal');
    assert.deepEqual(await page.evaluate(()=>sent.at(-1)),{type:'portal'});
    await page.evaluate(()=>deliver('folders',[{name:'A',error:'Thiếu'},{name:'B',error:''}]));
    assert.equal(await page.locator('#units').evaluate(el=>el.selectedIndex),1);
    await page.fill('#unitCode','CP-T01X00000.00.U0010');
    assert(await page.isDisabled('#start') && await page.isDisabled('#copyWeb'));
    await page.fill('#unitCode','CP-T01X00000.00.U001');
    await page.fill('#unitUser','pheduyet_demo');
    await page.fill('#unitPassword','qa-dummy');
    await page.check('#reviewed');
    assert(await page.isDisabled('#start'));
    await page.uncheck('#reviewed');
    await page.fill('#unitUser','kekhai_demo');
    assert(await page.isDisabled('#start'));
    await page.check('#reviewed');
    assert(await page.isEnabled('#start'));
    await page.evaluate(()=>deliver('dossier',{code:'CP-T01X00000.00.U001',name:'',period:'01/10/2025–30/09/2026',rows:34,warning:''}));
    assert(await page.isHidden('#reviewBox'));
    assert(await page.isEnabled('#start'));
    assert.equal(await page.innerText('#unitTitle'),'Hồ sơ đơn vị');
    await page.evaluate(()=>deliver('state',{busy:false,loaded:true,needsCheck:true}));
    assert(await page.isDisabled('#start'));
    assert.match(await page.innerText('#directCheck'),/kiểm tra lại cửa sổ/);
    await page.evaluate(()=>deliver('state',{busy:false,loaded:true,needsCheck:false}));
    assert(await page.isEnabled('#start'));
    await page.click('#copyWeb');
    assert.deepEqual(await page.evaluate(()=>sent.at(-1)),{type:'copyWeb',unitCode:'CP-T01X00000.00.U001'});
    for(const width of [390,540,800,1024,1440]) {
      await page.setViewportSize({width,height:900});
      assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'dossier overflow '+width);
      if(width===1024) await page.screenshot({path:out+'/direct.png'});
    }
    await page.click('#start');
    assert.equal(await page.inputValue('#unitPassword'),'');
    assert.equal(await page.evaluate(()=>sent.at(-1).username),'kekhai_demo');
    await page.evaluate(()=>deliver('clear'));
    assert(await page.isHidden('#direct'));
    console.log('Direct dossier preview and safeguards OK');
  }
  await page.close();
 }
 const page=await browser.newPage({viewport:{width:560,height:600}});
 page.on('pageerror',err=>errors.push(String(err)));
 await page.setContent('<table><tr><th>Mã đơn vị</th><th>Nhóm</th><th>Kỳ</th><th>Phiên bản</th><th>Thao tác</th></tr><tr><td>XA010</td><td>A</td><td>2026</td><td>1</td><td><button>Phê duyệt</button></td></tr></table>');
 await page.evaluate(()=>{
   window.clicks=0;document.onclick=()=>clicks++;
   window.chrome.runtime={id:'qa',onMessage:{addListener:fn=>window.reviewCase=fn}};
   window.run=()=>{let answer;reviewCase({type:'REVIEW',action:'approve',item:{unit_code:'XA01',unit_name:'Tên không có trên cổng',period:'2026',group:'A',version:'1'}},{id:'qa'},res=>answer=res);return answer?.ok};
 });
 for(const f of ['fields','content'])await page.addScriptTag({path:'web-extension/'+f+'.js'});
 const checks=await page.evaluate(()=>{
   const r=document.querySelectorAll('tr')[1];
   const values=[run()];
   r.cells[0].innerText='XA01';values.push(run());
   r.querySelector('button').textContent='Hủy phê duyệt';values.push(run());
   r.querySelector('button').textContent='Phê duyệt';r.cells[1].innerText='B';values.push(run());
   r.cells[1].innerText='A';r.parentNode.appendChild(r.cloneNode(true));values.push(run());
   r.hidden=true;values.push(run());
   document.body.insertAdjacentHTML('beforeend','<dialog open>Hộp thoại</dialog>');values.push(run());
   return [values,clicks];
 });
 assert.deepEqual(checks,[[false,true,false,false,false,true,false],0]);
 console.log('Portal: 7 cases, zero action clicks');
 await page.addInitScript(()=>{
   const store={};
   chrome.runtime={getManifest:()=>({version:'0.2.2'})};
   chrome.tabs={query:async()=>[{url:'https://kekhaivtvl.dcs.vn/',id:1}],sendMessage:async()=>null};
   chrome.storage={session:{get:async()=>store,set:async data=>Object.assign(store,data),remove:async keys=>keys.forEach(k=>delete store[k])}};
 });
 await page.goto(file('web-extension/popup.html'));
 assert.equal(await page.evaluate(()=>XLSX.version),'0.20.3');
 const paste=async text=>page.evaluate(value=>{
   const data=new DataTransfer();
   data.setData('text/plain',value);
   document.querySelector('#transfer').dispatchEvent(new ClipboardEvent('paste',{bubbles:true,cancelable:true,clipboardData:data}));
 },text);
 for(const id of ['group','version','packageCode'])await page.fill('#'+id,'A');
 await paste(JSON.stringify({unit_code:'XA009',unit_name:'Đơn vị thử',period:'01/10/2025–30/09/2026'}));
 assert.equal(await page.inputValue('#unitCode'),'XA009');
 assert.equal(await page.inputValue('#period'),'01/10/2025–30/09/2026');
 for(const id of ['group','version','packageCode'])assert.equal(await page.inputValue('#'+id),'');
 await paste(JSON.stringify({unit_code:'XA012',period:'2026'}));
 assert.equal(await page.inputValue('#unitCode'),'XA012');
 assert.equal(await page.inputValue('#unitName'),'');
 await paste(JSON.stringify({unit_code:'XA009',unit_name:'Đơn vị thử',period:'2026',password:'qa-dummy'}));
 assert.equal(await page.inputValue('#unitCode'),'');
 assert.equal(await page.inputValue('#transfer'),'');
 assert(!(await page.innerText('body')).includes('qa-dummy'));
 console.log('Chrome transfer: accepted metadata, cleared stale fields, rejected secrets');
 await page.fill('#unitCode','XA01');
 await page.click('[data-action="scan"]');
 assert((await page.innerText('#result')).includes('Mất phản hồi'));
 const upload=async data=>{
   await page.setInputFiles('#queueFile',{name:'qa.csv',mimeType:'text/csv',buffer:Buffer.from(data)});
   await page.click('#load');
   await page.waitForFunction(()=>!busy);
   console.log('CSV QA', await page.innerText('#result'));
 };
 await upload('unit_code,group,period,version\n001,A,2026,1');
 assert.equal(await page.innerText('#queueCount'),'1');
 assert.equal(await page.evaluate(()=>queue[0].unit_code),'001');
 await upload('unit_code,unit_name,period\n001,A,2026\n001,B,2026');
 assert.equal(await page.innerText('#queueCount'),'0');
 assert((await page.innerText('#result')).includes('Trùng định danh'));
 await upload('unit_code,password\n001,qa');
 assert.equal(await page.innerText('#queueCount'),'0');
 assert(await page.isDisabled('#runQueue'));
 assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'extension overflow');
 await page.screenshot({path:out+'/popup.png',fullPage:true});
 assert.deepEqual(errors,[]);
 console.log('Popup: SheetJS, null response, CSV, stale queue, privacy, layout OK');
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
