import type { Parsed } from './index'

/** The page is laid out for a window of this width, however wide its frame is. */
const WIDTH = 1280

// Nothing in the frame can run, and this keeps it from loading anything. It has to be there before the rest.
const empty = `<!doctype html><html><head><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; img-src data:; font-src data:"></head><body></body></html>`

/** The mouse is over an element while it is picked, and an animation can start with nothing to see. */
const withoutStates = (css: string) => css.replace(/(?<!\\):(hover|active|focus|focus-visible|focus-within)(?![\w-])/g, ':not(*)')

const marks = `
*, ::before, ::after { animation: none !important; transition: none !important; }
:hover:not(:has(:hover)):not(html, body) { outline: 2px dashed #38bdf8 !important; outline-offset: -2px !important; cursor: pointer !important; }
[data-picked] { outline: 2px solid #0284c7 !important; outline-offset: -2px !important; }`

/** The frame with the pasted page in its own styles. A click on an element picks it. */
export class Original {
    #body: HTMLElement | undefined

    constructor(readonly frame: HTMLIFrameElement, readonly onPick: (element: Element) => void, signal: AbortSignal) {
        const resize = new ResizeObserver(() => this.#fit())
        resize.observe(frame.parentElement!)
        signal.addEventListener('abort', () => resize.disconnect())
    }

    /** Shows a page and gives its body, or nothing when another page came in the meantime. */
    async show({ root }: Parsed, css: string): Promise<HTMLElement | undefined> {
        await new Promise<void>(resolve => {
            this.frame.addEventListener('load', () => resolve(), { once: true })
            this.frame.srcdoc = empty
        })

        const page = this.frame.contentDocument!

        for (const text of [withoutStates(css), marks]) {
            const style = page.createElement('style')
            style.textContent = text
            page.head.append(style)
        }

        const body = page.importNode(root, true)
        page.body.replaceWith(body)
        this.#body = body

        // Links stay where they are, and a click only picks.
        page.addEventListener('click', event => {
            event.preventDefault()
            event.stopPropagation()

            const target = event.target as Element

            if (target !== page.documentElement && target !== body) {
                // A part of a drawing is of no use without the rest.
                this.pick(target.closest('svg') ?? target)
                this.onPick(target.closest('svg') ?? target)
            }
        }, true)
        this.#fit()
        return body
    }

    pick(element: Element | null) {
        this.#body?.querySelectorAll('[data-picked]').forEach(picked => picked.removeAttribute('data-picked'))
        element?.setAttribute('data-picked', '')
    }

    /** Makes the page smaller when there is less room than it needs. */
    #fit() {
        const { clientWidth, clientHeight } = this.frame.parentElement!
        const scale = Math.min(clientWidth / WIDTH, 1) || 1
        Object.assign(this.frame.style, { width: `${WIDTH}px`, height: `${clientHeight / scale}px`, scale: String(scale), transformOrigin: '0 0' })
    }
}
