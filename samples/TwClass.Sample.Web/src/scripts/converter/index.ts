import { ClassReader } from './classes'
import { convert } from './elements'
import { StyleReader } from './styles'
import { missingVariables, notesFor } from './variables'
import { write, type Note } from './write'

export type { Note }

/** More elements than this take long, and nobody reads that much AXAML. */
export const MOST_ELEMENTS = 2000

export interface Result {
    code: string
    notes: Note[]
    /** How many elements there are, also when they are too many. */
    count: number
    /** Whether most classes are not from Tailwind CSS, so that the look is missing without the CSS. */
    needsCss: boolean
    /** The theme variables in the classes that the app has to set. */
    variables: string[]
}

export interface Parsed {
    root: HTMLElement
    /** The CSS in the HTML itself. */
    styles: string
    /** The style sheets that the page uses, in order. */
    links: { file: string; media: string }[]
}

/** Elements that never show anything, or that could load or run something. */
const left = 'script, style, link, meta, base, title, noscript, template, head'

/** Reads pasted HTML, a whole page or a part of one. Nothing in it runs or loads. */
export function parse(html: string): Parsed {
    const page = new DOMParser().parseFromString('<!doctype html><body></body>', 'text/html')

    if (/<(html|body|head)[\s>]/i.test(html)) {
        const whole = new DOMParser().parseFromString(html, 'text/html')
        const styles = stylesIn(whole)
        const links = [...whole.querySelectorAll('link[rel~="stylesheet"]')].map(link => ({ file: fileOf(link.getAttribute('href') ?? ''), media: link.getAttribute('media') ?? '' }))
        whole.querySelectorAll(left).forEach(element => element.remove())
        return { root: whole.body, styles, links }
    }

    // A template also takes parts that are only allowed in another element, such as a row of a table.
    const template = page.createElement('template')
    template.innerHTML = html
    const styles = stylesIn(template.content)
    template.content.querySelectorAll(left).forEach(element => element.remove())
    page.body.append(...inTable(page, template.content))
    return { root: page.body, styles, links: [] }
}

/** The name of the file in an address. */
export function fileOf(address: string) {
    const name = address.replace(/[?#].*$/, '').split('/').at(-1)!

    try {
        return decodeURIComponent(name)
    } catch {
        return name
    }
}

/** The style elements that are not a part of a drawing. */
const stylesIn = (root: ParentNode) => [...root.querySelectorAll('style')].filter(style => !style.closest('svg')).map(style => style.textContent).join('\n')

/** Puts rows and cells without a table into one. */
function inTable(page: Document, content: DocumentFragment): ChildNode[] {
    const nodes = [...content.childNodes]
    const first = content.firstElementChild?.localName ?? ''

    if (!/^(tr|td|th|tbody|thead|tfoot)$/.test(first)) {
        return nodes
    }

    const table = page.createElement('table')
    const outside = /^t[dh]$/.test(first) ? table.insertRow() : first === 'tr' ? table.createTBody() : table
    outside.append(...nodes)
    return [table]
}

/** The only element of the page, or its body. */
export function start(body: Element): Element {
    const hasText = [...body.childNodes].some(child => child.nodeType === 3 && child.nodeValue!.trim())
    return body.childElementCount === 1 && !hasText && !body.hasAttribute('class') && !body.hasAttribute('style') ? body.firstElementChild! : body
}

/** Converts an element of a page. With the CSS of the page it has to be in a document that is shown. */
export function toAxaml(root: Element, hasCss: boolean): Result {
    const count = root.querySelectorAll('*').length + 1

    if (count > MOST_ELEMENTS) {
        return { code: '', notes: [], count, needsCss: false, variables: [] }
    }

    const reader = hasCss ? new StyleReader(root) : new ClassReader(root)
    const result = convert(root, reader)
    const { code, notes } = write(result)
    const variables = missingVariables(result)
    notes.push(...notesFor(variables))

    if (reader instanceof ClassReader && reader.harmless.size) {
        notes.push({ line: 0, text: `Left out, because they make no difference here: ${[...reader.harmless].join(' ')}`, count: 1 })
    }

    const needsCss = reader instanceof ClassReader && (reader.total ? reader.unknown * 2 > reader.total : false)
    return { code, notes, count, needsCss, variables }
}
