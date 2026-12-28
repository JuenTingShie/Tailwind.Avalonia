import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { defineConfig } from 'astro/config'
import tailwindcss from '@tailwindcss/vite'

// dotnet.js names the other files of .NET, whose names change with their content, so it is different after every change.
const versionOf = (folder: string) =>
    JSON.stringify(createHash('sha256').update(readFileSync(join(import.meta.dirname, 'public', folder, 'dotnet.js'))).digest('hex').slice(0, 10))

// GitHub Pages passes --site and --base, see .github/workflows/sample-browser-pages.yml.
export default defineConfig({
    vite: {
        plugins: [tailwindcss()],
        define: {
            'import.meta.env.DOTNET_VERSION': versionOf('_framework'),
            'import.meta.env.PLAYGROUND_VERSION': versionOf('_playground/_framework'),
        },
    },
})
