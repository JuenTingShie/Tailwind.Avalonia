import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { defineConfig } from 'astro/config'
import tailwindcss from '@tailwindcss/vite'

// It names the other files of .NET, whose names change with their content, so it is different after every change.
const dotnet = readFileSync(join(import.meta.dirname, 'public/_framework/dotnet.js'))

// GitHub Pages passes --site and --base, see .github/workflows/sample-browser-pages.yml.
export default defineConfig({
    vite: {
        plugins: [tailwindcss()],
        define: { 'import.meta.env.DOTNET_VERSION': JSON.stringify(createHash('sha256').update(dotnet).digest('hex').slice(0, 10)) },
    },
})
