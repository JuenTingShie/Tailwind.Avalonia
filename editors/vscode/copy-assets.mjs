// The package contains its own copy of the shared files and the license.
import { copyFileSync } from 'node:fs';

for (const file of ['class-list/classes.json', 'class-list/class-properties.json', 'class-list/variant-order.json', '../src/TwClass/Core/class-order.txt']) {
  copyFileSync(new URL(`../${file}`, import.meta.url), new URL(`out/${file.split('/').at(-1)}`, import.meta.url));
}

copyFileSync(new URL('../../LICENSE', import.meta.url), new URL('LICENSE', import.meta.url));
