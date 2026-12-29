(() => {
  'use strict';
  const visible = el => {
    const r=el.getBoundingClientRect();
    return r.width>0 && r.height>0 && !el.closest('[hidden],[aria-hidden="true"]') &&
      el.checkVisibility({checkOpacity:true,checkVisibilityCSS:true});
  };
  const rows='tr,[role="row"]';
  const interactive='button,[role="button"],a,input[type="button"],input[type="submit"]';
  const actions={
    scan:[], return:['Trả lại gói','Trả lại toàn gói','Trả lại hồ sơ','Trả lại'],
    approve:['Phê duyệt','Phê duyệt hồ sơ','Phê duyệt toàn bộ gói'],
    package_send:['Đóng gói và giao nộp','Đóng gói và gửi','Đóng gói và gửi lên cấp trên']
  };
  let marks=[];
  function review(item,action) {
    const fail=message=>({ok:false,message});
    if(!Object.hasOwn(actions,action)) return fail('Chưa chọn mục cần đối chiếu.');
    if(action!=='scan' && (!item.period || !item.version || !item.group ||
       (action==='package_send' ? !item.package_code : !item.unit_code)))
      return fail('Cần kỳ, nhóm A/B, phiên bản và mã đơn vị (hoặc mã gói khi đóng gói).');
    if([...document.querySelectorAll('dialog[open],[role="dialog"],.modal,.ant-modal')].some(visible))
      return fail('Đóng hộp thoại trên cổng trước khi tìm.');
    const hits=[];
    for(const table of document.querySelectorAll('table,[role="grid"],[role="table"]')){
      const local=[...table.querySelectorAll(rows)].filter(r=>r.closest('table,[role="grid"],[role="table"]')===table && visible(r));
      const headers=local.filter(r=>r.querySelector('th,[role="columnheader"]'));
      if(headers.length!==1)continue;
      const cells=r=>[...r.querySelectorAll('th,td,[role="gridcell"],[role="cell"],[role="columnheader"]')].filter(c=>c.closest(rows)===r);
      const cols=cells(headers[0]).map(el=>column(el.innerText));
      const keys=Object.keys(item).filter(k=>k!=='unit_name' && item[k]);
      if(keys.some(k=>cols.indexOf(k)<0 || cols.indexOf(k)!==cols.lastIndexOf(k))) continue;
      for(const row of local.filter(r=>r!==headers[0])) {
        const values=cells(row);
        if(values.length!==cols.length || values.some(c=>c.colSpan>1 || c.rowSpan>1)) continue;
        if(keys.every(k=>{
          const cell=values[cols.indexOf(k)];
          return visible(cell) && norm(cell.innerText)===norm(item[k]);
        })) hits.push(row);
      }
    }
    if(hits.length!==1) return fail(hits.length?'Trùng nhiều dòng khớp. Hãy lọc thêm.':'Không có dòng khớp đủ cột trên trang hiện tại.');
    let el=hits[0];
    if(action!=='scan') {
      const matches=[...el.querySelectorAll(interactive)].filter(b=>{
        const labels=[b.innerText,b.getAttribute('aria-label'),b.title,b.value].map(norm).filter(Boolean);
        return b.closest(rows)===el && visible(b) && !b.matches(':disabled,[aria-disabled="true"]') &&
          labels.length && labels.every(s=>actions[action].map(norm).includes(s));
      });
      if(matches.length!==1) return fail('Không xác định được duy nhất nút đúng nhãn trên dòng.');
      el=matches[0];
    }
    el.scrollIntoView({block:'center',inline:'nearest'});
    marks.push(el.animate([{outline:'3px solid #2563eb'},{outline:'3px solid #2563eb'}],12000));
    return {ok:true,message:'Đã đánh dấu trên trang. Chưa thực hiện nghiệp vụ.'};
  }
  chrome.runtime.onMessage.addListener((msg,sender,reply)=>{
    if(sender.id!==chrome.runtime.id || msg?.type!=='REVIEW') return;
    marks.forEach(m=>m.cancel());marks=[];
    try { reply(review(clean(msg.item),msg.action)); }
    catch { reply({ok:false,message:'Không đọc được giao diện. Cần đối chiếu thủ công.'}); }
  });
})();
