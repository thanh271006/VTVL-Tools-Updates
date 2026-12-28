chrome.runtime.onInstalled.addListener(async () => {
  const existing = await chrome.storage.local.get(['queue', 'runLog']);
  const initial = {};
  if (!Array.isArray(existing.queue)) initial.queue = [];
  if (!Array.isArray(existing.runLog)) initial.runLog = [];
  if (Object.keys(initial).length) await chrome.storage.local.set(initial);
});
