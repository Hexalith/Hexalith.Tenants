// Resolve Chromium once from the same locked workspace for the Node tests and the focus runner.
import { chromium } from '@playwright/test';
import { fileURLToPath } from 'node:url';

export { chromium };

if (process.argv[1] === fileURLToPath(import.meta.url)) {
    console.log(chromium.executablePath());
}
