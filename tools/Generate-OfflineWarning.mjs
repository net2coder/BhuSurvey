import { writeFileSync } from 'node:fs';
import { createClipNestingPdf } from '../engine/tests/fixtures/clip-nesting.mjs';
writeFileSync(new URL('../engine/samples/clip-nesting.pdf', import.meta.url), createClipNestingPdf());
