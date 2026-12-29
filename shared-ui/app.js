(() => {
  'use strict';
  const $ = id => document.getElementById(id);
  const batch = new URLSearchParams(location.search).get('mode') === 'batch';
  const host = window.chrome?.webview;
  const send = (type, data = {}) => host?.postMessage({ type, ...data });
  const pass = $('password');
  let dossier = null;
  let state = { busy: true };
  const text = (id, value) => { $(id).textContent = value ?? '—'; };
  if (batch) {
    $('batchTools').hidden=false;
    $('folder').onclick=()=>send('folder');
    $('portal').onclick=()=>send('portal');
    $('units').onchange=()=>send('selectUnit',{index:$('units').selectedIndex});
    text('title','Xử lý hồ sơ trên ứng dụng');
    text('description','Đối chiếu đơn vị, đồng bộ, nhập Excel và theo dõi mã tra cứu sau khi giao nộp.');
    text('inputTitle','Chọn hồ sơ hoặc danh sách');
    text('pickLabel','Excel hồ sơ hoặc danh sách');
    text('resultTitle','Kết quả theo đơn vị');
    text('nameHead','Đơn vị');
    $('metricTotal').previousElementSibling.textContent = 'TỔNG ĐƠN VỊ';
  }
  text('inputSubtitle', batch ? 'Mỗi thư mục con gồm Excel 09 biểu và Excel tài khoản. Chọn đơn vị để xử lý hoặc mở một tệp riêng.' :
    'Cần tài khoản và mật khẩu tạm. Nếu đổi nhiều tài khoản, thêm cột Mật khẩu mới. Không cần tên đơn vị.');
  text('hint',batch ? 'Xác nhận trước khi xóa, kết chuyển và giao nộp. Giữ nguyên B2 tổng hợp.' :
    'Chỉ ghi thành công sau khi xác minh mật khẩu mới và đăng xuất.');
  function checkDossier() {
    const code = $('unitCode').value.trim().toUpperCase();
    const user = $('unitUser').value.trim();
    const same = code === dossier.code;
    const wrongRole = /^pheduyet_/i.test(user);
    $('copyWeb').disabled = state.busy || !same;
    for (const id of ['unitCode','unitUser','unitPassword','reviewed'])
      $(id).disabled = state.busy || !state.loaded;
    let note = '', bad = false;
    if (!state.loaded) note = 'Chọn lại tệp nếu cần thực hiện một lượt mới.';
    else if (state.needsCheck) note = state.canStop ? 'Đang kiểm tra cửa sổ, chưa chạy hồ sơ.' : 'Cần kiểm tra lại cửa sổ Kê khai VTVL.';
    else if (state.canStop) note = 'Đang xử lý hồ sơ đã đối chiếu.';
    else if (!same) {
      bad = !!code;
      note = code ? 'Mã không khớp với tên tệp. Kiểm tra lại đơn vị.' : 'Nhập mã từ thông tin bàn giao để đối chiếu với tên tệp.';
    } else if (wrongRole || /\s/.test(user)) {
      bad = true;
      note = wrongRole ? 'Tài khoản Bí thư chỉ dùng trên cổng. Hãy nhập tài khoản kê khai.' : 'Tài khoản không được có khoảng trắng.';
    } else if (!user || !$('unitPassword').value.trim()) note = 'Mã khớp. Cần tài khoản và mật khẩu nhập liệu để chạy.';
    else if (dossier.warning && !$('reviewed').checked) note = 'Mã khớp. Vui lòng kiểm tra cảnh báo bên dưới.';
    text('directCheck',note || 'Đủ thông tin để bắt đầu. Tài khoản sẽ được kiểm tra trong phần mềm nhập liệu.');
    $('directCheck').className = bad ? 'bad' : note ? '' : 'ok';
    return !note;
  }
  const update = () => {
    const password = !batch && state.needsPassword;
    pass.closest('.field').hidden = !password;
    $('input-grid').classList.toggle('batch',!password);
    for (const id of ['chooseFile','checkWindow','update','togglePassword','password']) $(id).disabled = state.busy;
    if(batch) for(const id of ['folder','portal','units']) $(id).disabled=state.busy;
    $('stop').disabled = !state.canStop;
    $('start').disabled = state.busy || !!state.needsCheck || !state.loaded || (password && !pass.value.trim());
    if (dossier) {
      const valid = checkDossier();
      $('start').disabled = state.busy || !!state.needsCheck || !state.loaded || !valid;
    }
    $('export').disabled = state.busy || !state.hasReport;
    text('startLabel',state.canStop && !state.needsCheck ? 'Đang xử lý…' : 'Bắt đầu xử lý');
    document.querySelector('.recording').textContent = state.canStop ? 'Đang ghi' : 'Nhật ký';
    document.querySelector('.input-card').setAttribute('aria-busy',String(!!state.busy));
    if (state.version) text('topSubtitle','Phiên bản '+state.version+' · Theo dõi theo từng dòng');
  };
  const hide = () => { pass.type='password'; $('togglePassword').setAttribute('aria-label','Hiện mật khẩu'); };
  $('togglePassword').onclick = () => {
    if (pass.type==='text') hide();
    else { pass.type='text'; $('togglePassword').setAttribute('aria-label','Ẩn mật khẩu'); }
  };
  pass.oninput = update;
  for (const id of ['unitCode','unitUser','unitPassword','reviewed']) $(id).oninput=update;
  $('copyWeb').onclick = () => send('copyWeb',{unitCode:$('unitCode').value.trim()});
  for (const id of ['chooseFile','checkWindow','update','export','stop']) $(id).onclick = () => send(id);
  $('start').onclick = () => {
    if ($('start').disabled) return;
    $('start').disabled = true;
    if (batch && dossier) {
      send('start',{unitCode:$('unitCode').value.trim(),username:$('unitUser').value.trim(),
        unitPassword:$('unitPassword').value,reviewed:$('reviewed').checked});
      $('unitPassword').value='';
    } else send('start', !batch && state.needsPassword ? { password:pass.value } : {});
    pass.value=''; hide();
  };
  function metrics(data) {
    for (const id of ['metricTotal','metricCurrent','metricCurrentNote','metricFailed','metricSuccess'])
      if (id in data) text(id,data[id]);
    const total = Number($('metricTotal').textContent);
    text('metricSuccessNote',(total ? Math.floor(Number($('metricSuccess').textContent)*100/total) : 0)+'% tổng danh sách');
  }
  function result(row) {
    const tr = document.createElement('tr');
    for (const key of ['code','name','status','step','line','message']) {
      const td = tr.insertCell();
      const span = document.createElement('span');
      span.textContent = row[key] || '—';
      if (key==='status') span.className='state '+(row.tone==='success'?'success':'failed');
      td.append(span);
    }
    $('empty').hidden=true;
    $('rows').prepend(tr);
    text('resultSummary','Đã ghi '+$('rows').children.length+' dòng');
    if(row.tone!=='success') {
      $('notice').hidden=false;
      text('notice','Dòng '+row.line+' · '+row.step+' — '+row.message);
    }
  }
  function receive({data:{type,data}}) {
    text('lastUpdate','Cập nhật: '+new Date().toLocaleTimeString('vi-VN'));
    if (type==='state') { state=data; update(); }
    if (type==='windowCheck') {
      text('windowNote',data.message);
      $('windowNote').className=data.ok?'ok':'bad';
    }
    if (type==='status') {
      $('status').className='status '+data.tone;
      $('status').replaceChildren(document.createElement('i'),data.text);
    }
    if (type==='metrics') metrics(data);
    if (type==='row') result(data);
    if (type==='log') {
      const log=$('log');
      if(log.textContent.startsWith('Chưa có')) log.textContent='';
      log.textContent=(log.textContent+data.text+'\n').slice(-24000);
      log.scrollTop=log.scrollHeight;
    }
    if(type==='folders' && batch){
      const select=$('units');
      select.replaceChildren();
      for(const item of data){
        const option=document.createElement('option');
        option.textContent=item.name+(item.error?' — '+item.error:'');
        option.disabled=!!item.error;
        select.append(option);
      }
      select.selectedIndex=data.findIndex(f=>!f.error);
      select.hidden=!data.length;
    }
    if (type==='file') {
      text('fileName',data.name); $('fileName').title=data.name;
      text('fileCount',data.count+' dòng'); metrics({metricTotal:data.count});
    }
    if (type==='dossier' && batch) {
      dossier=data;
      $('unitCode').value=data.code;
      if(data.user!==undefined) $('unitUser').value=data.user;
      if(data.userPassword!==undefined) $('unitPassword').value=data.userPassword;
      text('approver',(data.approver?'Bí thư: '+data.approver+' · ':'')+'Dùng phiên Chrome hoặc chọn tài khoản đã lưu trên cổng.');
      $('direct').hidden=false;
      text('readSummary','9 biểu và dự báo · '+data.rows+' dòng A1');
      text('unitTitle',data.name || 'Hồ sơ đơn vị'); text('readCode',data.code); text('readPeriod','Kỳ: '+data.period);
      text('fileCount','1 hồ sơ'); text('reviewNote',data.warning);
      text('transferNote','Dán mã đơn vị vào ô tìm kiếm trên cổng.');
      $('reviewBox').hidden=!data.warning;
      update();
    }
    if (type==='copied') text('transferNote','Đã sao chép mã đơn vị.');
    if (type==='clear') {
      if(batch) text('approver','');
      dossier=null; $('direct').hidden=true;
      for(const id of ['unitUser','unitPassword','unitCode']) $(id).value='';
      $('reviewed').checked=false;
      $('rows').replaceChildren(); $('empty').hidden=false; $('notice').hidden=true;
      text('log',''); text('resultSummary','Đã ghi 0 dòng');
      text('fileName','Chưa chọn tệp'); $('fileName').title=''; text('fileCount','');
      pass.value=''; hide();
      metrics({metricTotal:0,metricCurrent:0,metricSuccess:0,metricFailed:0,metricCurrentNote:'Chưa bắt đầu'});
    }
  }
  update();
  if (host) { host.addEventListener('message',receive); send('ready'); }
  else { text('status','Chế độ xem trước'); }
})();
