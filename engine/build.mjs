import { build } from 'vite';
import { cpSync, mkdirSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
const output = resolve('../src/BhuSurvey.Android/Assets/converter');
await build({
  configFile: false,
  build: { target: 'es2022', outDir: output, emptyOutDir: false,
    lib: { entry: resolve('src/local-worker.ts'), formats: ['es'], fileName: () => 'local-worker.js' },
    rollupOptions: { external: ['mupdf'], output: { paths: { mupdf: './mupdf.js' } } }
  }
});
for (const name of ['mupdf.js','mupdf-wasm.js','mupdf-wasm.wasm']) cpSync(resolve('node_modules/mupdf/dist', name), resolve(output,name));
cpSync(resolve('src/host.js'), resolve(output,'host.js'));
writeFileSync(resolve(output,'index.html'), `<!doctype html><html><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'self' 'wasm-unsafe-eval'; worker-src 'self'; connect-src 'self';"><script src="host.js" defer></script></head><body></body></html>`);
