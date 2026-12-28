const $ = id => document.getElementById(id);
let queue = [];
const norm = s => String(s ?? '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').toLowerCase().trim();

function show(value, ok = true) {
  $('result').textContent = typeof value === 'string' ? value : JSON.stringify(value, null, 2);
  $('result').className = ok ? 'ok' : 'bad';
}
function setConnection(state, tone = 'idle') {
  $('connectionState').textContent = state;
  $('connectionDot').className = `status-dot ${tone}`;
}
function setBusy(button, busy, busyText = 'Đang xử lý...') {
  if (!button) return;
  if (busy) {
    button.dataset.idleHtml = button.innerHTML;
    button.textContent = busyText;
    button.disabled = true;
  } else {
    button.innerHTML = button.dataset.idleHtml || button.innerHTML;
    button.disabled = false;
  }
}
function itemFromFields() {
  return { unit_code: $('unitCode').value.trim(), unit_name: $('unitName').value.trim(), package_code: $('packageCode').value.trim() };
}
function updateInfo() {
  $('queueCount').textContent = String(queue.length);
  $('queueInfo').textContent = queue.length ? `Đang có ${queue.length} đơn vị trong hàng đợi.` : 'Chưa có hàng đợi.';
}
async function activeTab() {
  const tabs = await chrome.tabs.query({ active: true, currentWindow: true });
  return tabs[0];
}
async function send(type, extra = {}) {
  const tab = await activeTab();
  if (!tab?.id || !/^https:\/\/kekhaivtvl\.dcs\.vn\//.test(tab.url || '')) {
    setConnection('Hãy mở đúng Cổng kê khai VTVL', 'bad');
    show('Hãy mở đúng Cổng kê khai VTVL trước khi chạy.', false);
    return null;
  }
  setConnection('Đang kết nối với trang', 'busy');
  try {
    const response = await chrome.tabs.sendMessage(tab.id, { type, ...extra });
    setConnection('Đã kết nối với trang', 'ok');
    return response;
  } catch (e) {
    setConnection('Không kết nối được phần hỗ trợ của trang', 'bad');
    show('Hãy tải lại trang Cổng kê khai rồi thử lại.', false);
    return null;
  }
}
async function loadQueue() {
  const file = $('queueFile').files[0];
  if (!file) return show('Hãy chọn file hàng đợi trước.', false);
  const text = await file.text();
  try {
    if (file.name.toLowerCase().endsWith('.json')) queue = JSON.parse(text);
    else {
      const wb = file.name.toLowerCase().endsWith('.csv') ? XLSX.read(text, { type: 'string' }) : XLSX.read(await file.arrayBuffer(), { type: 'array' });
      const rows = XLSX.utils.sheet_to_json(wb.Sheets[wb.SheetNames[0]], { defval: '' });
      queue = rows.map(r => ({ unit_code: r.unit_code || r['Mã đơn vị'] || r['ma don vi'], unit_name: r.unit_name || r['Tên đơn vị'] || r['ten don vi'], package_code: r.package_code || r['Mã gói'] || r['ma goi'] }));
    }
    if (!Array.isArray(queue) || queue.length === 0) throw new Error('File không có dòng dữ liệu hợp lệ.');
    await chrome.storage.local.set({ queue });
    updateInfo();
    show(`Đã nạp ${queue.length} đơn vị vào hàng đợi.`);
  } catch (e) {
    show(`Không đọc được hàng đợi: ${e.message}`, false);
  }
}
async function clearQueue() {
  queue = [];
  await chrome.storage.local.set({ queue, runLog: [] });
  updateInfo();
  show('Đã xóa hàng đợi và nhật ký phiên.');
}
async function runSingle(button, action, item) {
  setBusy(button, true, 'Đang chạy...');
  try {
    const response = action === 'scan' ? await send('VTVL_SCAN', { item }) : await send('VTVL_ACTION', { action, item });
    show(response?.data || response || 'Không có phản hồi.', response?.ok !== false);
  } finally {
    setBusy(button, false);
  }
}
async function runQueue() {
  if (!queue.length) return show('Hàng đợi đang trống. Hãy nạp file trước.', false);
  const button = $('runQueue');
  setBusy(button, true, 'Đang chạy hàng đợi...');
  const log = [];
  try {
    for (let i = 0; i < queue.length; i++) {
      const item = queue[i];
      show(`Đang xử lý ${i + 1}/${queue.length}: ${item.unit_code || item.unit_name || 'chưa có mã'}`);
      const action = $('queueAction').value;
      const response = await send('VTVL_ACTION', { action, item });
      log.push({ ...item, action, at: new Date().toISOString(), response });
      if (!response?.ok) {
        show({ stoppedAt: item, response, log }, false);
        await chrome.storage.local.set({ runLog: log });
        return;
      }
    }
    await chrome.storage.local.set({ runLog: log });
    show({ completed: queue.length, log });
  } finally {
    setBusy(button, false);
  }
}

const EXTENSION_VERSION = '0.1.10';
const EXTENSION_MANIFEST_URL = 'https://raw.githubusercontent.com/thanh271006/VTVL-Tools-Updates/main/updates/extension.json';
const versionParts = value => String(value || '0').split('.').map(part => Number(part) || 0);
const isNewer = (latest, current) => { const a = versionParts(latest), b = versionParts(current); for (let i = 0; i < Math.max(a.length, b.length); i++) { if ((a[i] || 0) !== (b[i] || 0)) return (a[i] || 0) > (b[i] || 0); } return false; };
async function checkExtensionUpdate() {
  const button = $('extensionUpdate');
  setBusy(button, true, 'Đang kiểm tra...');
  try {
    const response = await fetch(EXTENSION_MANIFEST_URL, { cache: 'no-store' });
    if (!response.ok) throw new Error(`Máy chủ trả về HTTP ${response.status}`);
    const manifest = await response.json();
    if (isNewer(manifest.version, EXTENSION_VERSION)) {
      show(`Có bản ${manifest.version} mới. Tải gói cập nhật tại: ${manifest.downloadUrl || 'trang phát hành GitHub'}`, true);
      if (manifest.releaseUrl) await chrome.tabs.create({ url: manifest.releaseUrl });
    } else {
      show(`Extension đang ở bản mới nhất (${EXTENSION_VERSION}).`);
    }
  } catch (error) {
    show(`Không kiểm tra được bản mới: ${error.message}`, false);
  } finally { setBusy(button, false); }
}

$('load').onclick = async () => { const button = $('load'); setBusy(button, true, 'Đang đọc...'); try { await loadQueue(); } finally { setBusy(button, false); } };
$('chooseFile').onclick = () => $('queueFile').click();
$('queueFile').onchange = () => { const file = $('queueFile').files[0]; $('fileName').textContent = file ? file.name : 'Chưa chọn file'; };
$('clear').onclick = async () => { const button = $('clear'); setBusy(button, true, 'Đang xóa...'); try { await clearQueue(); } finally { setBusy(button, false); } };
document.querySelectorAll('[data-action]').forEach(btn => btn.onclick = async () => await runSingle(btn, btn.dataset.action, itemFromFields()));
$('runQueue').onclick = runQueue;
$('extensionUpdate').onclick = checkExtensionUpdate;
(async () => {
  const saved = await chrome.storage.local.get(['queue']);
  queue = Array.isArray(saved.queue) ? saved.queue : [];
  updateInfo();
})();
