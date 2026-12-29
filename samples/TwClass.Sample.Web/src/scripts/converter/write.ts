/** An element of the AXAML. */
export interface Node {
    name: string
    attributes: Record<string, string | number>
    classes: string[]
    children: Node[]
    /** What is not converted, or not quite. */
    notes: string[]
    /** Whether the children are on the same line, because spaces between them count. */
    isLine?: boolean
}

export interface Note {
    line: number
    text: string
    /** How often it came up. */
    count: number
}

export const node = (name: string, classes: string[] = [], children: Node[] = [], attributes: Node['attributes'] = {}, notes: string[] = []): Node => ({ name, attributes, classes, children, notes })

const escape = (text: string) =>
    text
        // A character that XML does not have.
        .replace(/[\0-\x08\x0b\x0c\x0e-\x1f\ufffe\uffff]/g, '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;')
        .replaceAll('\t', '&#9;')
        .replaceAll('\n', '&#10;')

/** Writes the elements as text, and tells in which lines the notes are. */
export function write(root: Node): { code: string; notes: Note[] } {
    const lines: string[] = []
    const notes = new Map<string, Note>()

    const tag = ({ name, attributes, classes }: Node) => {
        const parts = Object.entries(attributes).map(([key, value]) => {
            const text = String(value)
            // Text that starts with a brace would be a markup extension.
            return `${key}="${text.startsWith('{') ? '{}' : ''}${escape(text)}"`
        })
        const list = [...new Set(classes)].join(' ')
        return `<${[name, ...parts, ...(list ? [`tw:Tw.Class="${escape(list)}"`] : [])].join(' ')}`
    }

    const visit = (item: Node, indent: string) => {
        for (const text of item.notes) {
            const note = notes.get(text)
            note ? note.count++ : notes.set(text, { line: lines.length + 1, text, count: 1 })
        }

        if (!item.children.length) {
            lines.push(`${indent}${tag(item)} />`)
        } else if (item.isLine) {
            lines.push(`${indent}${tag(item)}>${item.children.map(child => `${tag(child)} />`).join('')}</${item.name}>`)
        } else {
            lines.push(`${indent}${tag(item)}>`)
            item.children.forEach(child => visit(child, `${indent}    `))
            lines.push(`${indent}</${item.name}>`)
        }
    }

    visit(root, '')
    return { code: lines.join('\n'), notes: [...notes.values()] }
}
