import { startDotnet } from './dotnet'

// Runs in the frame of the playground: gets the code from playground.ts and answers with what is wrong in it.

/** The methods of Program.cs in samples/TailwindCSS.Avalonia.Sample.Playground. */
interface Preview {
    Show(code: string): string[]
    SetTheme(dark: boolean): void
}

const status = document.getElementById('status')!
const site = parent.document.documentElement
let preview: Preview | undefined

function followTheme() {
    document.documentElement.dataset['theme'] = site.dataset['theme']!
    preview?.SetTheme(site.dataset['theme'] === 'dark')
}

followTheme()
new MutationObserver(followTheme).observe(site, { attributeFilter: ['data-theme'] })

try {
    const exports = await startDotnet(`_playground/_framework/dotnet.js?v=${import.meta.env.PLAYGROUND_VERSION}`, size => (status.textContent = `Loading the preview… ${size}`))
    preview = exports.TailwindCSS.Avalonia.Sample.Playground.Program as Preview
    followTheme()
    addEventListener('message', ({ data, source }) => {
        if (source === parent) {
            parent.postMessage(preview!.Show(data), location.origin)
        }
    })
    status.remove()
    // Asks for the code.
    parent.postMessage(null, location.origin)
} catch (error) {
    console.error(error)
    status.textContent = 'The preview could not start. Reload the page to try again.'
}
