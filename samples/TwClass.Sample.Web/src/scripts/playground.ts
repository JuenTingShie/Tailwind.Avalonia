import type { Token } from '../data/pages'
import { locate, locateInTheme, move, tokenize, tokenizeTheme, type Finding } from './axaml'
import { color } from './codeView'
import { startPanes } from './panes'

/** How long to wait for the next key before the preview follows. */
const PAUSE = 300

document.addEventListener('astro:page-load', () => {
    if (document.getElementById('playground')) {
        open()
    }
})

function open() {
    const main = document.getElementById('playground')!
    const list = document.getElementById('findings')!
    const frame = document.querySelector('iframe')!
    const closed = new AbortController()
    let shown: { code: string; theme: string } | undefined
    let isReady = false
    /** How many times the preview got code that it has not answered yet. */
    let waiting = 0
    let timer: ReturnType<typeof setTimeout> | undefined

    // The text is only kept in this browser. Without a change of the reader the page shows its sample.
    const code = startEditor('code', 'playground', tokenize, showSoon)
    const theme = startEditor('variables', 'playground-theme', tokenizeTheme, showSoon)
    const selected = startTabs([code, theme])
    startPanes(main, closed.signal)
    tellState()

    document.getElementById('reset')!.addEventListener('click', () => selected().reset())

    addEventListener('message', ({ data, source }) => {
        if (source !== frame.contentWindow) {
            return
        }

        if (!data) {
            isReady = true
            shown = undefined
            waiting = 0
            show()
            return
        }

        // An error that stops the preview comes without a question.
        waiting = Math.max(waiting - 1, 0)

        if (!waiting && isShown()) {
            const isInTheme = (finding: string) => finding.startsWith('theme\t')
            const answers = data as string[]
            const inTheme = locateInTheme(theme.text(), answers.filter(isInTheme))
            const inCode = locate(code.text(), answers.filter(answer => !isInTheme(answer)))
            theme.mark(inTheme)
            code.mark(inCode)
            list.replaceChildren(...[...inTheme, ...inCode].map(describe))
        }

        tellState()
    }, { signal: closed.signal })

    document.addEventListener('astro:before-swap', () => {
        clearTimeout(timer)
        closed.abort()
    }, { once: true })

    function isShown() {
        return shown?.code === code.text() && shown.theme === theme.text()
    }

    /** Tells on the page if the preview is still loading, has to answer, or has answered the code as it is now. */
    function tellState() {
        main.dataset['state'] = !isReady ? 'loading' : waiting || !isShown() ? 'busy' : 'done'
    }

    function showSoon() {
        clearTimeout(timer)
        timer = setTimeout(show, PAUSE)
        tellState()
    }

    function show() {
        if (isReady && !isShown()) {
            shown = { code: code.text(), theme: theme.text() }
            waiting++
            frame.contentWindow!.postMessage(shown, location.origin)
        }

        tellState()
    }
}

type Editor = ReturnType<typeof startEditor>

/** Colors the text of a text area, and keeps it in localStorage under a name. */
function startEditor(id: string, stored: string, split: (text: string) => Token[], onChange: () => void) {
    const area = document.getElementById(id) as HTMLTextAreaElement
    const colored = area.parentElement!.querySelector('pre')!
    const sample = area.dataset['sample']!
    let findings: Finding[] = []
    let text = area.value = localStorage.getItem(stored) ?? sample
    const draw = () => color(colored, split(text), findings)
    draw()

    area.addEventListener('input', () => {
        findings = move(findings, text, area.value)
        text = area.value
        draw()
        onChange()

        if (text === sample) {
            localStorage.removeItem(stored)
        } else {
            localStorage.setItem(stored, text)
        }
    })

    // A new line starts below the text of the one before.
    area.addEventListener('keydown', event => {
        if (event.key === 'Enter' && !event.isComposing && !event.ctrlKey && !event.metaKey) {
            event.preventDefault()
            const line = text.slice(text.lastIndexOf('\n', area.selectionStart - 1) + 1, area.selectionStart)
            insert(`\n${/^[ \t]*/.exec(line)![0]}`)
        }
    })

    // Unlike a new value, this can be undone with Ctrl+Z.
    function insert(added: string) {
        area.focus()
        document.execCommand('insertText', false, added)
    }

    return {
        id,
        text: () => text,
        mark(found: Finding[]) {
            findings = found
            draw()
        },
        reset() {
            area.select()
            insert(sample)
        },
    }
}

/** Shows one of the editors at a time. Returns a function that tells which one. */
function startTabs(editors: Editor[]) {
    const tabs = editors.map(({ id }) => document.getElementById(`${id}-tab`)!)
    let selected = 0

    function select(index: number) {
        selected = index
        tabs.forEach((tab, number) => {
            tab.ariaSelected = String(number === index)
            tab.tabIndex = number === index ? 0 : -1
            document.getElementById(tab.getAttribute('aria-controls')!)!.hidden = number !== index
        })
    }

    tabs.forEach((tab, index) => {
        tab.addEventListener('click', () => select(index))
        tab.addEventListener('keydown', ({ key }) => {
            const step = { ArrowLeft: -1, ArrowRight: 1 }[key]

            if (step) {
                select((index + step + tabs.length) % tabs.length)
                tabs[selected]!.focus()
            }
        })
    })

    return () => editors[selected]!
}

function describe({ kind, line, text }: Finding) {
    const item = document.createElement('li')
    const place = line > 0 ? `${kind === 'theme' ? 'Theme, line' : 'Line'} ${line}: ` : ''
    item.textContent = `${place}${kind === 'class' ? `${text} has no effect` : text}`
    return item
}
