// Keep malformed PDFs from flooding the native report/bridge with diagnostics.
export class PdfDiagnostics {
  page = 0;
  private readonly entries = new Set<string>();
  private truncated = false;
  add(kind: 'warning' | 'error', message: string) {
    const text = `${this.page ? `Page ${this.page}: ` : ''}PDF ${kind === 'warning' ? 'warning' : 'parser diagnostic'}: ${message.slice(0, 400)}`;
    if (this.entries.has(text)) return;
    if (this.entries.size >= 64) { this.truncated = true; return; }
    this.entries.add(text);
  }
  messages() {
    return [...this.entries, ...(this.truncated ? ['Additional PDF diagnostics were omitted. Review the converted drawing against the PDF.'] : [])];
  }
}
