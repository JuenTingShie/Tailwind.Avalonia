import { defineConfig } from 'astro/config'
import tailwindcss from '@tailwindcss/vite'

// GitHub Pages passes --site and --base, see .github/workflows/sample-browser-pages.yml.
export default defineConfig({
    vite: { plugins: [tailwindcss()] },
})
