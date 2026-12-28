import { locate, move, tokenize, type Finding } from './axaml'

// The code is only kept in this browser. Without a change of the reader the page shows its sample.
const STORED = 'playground'

/** The side of the code that the reader chose for the preview. The page itself reads it too, before the first paint. */
const SIDE = 'playground-side'

/** Where the preview is on the right without a choice, and not below. Same limit as --breakpoint-wide. */
const wide = matchMedia('(width >= 60rem)')

/** How long to wait for the next key before the preview follows. */
const PAUSE = 300

document.addEventListener('astro:page-load', () => {
    if (document.getElementById('playground')) {
        open()
    }
})

function open() {
    const editor = document.getElementById('code') as HTMLTextAreaElement
    const colored = document.querySelector('.editor pre')!
    const list = document.getElementById('findings')!
    const frame = document.querySelector('iframe')!
    const sample = editor.dataset['sample']!
    const closed = new AbortController()
    let findings: Finding[] = []
    let code = editor.value = localStorage.getItem(STORED) ?? sample
    let shown: string | undefined
    let isReady = false
    let timer: ReturnType<typeof setTimeout> | undefined

    color(colored, code, findings)

    editor.addEventListener('input', () => {
        findings = move(findings, code, editor.value)
        code = editor.value
        color(colored, code, findings)
        clearTimeout(timer)
        timer = setTimeout(show, PAUSE)

        if (code === sample) {
            localStorage.removeItem(STORED)
        } else {
            localStorage.setItem(STORED, code)
        }
    })

    // A new line starts below the text of the one before.
    editor.addEventListener('keydown', event => {
        if (event.key === 'Enter' && !event.isComposing && !event.ctrlKey && !event.metaKey) {
            event.preventDefault()
            const line = code.slice(code.lastIndexOf('\n', editor.selectionStart - 1) + 1, editor.selectionStart)
            insert(`\n${/^[ \t]*/.exec(line)![0]}`)
        }
    })

    document.getElementById('reset')!.addEventListener('click', () => {
        editor.select()
        insert(sample)
    })

    const sides = document.getElementById('side')!
    sides.addEventListener('change', event => {
        localStorage.setItem(SIDE, (event.target as HTMLInputElement).value)
    })
    wide.addEventListener('change', () => {
        if (!localStorage.getItem(SIDE)) {
            sides.querySelector<HTMLInputElement>(`[value="${wide.matches ? 'right' : 'below'}"]`)!.checked = true
        }
    }, { signal: closed.signal })

    addEventListener('message', ({ data, source }) => {
        if (source !== frame.contentWindow) {
            return
        }

        if (!data) {
            isReady = true
            show()
        } else if (shown === code) {
            findings = locate(code, data as string[])
            color(colored, code, findings)
            list.replaceChildren(...findings.map(describe))
        }
    }, { signal: closed.signal })

    document.addEventListener('astro:before-swap', () => {
        clearTimeout(timer)
        closed.abort()
    }, { once: true })

    function show() {
        if (isReady && shown !== code) {
            shown = code
            frame.contentWindow!.postMessage(code, location.origin)
        }
    }

    // Unlike a new value, this can be undone with Ctrl+Z.
    function insert(text: string) {
        editor.focus()
        document.execCommand('insertText', false, text)
    }
}

function describe({ kind, line, text }: Finding) {
    const item = document.createElement('li')
    item.textContent = `${line > 0 ? `Line ${line}: ` : ''}${kind === 'class' ? `${text} has no effect` : text}`
    return item
}

function color(target: Element, code: string, findings: Finding[]) {
    const lines = [newLine()]
    let position = 0

    for (const { kind, text } of tokenize(code)) {
        const hasEffect = !findings.some(finding => finding.kind === 'class' && finding.start === position)

        text.split('\n').forEach((part, index) => {
            if (index > 0) {
                lines.push(newLine())
            }

            const span = document.createElement('span')
            span.className = `token-${kind}${hasEffect ? '' : ' no-effect'}`
            span.textContent = part
            lines.at(-1)!.append(span)
        })
        position += text.length
    }

    for (const { kind, start } of findings) {
        if (kind === 'error' && start >= 0) {
            lines[code.slice(0, start).split('\n').length - 1]!.classList.add('line-error')
        }
    }

    target.replaceChildren(...lines)
}

function newLine() {
    const line = document.createElement('div')
    line.className = 'line'
    return line
}
