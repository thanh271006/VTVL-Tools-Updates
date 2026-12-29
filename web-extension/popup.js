'use strict';
const $=id=>document.getElementById(id);
const memory=chrome.storage.session;
const controls=[...document.querySelectorAll('button,input,select')];
const build=chrome.runtime.getManifest().version;
const repo='thanh271006/VTVL-Tools-Updates';
const tips={
  scan:'Đối chiếu các cột trên cổng.',
  return:'Kiểm tra đúng cấp, đúng phạm vi và nhập lý do trả lại.',
  approve:'Kiểm tra hồ sơ, ý kiến, nhóm và phiên bản trước khi duyệt.',
  package_send:'Đối chiếu đầy đủ các đơn vị đã duyệt trong nhóm và kỳ, kể cả các trang khác, trước khi đóng gói.'
};
let queue=[],log=[],busy=false,loaded='';
function show(message,ok=true){
  $('result').textContent=message;
  $('result').className=ok?'ok':'bad';
  $('connectionState').textContent=message.split('\n')[0];
  $('connectionDot').className='status-dot '+(ok?'ok':'bad');
}
function render(){
  for(const control of controls) control.disabled=busy;
  $('queueCount').textContent=String(queue.length);
  $('queueInfo').textContent=queue.length?'Đã nạp '+queue.length+' dòng.':'Chưa có hàng đợi.';
  $('fileName').textContent=loaded || $('queueFile').files[0]?.name || 'Chưa chọn tệp';
  $('load').disabled=busy || !$('queueFile').files.length || !!loaded;
  $('runQueue').disabled=busy || !queue.length;
  $('download').disabled=busy || !log.length;
}
async function lock(task){
  if(busy)return;
  busy=true;render();
  try { await task(); }
  catch(err){show(err instanceof Error ? err.message : 'Không thể xử lý. Kiểm tra lại tệp hoặc trang.',false);}
  finally {busy=false;render();}
}
async function parse(file){
  if(!file || !file.size || file.size>2000000) throw new Error('Chọn tệp từ 1 byte đến 2 MB.');
  if(/\.json$/i.test(file.name)){
    let rows;
    try { rows=JSON.parse(await file.text()); } catch { throw new Error('Tệp JSON không hợp lệ.'); }
    if(!Array.isArray(rows)|| !rows.length || rows.some(r=>!r || typeof r!=='object' || Array.isArray(r))) throw new Error('JSON phải là danh sách hồ sơ.');
    const keys=[...new Set(rows.flatMap(r=>Object.keys(r)))];
    return fromTable([keys,...rows.map(r=>keys.map(k=>r[k]??''))]);
  }
  if(!/\.(xlsx|xlsm|csv)$/i.test(file.name))throw new Error('Cần tệp Excel, CSV hoặc JSON.');
  let lines;
  try {
    const csv=/\.csv$/i.test(file.name);
    const wb=XLSX.read(csv?new TextDecoder('utf-8',{fatal:true}).decode(await file.arrayBuffer()):await file.arrayBuffer(),
      {type:csv?'string':'array',raw:true,sheetRows:5002,cellStyles:true});
    const names=wb.SheetNames.filter((_,i)=>!wb.Workbook?.Sheets?.[i]?.Hidden);
    if(names.length!==1)throw Error();
    const sheet=wb.Sheets[names[0]];
    const range=XLSX.utils.decode_range(sheet['!fullref']||sheet['!ref']);
    if(range.e.r>=5001||range.e.c>=12||sheet['!rows']?.some(r=>r?.hidden)||
      Object.values(sheet).some(cell=>cell?.f || cell?.t==='e'))throw Error();
    lines=XLSX.utils.sheet_to_json(sheet,{header:1,raw:false,defval:'',blankrows:true});
  } catch { throw new Error('Kiểm tra định dạng, một trang tính hiển thị, tối đa 5.000 dòng, không công thức hoặc dòng ẩn.'); }
  return fromTable(lines);
}
async function review(action, items){
  const active=async()=>{
    const [tab]=await chrome.tabs.query({active:true,currentWindow:true});
    if(!tab?.id || !tab.url?.startsWith('https://kekhaivtvl.dcs.vn/')) throw new Error('Mở đúng Cổng kê khai VTVL.');
    return tab;
  };
  const tab=await active();
  for(const [i,item] of items.entries()){
    const at=new Date().toISOString();
    const entry={at,action,item,status:'Chưa xác minh'};
    log.push(entry);
    log=log.slice(-5000);
    await memory.set({log});
    show('Đang đối chiếu '+(i+1)+'/'+items.length);
    let response;
    try {
      const current=await active();
      if(current.id!==tab.id || current.url!==tab.url) throw Error();
      response=await chrome.tabs.sendMessage(tab.id,{type:'REVIEW',item,action});
    } catch {}
    const ok=response?.ok===true;
    entry.status=ok?'Khớp dòng, chưa thao tác':response?.message||'Mất phản hồi hoặc đổi trang. Hãy tải lại cổng.';
    await memory.set({log});
    if(!ok){show('Dừng ở dòng dữ liệu '+(i+1)+' · '+(item.unit_code||item.package_code)+'\n'+entry.status,false);return;}
  }
  show('Khớp '+items.length+' dòng. Chưa thực hiện nghiệp vụ.\n'+tips[action]);
}
// Accept a user-initiated paste, never request browser clipboard access.
const singleFields=['unitCode','unitName','period','group','version','packageCode'];
function clearSingle(){
  for(const id of singleFields) $(id).value='';
}
$('transfer').onbeforeinput=event=>event.preventDefault();
$('transfer').oninput=()=>{ $('transfer').value=''; };
$('transfer').onpaste=event=>{
  event.preventDefault();
  if(busy)return;
  clearSingle();
  try{
    const raw=event.clipboardData?.getData('text/plain');
    if(!raw || raw.length>4096)throw Error();
    const data=JSON.parse(raw);
    if(!data || !['period,unit_code','period,unit_code,unit_name'].includes(Object.keys(data).sort().join(',')))throw Error();
    const item=clean(data);
    if(!item.unit_code || !item.period)throw Error();
    $('unitCode').value=item.unit_code;
    $('unitName').value=item.unit_name;
    $('period').value=item.period;
    show('Đã nhận thông tin một hồ sơ. Kiểm tra nhóm và phiên bản trên cổng.');
    $('group').focus();
  }catch{
    show('Nội dung không hợp lệ. Dùng “Sao chép cho Chrome” trong ứng dụng xử lý hồ sơ.',false);
  }
};
$('chooseFile').onclick=()=>$('queueFile').click();
$('queueFile').onchange=()=>lock(async()=>{
  queue=[];loaded='';
  await memory.remove(['queue','loaded']);
  show('Đã đổi tệp. Nạp lại để kiểm tra.');
});
$('load').onclick=()=>lock(async()=>{
  show('Đang đọc tệp…');
  const file=$('queueFile').files[0], next=await parse(file);
  await memory.set({queue:next,loaded:file.name});
  queue=next;loaded=file.name;
  show('Đã kiểm tra '+queue.length+' dòng.');
});
$('clear').onclick=()=>lock(async()=>{
  await memory.remove(['queue','log','loaded']);
  queue=[];log=[];loaded='';$('queueFile').value='';clearSingle();
  show('Đã xóa hàng đợi và nhật ký phiên.');
});
for(const btn of document.querySelectorAll('[data-action]')){
  btn.onclick=()=>lock(()=>review(btn.dataset.action,[clean({
    unit_code:$('unitCode').value,unit_name:$('unitName').value,package_code:$('packageCode').value,
    period:$('period').value,group:$('group').value,version:$('version').value
  })]));
}
$('runQueue').onclick=()=>lock(()=>review($('queueAction').value,queue.slice()));
$('download').onclick=()=>{
  const url=URL.createObjectURL(new Blob([JSON.stringify(log,null,2)],{type:'application/json'}));
  const a=document.createElement('a'); a.href=url; a.download='VTVL-doi-chieu-'+Date.now()+'.json';
  a.click(); setTimeout(()=>URL.revokeObjectURL(url),10000);
};
$('extensionUpdate').onclick=()=>lock(async()=>{
  show('Đang kiểm tra phiên bản…');
  try{
    const response=await fetch('https://raw.githubusercontent.com/'+repo+'/main/updates/extension.json',
      {cache:'no-store',redirect:'error',signal:AbortSignal.timeout(15000)});
    if(!response.ok)throw Error();
    const {version}=await response.json();
    if(!/^\d{1,5}\.\d{1,5}\.\d{1,5}$/.test(version))throw Error();
    const first=version.split('.').map((n,i)=>Number(n)-Number(build.split('.')[i])).find(n=>n!==0);
    if(first>0){
      show('Có bản '+version+'. Tải, giải nén rồi nạp lại trên trang tiện ích Chrome.');
      await chrome.tabs.create({url:'https://github.com/'+repo+'/releases/tag/v'+version});
    }else show('Đang dùng '+build+'. Không có bản mới hơn trên GitHub.');
  }catch{show('Không kiểm tra được phiên bản trên GitHub.',false);}
});
lock(async()=>{
  const saved=await memory.get(['queue','log','loaded']);
  log=saved.log||[];
  queue=(saved.queue||[]).map(r=>clean(r));
  loaded=saved.loaded||'';
  if(log.length) show('Lần gần nhất: '+log.at(-1).status,log.at(-1).status.startsWith('Khớp dòng'));
});
