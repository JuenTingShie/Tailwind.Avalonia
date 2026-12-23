// The package contains its own copy of the shared class list and the license.
import { copyFileSync } from 'node:fs';

copyFileSync(new URL('../class-list/classes.json', import.meta.url), new URL('out/classes.json', import.meta.url));
copyFileSync(new URL('../../LICENSE', import.meta.url), new URL('LICENSE', import.meta.url));
