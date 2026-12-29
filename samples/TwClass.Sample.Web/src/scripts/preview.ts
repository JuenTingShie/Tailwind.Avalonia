import { startDotnet } from './dotnet'

// Runs in the frame of the playground or the converter: gets the code from their page and answers with what is wrong in it.

/** The methods of Program.cs in samples/TwClass.Sample.Playground. */
interface Preview {
    Show(code: string, theme: string): string[]
    SetTheme(dark: boolean): void
}

const status = document.getElementById('status')!
const site = parent.document.documentElement
let preview: Preview | undefined

/** The pages that the converter gets are made for a light background. */
const isLight = new URLSearchParams(location.search).has('light')

function followTheme() {
    const theme = isLight ? 'light' : site.dataset['theme']!
    document.documentElement.dataset['theme'] = theme
    preview?.SetTheme(theme === 'dark')
}

followTheme()
new MutationObserver(followTheme).observe(site, { attributeFilter: ['data-theme'] })

try {
    const exports = await startDotnet(`_playground/_framework/dotnet.js?v=${import.meta.env.PLAYGROUND_VERSION}`, size => (status.textContent = `Loading the preview… ${size}`))
    preview = exports.TwClass.Sample.Playground.Program as Preview
    followTheme()
    let hasStopped = false
    addEventListener('message', ({ data, source }) => {
        if (source !== parent) {
            return
        }

        if (hasStopped) {
            // Avalonia does not draw again after an error in its layout. A new start asks for the code again.
            location.reload()
        } else {
            parent.postMessage(preview!.Show(data.code, data.theme), location.origin)
        }
    })
    const stop = (message: string) => {
        hasStopped = true
        parent.postMessage([`error\t0\t0\tThe preview stopped: ${message.replace(/^Uncaught (Error: )?/, '').split('\n')[0]}`], location.origin)
    }
    addEventListener('error', ({ message }) => stop(message))
    // .NET reports its errors this way.
    addEventListener('unhandledrejection', ({ reason }) => stop(reason instanceof Error ? reason.message : String(reason)))
    status.remove()
    // Asks for the code.
    parent.postMessage(null, location.origin)
} catch (error) {
    console.error(error)
    status.textContent = 'The preview could not start. Reload the page to try again.'
}
