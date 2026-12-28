(() => {
  const mode = new URLSearchParams(location.search).get('mode') || 'password';
  const $ = id => document.getElementById(id);
  const config = mode === 'batch' ? {
    title: 'Xử lý hồ sơ trên ứng dụng',
    description: 'Đăng nhập, đồng bộ, xóa biểu, nạp Excel, kiểm tra và giao nộp theo từng đơn vị.',
    inputTitle: 'Chọn danh sách đơn vị',
    inputSubtitle: 'Kiểm tra file và thông tin trước khi chạy hàng loạt.',
    password: false,
    startLabel: 'Bắt đầu xử lý hồ sơ',
    resultTitle: 'Kết quả theo đơn vị',
    hint: 'Xử lý tuần tự từng đơn vị · dừng tại dòng lỗi · lưu nhật ký và ảnh chẩn đoán tự động.'
  } : {
    title: 'Đổi mật khẩu hàng loạt',
    description: 'Nạp danh sách tài khoản, đổi sang mật khẩu mới và xác minh từng tài khoản trước khi chuyển sang bước tiếp theo.',
    inputTitle: 'Chuẩn bị dữ liệu',
    inputSubtitle: 'Kiểm tra file và thông tin trước khi chạy hàng loạt.',
    password: true,
    startLabel: 'Bắt đầu xử lý',
    resultTitle: 'Kết quả theo tài khoản',
    hint: 'Mật khẩu mặc định: Hanoi@2026 · bật xác minh sau khi đổi.'
  };
  $('title').textContent = config.title; $('description').textContent = config.description; $('inputTitle').textContent = config.inputTitle; $('inputSubtitle').textContent = config.inputSubtitle; $('startLabel').textContent = config.startLabel; $('resultTitle').textContent = config.resultTitle; $('hint').innerHTML = config.hint;
  if (!config.password) { $('password').closest('.field').style.display = 'none'; $('input-grid')?.classList.add('batch'); }
  const post = (type, data = {}) => { if (window.chrome?.webview) window.chrome.webview.postMessage({ type, ...data }); };
  const setStatus = (text, tone = 'ready') => { $('status').className = `status ${tone}`; $('status').innerHTML = `<i></i>${text}`; };
  const setMetrics = data => { for (const [id, value] of Object.entries(data || {})) { const el = $(id); if (el) el.textContent = value; } };
  const escapeHtml = value => String(value ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  const addRow = row => { $('empty').style.display = 'none'; const tr = document.createElement('tr'); tr.innerHTML = `<td>${escapeHtml(row.code)}</td><td>${escapeHtml(row.name)}</td><td><span class="state ${row.tone || ''}">${escapeHtml(row.status)}</span></td><td>${escapeHtml(row.step)}</td><td>${escapeHtml(row.attempts)}</td><td>${escapeHtml(row.message)}</td>`; $('rows').appendChild(tr); $('resultSummary').textContent = `Đang hiển thị ${$('rows').children.length} dòng gần nhất`; };
  window.vtvlUi = { setStatus, setMetrics, addRow, clearRows: () => { $('rows').innerHTML = ''; $('empty').style.display = 'grid'; $('resultSummary').textContent = 'Đang hiển thị 0 dòng'; }, setFile: (name, count) => { $('fileName').textContent = name || 'Chưa chọn file'; $('fileCount').textContent = count ? `${count} dòng` : ''; }, appendLog: line => { const log = $('log'); if (log.textContent.startsWith('Chưa có nhật ký')) log.textContent = ''; log.textContent += `${log.textContent ? '\n' : ''}${line}`; log.scrollTop = log.scrollHeight; }, setLastUpdate: text => $('lastUpdate').textContent = text };
  $('chooseFile').onclick = () => post('chooseFile'); $('start').onclick = () => post('start', { password: $('password').value, attempts: Number($('attempts').textContent) || 2 }); $('stop').onclick = () => post('stop'); $('update').onclick = () => post('update'); $('togglePassword').onclick = () => { const input = $('password'); input.type = input.type === 'password' ? 'text' : 'password'; }; $('export').onclick = () => post('export');
  window.chrome?.webview?.addEventListener('message', event => { const message = event.data || {}; const payload = message.data ?? message; if (message.type === 'status') setStatus(payload.text || 'Sẵn sàng', payload.tone || 'ready'); if (message.type === 'metrics') setMetrics(payload); if (message.type === 'row') addRow(payload); if (message.type === 'log') window.vtvlUi.appendLog(payload.text || ''); if (message.type === 'file') window.vtvlUi.setFile(payload.name, payload.count); if (message.type === 'clear') window.vtvlUi.clearRows(); });
  post('ready');
})();
