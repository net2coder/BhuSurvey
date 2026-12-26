/* Trusted local engine host. It has no visible UI and no remote resources. */
let worker;
const failEngine = (message) => {
  worker?.terminate(); worker = undefined;
  NativePdf.fail(message);
};
// Console output is diagnostic only. These events report actual uncaught
// JavaScript failures, including module initialization and rejected promises.
window.addEventListener('error', event => failEngine('The offline PDF engine failed: ' + (event.message || 'A local script could not load.')));
window.addEventListener('unhandledrejection', event => failEngine('The offline PDF engine failed: ' + (event.reason?.message || 'An unexpected processing error occurred.')));
window.runConversion = (url) => {
  worker?.terminate();
  NativePdf.progress('Loading local PDF engine', 0);
  try { worker = new Worker('local-worker.js', { type: 'module' }); }
  catch { failEngine('The local PDF worker could not start. Update Android System WebView and try again.'); return; }
  worker.onerror = () => failEngine('The local PDF engine stopped. Update Android System WebView or use a smaller PDF.');
  worker.onmessageerror = () => failEngine('The local PDF engine returned unreadable drawing data.');
  worker.onmessage = ({ data }) => {
    if (data.ready) { worker.postMessage({ url }); return; }
    if (data.error) { failEngine(data.error); return; }
    if (data.stage) { NativePdf.progress(data.stage, data.fraction); return; }
    try {
      const { bytes, ...report } = data.result;
      // Bounded chunks avoid transferring a document-sized Java/.NET string.
      if (!NativePdf.begin()) throw Error('Drawing stream unavailable');
      for (let i = 0; i < bytes.length; i += 32768) {
        let text = ''; const end = Math.min(bytes.length, i + 32768);
        for (let j = i; j < end; j++) text += String.fromCharCode(bytes[j]);
        if (!NativePdf.append(btoa(text))) throw Error('Drawing write failed');
      }
      NativePdf.complete(JSON.stringify(report));
    } catch { NativePdf.fail('The extracted drawing could not be stored. Check free device storage.'); }
    finally { worker.terminate(); worker = undefined; }
  };
};
window.stopConversion = () => { worker?.terminate(); worker = undefined; };
NativePdf.ready();
