import { locate, tokenize, type Finding } from '../axaml'
import { color } from '../codeView'
import { copyText } from '../copy'
import { startPanes } from '../panes'
import { join, readDropped, readFiles, type Files } from './files'
import { MOST_ELEMENTS, parse, start, toAxaml, type Note, type Result } from './index'
import { Original } from './original'
import { reads } from './variables'

/** How long to wait for the next key before the result follows. */
const PAUSE = 300

document.addEventListener('astro:page-load', () => {
    if (document.getElementById('converter')) {
        open()
    }
})

function open() {
    const byId = <T extends HTMLElement>(id: string) => document.getElementById(id) as T
    const main = byId('converter')
    const html = byId<HTMLTextAreaElement>('html')
    const css = byId<HTMLTextAreaElement>('css')
    const colored = byId('axaml')
    const list = byId('notes')
    const picked = byId('picked')
    const input = byId('input')
    const frame = byId<HTMLIFrameElement>('preview')
    const closed = new AbortController()
    const { signal } = closed
    const original = new Original(byId<HTMLIFrameElement>('original'), element => convert(element), signal)
    const empty: Result = { code: '', notes: [], count: 0, needsCss: false, variables: [] }
    let result = empty
    let findings: Finding[] = []
    /** The body of the page in the frame, when there is CSS. */
    let body: HTMLElement | undefined
    let run = 0
    let isReady = false
    let shown: string | undefined
    let timer: ReturnType<typeof setTimeout> | undefined

    startPanes(main, signal)

    for (const box of [html, css]) {
        box.addEventListener('input', () => {
            clearTimeout(timer)
            timer = setTimeout(update, PAUSE)
        })
    }

    byId('copy').addEventListener('click', event => void copyText(event.currentTarget as HTMLElement, result.code))
    byId('whole').addEventListener('click', () => {
        original.pick(null)
        convert(null)
    })
    byId<HTMLInputElement>('files').addEventListener('change', async event => {
        const chooser = event.currentTarget as HTMLInputElement
        const files = [...chooser.files!]
        chooser.value = ''
        take(await readFiles(files))
    })

    input.addEventListener('dragover', event => {
        if (event.dataTransfer!.types.includes('Files')) {
            event.preventDefault()
            input.dataset['drop'] = 'true'
        }
    })
    input.addEventListener('dragleave', event => {
        if (!input.contains(event.relatedTarget as globalThis.Node | null)) {
            delete input.dataset['drop']
        }
    })
    input.addEventListener('drop', async event => {
        delete input.dataset['drop']

        if (event.dataTransfer!.types.includes('Files')) {
            event.preventDefault()
            take(await readDropped(event.dataTransfer!.items))
        }
    })

    addEventListener('message', ({ data, source }) => {
        if (source !== frame.contentWindow) {
            return
        }

        if (!data) {
            isReady = true
            shown = undefined
            preview()
        } else if (shown === result.code) {
            // The preview does not know the variables of the page, and there is a note about them.
            findings = locate(result.code, data as string[]).filter(finding => finding.kind !== 'class' || !reads(finding.text, result.variables))
            draw()
        }
    }, { signal })

    document.addEventListener('astro:before-swap', () => {
        clearTimeout(timer)
        run = -1
        closed.abort()
    }, { once: true })

    // A browser can bring back what was in the boxes.
    void update()

    function take(files: Files) {
        if (files.html[0]) {
            html.value = files.html[0].text
        }

        if (files.css.length) {
            css.value = join(files.css, parse(html.value).links)
            byId<HTMLDetailsElement>('css-box').open = true
        }

        if (files.html.length || files.css.length) {
            void update()
        } else {
            list.replaceChildren(line('There is no .css or .html file in what you dropped.'))
        }
    }

    async function update() {
        const current = ++run
        const page = parse(html.value)
        const styles = [page.styles, css.value].filter(text => text.trim()).join('\n')
        const isEmpty = !page.root.childElementCount && !page.root.textContent.trim()
        body = undefined

        if (!isEmpty && styles) {
            const next = await original.show(page, styles)

            if (current !== run) {
                return
            }

            body = next
        }

        main.dataset['hasCss'] = String(!!body)

        if (!body && byId<HTMLInputElement>('view-original').checked) {
            byId<HTMLInputElement>('view-axaml').checked = true
        }

        if (isEmpty) {
            show(empty)
        } else if (body) {
            convert(null)
        } else {
            show(toAxaml(start(page.root), false))
        }
    }

    /** Converts one element of the page with CSS, or all of it. */
    function convert(element: Element | null) {
        picked.textContent = element ? `<${element.localName}>` : ''
        main.dataset['picked'] = String(!!element)

        if (body) {
            show(toAxaml(element ?? start(body), true))
        }
    }

    function show(next: Result) {
        result = next
        findings = []
        main.dataset['hasResult'] = String(!!result.code)
        draw()
        preview()
    }

    function preview() {
        if (!frame.src && result.code) {
            // It is a large download, so only when there is something to show.
            frame.src = frame.dataset['src']!
        } else if (isReady && shown !== result.code) {
            shown = result.code
            frame.contentWindow!.postMessage({ code: result.code || '<Border />', theme: '' }, location.origin)
        }
    }

    function draw() {
        color(colored, tokenize(result.code), findings)
        const lines: HTMLElement[] = []

        if (result.count > MOST_ELEMENTS) {
            lines.push(line(`This has ${result.count.toLocaleString('en')} elements, and the limit is ${MOST_ELEMENTS.toLocaleString('en')}. ${body ? 'Click a part of it in Original.' : 'Copy a smaller part of the page.'}`))
        }

        if (result.needsCss) {
            lines.push(line('Most of these classes are not from Tailwind CSS. Add the CSS of the page to get its look.'))
        }

        const noEffect = new Map<string, Note>()

        for (const finding of findings) {
            const text = finding.kind === 'class' ? `${finding.text} has no effect` : finding.text
            const note = noEffect.get(text)

            if (note) {
                note.count++
            } else {
                noEffect.set(text, { line: finding.line, text, count: 1 })
            }
        }

        const notes = [...result.notes, ...noEffect.values()].sort((a, b) => (a.line || Infinity) - (b.line || Infinity))
        list.replaceChildren(...lines, ...notes.map(note => line(`${note.line > 0 ? `Line ${note.line}: ` : ''}${note.text}${note.count > 1 ? ` (${note.count} times)` : ''}`)))
    }
}

function line(text: string) {
    const item = document.createElement('li')
    // A name does not break after its hyphens, unless it is longer than the line.
    item.append(...text.split(/(--[\w-]+)/).map((part, index) => {
        if (index % 2 === 0) {
            return part
        }

        const name = document.createElement('span')
        name.className = 'inline-block max-w-full'
        name.textContent = part
        return name
    }))
    return item
}
