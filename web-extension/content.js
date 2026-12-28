(() => {
  const normalize = (value) => String(value ?? '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/đ/g, 'd').replace(/\s+/g, ' ').trim();
  const visible = (el) => { const r = el.getBoundingClientRect(); const s = getComputedStyle(el); return r.width > 0 && r.height > 0 && s.display !== 'none' && s.visibility !== 'hidden'; };
  const label = (el) => [el.innerText, el.getAttribute('aria-label'), el.getAttribute('title'), el.getAttribute('data-testid')].filter(Boolean).join(' ').replace(/\s+/g, ' ').trim();
  const interactive = () => [...document.querySelectorAll('button,[role="button"],a,input[type="button"],input[type="submit"]')].filter(visible);
  const pageText = () => document.body?.innerText?.slice(0, 40000) || '';
  const findRows = (item) => {
    const needles = [item.unit_code, item.unit_name, item.package_code].filter(Boolean).map(normalize);
    if (!needles.length) return [];
    const nodes = [...document.querySelectorAll('tr,[role="row"],li,article,[data-row-index]')].filter(visible);
    return nodes.filter(node => { const text = normalize(node.innerText); return needles.every(n => text.includes(n)); });
  };
  const smallestMatchingContainer = (item) => {
    const target = [item.unit_code, item.unit_name, item.package_code].filter(Boolean);
    if (!target.length) return { missingTarget: true };
    const rows = findRows(item);
    if (rows.length === 1) return rows[0];
    if (rows.length > 1) return { ambiguous: true, count: rows.length };
    return { notFound: true };
  };
  const findAction = (labels, scope = document.body) => {
    const wanted = labels.map(normalize);
    const candidates = [...scope.querySelectorAll('button,[role="button"],a,input[type="button"],input[type="submit"]')].filter(visible);
    const exact = candidates.filter(e => wanted.includes(normalize(label(e))));
    if (exact.length === 1) return { element: exact[0], matches: exact.length, mode: 'exact' };
    if (exact.length > 1) return { element: null, matches: exact.length, mode: 'ambiguous-exact' };
    const partial = candidates.filter(e => wanted.some(w => normalize(label(e)).includes(w)));
    if (partial.length === 1) return { element: partial[0], matches: partial.length, mode: 'partial' };
    return { element: null, matches: partial.length, mode: partial.length ? 'ambiguous-partial' : 'missing' };
  };
  const wait = ms => new Promise(resolve => setTimeout(resolve, ms));
  const actionLabels = {
    return: ['Trả lại toàn gói', 'Trả lại gói', 'Trả lại file cho đơn vị', 'Trả lại'],
    approve: ['Phê duyệt toàn bộ gói', 'Phê duyệt', 'Duyệt'],
    package_send: ['Đóng gói và giao nộp lên cấp trên', 'Đóng gói', 'Gửi lên cấp trên', 'Giao nộp lên cấp trên']
  };
  const scan = (item = {}) => ({
    url: location.href,
    title: document.title,
    pageText: pageText().slice(0, 1000),
    rows: findRows(item).map(row => row.innerText.slice(0, 600)),
    actions: Object.fromEntries(Object.entries(actionLabels).map(([key, labels]) => [key, labels.map(normalize).flatMap(w => interactive().filter(e => normalize(label(e)).includes(w)).map(label))]))
  });
  const runAction = async (action, item) => {
    const scope = smallestMatchingContainer(item);
    if (scope?.missingTarget) return { ok: false, code: 'MISSING_TARGET', message: 'Phải có mã đơn vị, tên đơn vị hoặc mã gói trước khi thao tác.', scan: scan(item) };
    if (scope?.notFound) return { ok: false, code: 'UNIT_NOT_FOUND', message: 'Không tìm thấy duy nhất đơn vị/gói trên trang hiện tại.', scan: scan(item) };
    if (scope?.ambiguous) return { ok: false, code: 'AMBIGUOUS_UNIT', message: `Có ${scope.count} vùng khớp đơn vị/gói; không bấm tự động.`, scan: scan(item) };
    const found = findAction(actionLabels[action] || [], scope);
    if (!found.element) return { ok: false, code: found.mode === 'missing' ? 'ACTION_NOT_FOUND' : 'AMBIGUOUS_ACTION', message: `Không thể chọn duy nhất thao tác ${action}.`, matches: found.matches, scan: scan(item) };
    found.element.scrollIntoView({ block: 'center', inline: 'center' });
    found.element.click();
    await wait(700);
    const dialog = [...document.querySelectorAll('[role="dialog"],.modal,.ant-modal,.MuiDialog-root')].find(visible);
    if (dialog) {
      const confirm = findAction(['Xác nhận', 'Đồng ý', 'Phê duyệt toàn bộ gói', 'Trả lại toàn gói', 'Đóng gói và giao nộp'], dialog);
      if (confirm.element) { confirm.element.click(); await wait(900); }
      else if (confirm.mode !== 'missing') return { ok: false, code: 'AMBIGUOUS_CONFIRM', message: 'Hộp xác nhận có nhiều hoặc không rõ nút xác nhận.' };
    }
    return { ok: true, code: 'DONE', action, item, url: location.href, afterText: pageText().slice(-1200) };
  };
  chrome.runtime.onMessage.addListener((message, sender, sendResponse) => {
    if (message?.type === 'VTVL_SCAN') { sendResponse({ ok: true, data: scan(message.item || {}) }); return; }
    if (message?.type === 'VTVL_ACTION') { runAction(message.action, message.item || {}).then(sendResponse); return true; }
  });
})();
