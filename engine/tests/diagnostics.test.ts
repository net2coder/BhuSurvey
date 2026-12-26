import { it, expect } from 'vitest';
import { PdfDiagnostics } from '../src/diagnostics';

it('bounds and deduplicates PDF diagnostics without losing their severity or page', () => {
  const diagnostics = new PdfDiagnostics(); diagnostics.page = 2;
  for (let i = 0; i < 10000; i++) diagnostics.add('warning', 'Repeated clip warning');
  expect(diagnostics.messages()).toEqual(['Page 2: PDF warning: Repeated clip warning']);
  diagnostics.add('error', 'Recovered parser error');
  expect(diagnostics.messages()[1]).toContain('PDF parser diagnostic: Recovered parser error');
  for (let i = 0; i < 10000; i++) diagnostics.add('warning', `${i}: ${'x'.repeat(2000)}`);
  expect(diagnostics.messages()).toHaveLength(65);
  expect(diagnostics.messages().at(-1)).toContain('Additional PDF diagnostics were omitted');
  expect(JSON.stringify(diagnostics.messages()).length).toBeLessThan(30000);
});
