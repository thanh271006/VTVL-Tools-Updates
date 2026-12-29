({code,period,auto=false,reason='Đề nghị đơn vị rà soát, chỉnh sửa và kê khai lại hồ sơ.'})=>{
  if(location.origin!=='https://kekhaivtvl.dcs.vn') return 'outside';
  const visible=e=>e.getClientRects().length && !e.closest('[hidden],[aria-hidden=true]') &&
    e.checkVisibility({checkOpacity:true,checkVisibilityCSS:true});
  const norm=s=>s.normalize().trim().replace(/\s+/g,' ').toLowerCase();
  const dates=s=>norm(s).replace(/\b0(\d)(?=\/)/g,'$1').replace(/\s*[-–—]\s*/g,'-');
  const all=(el,q)=>Array.from(el.querySelectorAll(q));
  const previous=document.querySelector('[data-vtvl-review]');
  function clear(){
    if(!previous)return;
    previous.getAnimations().filter(a=>a.id==='vtvl-review').forEach(a=>a.cancel());
    previous.removeAttribute('data-vtvl-review');
  }
  const fail=status=>{clear();return status};
  if(all(document,'[role=dialog],dialog[open],.ant-modal').some(visible)) return fail('dialog');
  if(all(document,'input[type=password]').some(visible)) return fail('login');
  const hits=[];
  const tables='table,[role=table],[role=grid]', rows='tr,[role=row]';
  for(const table of all(document,tables).filter(visible)){
    const local=all(table,rows).filter(r=>r.closest(tables)===table && visible(r));
    const heads=local.filter(r=>r.querySelector('th,[role=columnheader]'));
    if(heads.length!==1)continue;
    const cells=r=>all(r,'th,td,[role=columnheader],[role=cell],[role=gridcell]').filter(c=>c.closest(rows)===r);
    const labels=cells(heads[0]).map(c=>norm(c.innerText));
    const index=names=>{const found=labels.flatMap((v,i)=>names.includes(v)?[i]:[]);return found.length===1?found[0]:-1};
    const u=index(['mã đơn vị','ma don vi','unit_code']),p=index(['kỳ','kỳ kê khai','kỳ cập nhật','period']);
    if(u<0||p<0)continue;
    for(const row of local){
      const cols=cells(row);
      if(cols.length!==labels.length||cols.some(c=>c.rowSpan>1||c.colSpan>1))continue;
      if(visible(cols[u])&&visible(cols[p])&&norm(cols[u].innerText)===norm(code)&&dates(cols[p].innerText)===dates(period)) hits.push(row);
    }
  }
  if(hits.length!==1)return fail(hits.length?'multiple':'missing');
  const row=hits[0];
  const rowText=norm(row.innerText);
  if(/đã trả lại|bị trả lại|yêu cầu bổ sung|đã yêu cầu bổ sung/.test(rowText)) {
    row.setAttribute('data-vtvl-acted','already-returned');
    return 'already-returned';
  }
  if(row!==previous){
    clear();
    row.setAttribute('data-vtvl-review','1');
    row.scrollIntoView({block:'center'});
    row.animate([{outline:'3px solid #087f65',outlineOffset:'-3px'}],{id:'vtvl-review',duration:1,fill:'forwards'});
  }
  if(auto && !row.hasAttribute('data-vtvl-acted')) {
    const buttons=all(row,'button,[role=button],a').filter(visible);
    const find=names=>buttons.find(b=>names.includes(norm(b.innerText||b.getAttribute('aria-label')||b.title||b.value||'')));
    const ret=find(['trả lại','trả lại hồ sơ','trả lại gói','trả lại toàn gói']);
    if(!ret)return 'return-button-missing';
    row.setAttribute('data-vtvl-acted','return-clicked'); ret.click();
    return 'return-opened';
  }
  if(auto && document.querySelector('[role=dialog],dialog[open],.modal,.ant-modal')) {
    const box=all(document,'[role=dialog],dialog[open],.modal,.ant-modal').find(visible);
    const input=all(box,'textarea,input:not([type=hidden])').find(visible);
    if(input && !input.value){ input.value=reason; input.dispatchEvent(new Event('input',{bubbles:true})); }
    const ok=all(box,'button,[role=button],input[type=submit]').find(b=>visible(b)&&['xác nhận','đồng ý','trả lại','lưu'].includes(norm(b.innerText||b.value||b.getAttribute('aria-label')||'')));
    if(ok){ok.click(); return 'return-confirmed';}
  }
  return 'found';
}
