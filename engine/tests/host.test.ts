import { it, expect } from 'vitest';
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';
import { convertDocument } from '../src/document';
import { createClipNestingPdf } from './fixtures/clip-nesting.mjs';

function createHost(failWorkerStart = false, failStorage = false) {
  const messages: unknown[] = [];
  const failures: string[] = [], chunks: string[] = [], reports: string[] = [];
  const listeners: Record<string, (event: any) => void> = {};
  let worker: { onmessage: (e: unknown) => void; onerror: () => void; onmessageerror: () => void; terminated: boolean };
  let ready = false;
  const context = {
    window: { addEventListener: (name: string, listener: (event: any) => void) => listeners[name] = listener } as { runConversion: (url: string) => void; addEventListener: Function },
    Worker: class {
      onmessage = (_: unknown) => {};
      onerror = () => {}; onmessageerror = () => {}; terminated = false;
      constructor() { if (failWorkerStart) throw Error('Worker unavailable'); worker = this; }
      postMessage(data: unknown) { messages.push(data); }
      terminate() { this.terminated = true; }
    },
    btoa: (text: string) => Buffer.from(text, 'binary').toString('base64'),
    NativePdf: {
      ready: () => { ready = true; }, progress: () => {}, fail: (message: string) => failures.push(message),
      begin: () => !failStorage, append: (chunk: string) => { chunks.push(chunk); return true; }, complete: (report: string) => reports.push(report),
    },
  };
  runInNewContext(readFileSync('src/host.js', 'utf8'), context);
  return { ready, context, messages, failures, chunks, reports, listeners, worker: () => worker!, start: () => context.window.runConversion('https://local/input') };
}
it('waits for MuPDF module initialization before sending the PDF request', () => {
  const host = createHost();
  expect(host.ready).toBe(true);
  host.start(); expect(host.messages).toEqual([]);
  host.worker().onmessage({ data: { ready: true } });
  expect(host.messages).toEqual([{ url: 'https://local/input' }]);
});
it('passes real recovered geometry and its warning to native validation', () => {
  const host = createHost(); host.start();
  const result = convertDocument(createClipNestingPdf(), () => {});
  host.worker().onmessage({ data: { result } });
  expect(host.failures).toEqual([]); expect(host.reports).toHaveLength(1);
  expect(JSON.parse(host.reports[0]).warnings).toContainEqual(expect.stringContaining('invalid marked content sequence / clip nesting'));
  expect(Buffer.concat(host.chunks.map(x => Buffer.from(x, 'base64')))).toEqual(Buffer.from(result.bytes));
  expect(host.worker().terminated).toBe(true);
});
it.each(['error', 'unhandledrejection'])('still fails on uncaught host %s', (event) => {
  const host = createHost(); host.start();
  host.listeners[event]({ message: 'Actual failure', reason: new Error('Actual failure') });
  expect(host.failures[0]).toContain('Actual failure'); expect(host.reports).toEqual([]);
  expect(host.worker().terminated).toBe(true);
});
it('fails immediately if the worker cannot be created', () => {
  const host = createHost(true); host.start();
  expect(host.failures[0]).toContain('could not start'); expect(host.reports).toEqual([]);
});
it.each(['onerror', 'onmessageerror'] as const)('fails on a worker %s event', event => {
  const host = createHost(); host.start(); host.worker()[event]();
  expect(host.failures).toHaveLength(1); expect(host.reports).toEqual([]);
  expect(host.worker().terminated).toBe(true);
});
it('does not publish a result when PDF extraction throws', () => {
  const host = createHost(); host.start(); host.worker().onmessage({ data: { error: 'No editable geometry was found.' } });
  expect(host.failures).toEqual(['No editable geometry was found.']); expect(host.reports).toEqual([]);
});
it('does not publish a result when native storage cannot begin', () => {
  const host = createHost(false, true); host.start();
  const result = convertDocument(createClipNestingPdf(), () => {});
  host.worker().onmessage({ data: { result } });
  expect(host.failures[0]).toContain('could not be stored'); expect(host.reports).toEqual([]);
});
