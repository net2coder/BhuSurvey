import { convertDocument } from './document';
self.onmessage = async ({ data }) => {
  try {
    const response = await fetch(data.url);
    if (!response.ok) throw Error('The selected PDF is no longer available. Select it again.');
    const bytes = new Uint8Array(await response.arrayBuffer());
    const result = convertDocument(bytes, (stage, fraction) => self.postMessage({ stage, fraction }));
    self.postMessage({ result }, [result.bytes.buffer]);
  } catch (error) {
    self.postMessage({ error: error instanceof Error ? error.message : 'The offline PDF engine could not read this document.' });
  }
};
// MuPDF initializes through top-level await. Notify the host only after the
// handler exists; a message posted during module initialization can be lost.
self.postMessage({ ready: true });
