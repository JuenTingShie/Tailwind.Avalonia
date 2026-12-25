import type { Token } from '../data/pages'

// The same parts as in AxamlHighlighting.cs, but also for code that is still being typed.
const parts = /<!--[\s\S]*?(?:-->|$)|(?<open><\/?)(?<element>[\w:.]*)|(?<attribute>[\w:.]+)(?<equals>\s*=\s*)(?<quote>["'])(?<value>[^"'<]*)(?<end>\k<quote>?)|\/?>/g

/** Splits code into colored parts. Together they are the whole code. Each class is a part of its own. */
export function tokenize(code: string): Token[] {
    const tokens: Token[] = []
    const add = (kind: Token['kind'], text: string) => text && tokens.push({ kind, text })
    let position = 0

    for (const match of code.matchAll(parts)) {
        const { open, element, attribute, equals, quote, value, end } = match.groups!
        add('Text', code.slice(position, match.index))
        position = match.index + match[0].length

        if (open) {
            add('Punctuation', open)
            add('Element', element!)
        } else if (attribute) {
            add('Attribute', attribute)
            add('Punctuation', equals! + quote!)

            if (attribute === 'tw:Tw.Class') {
                value!.split(/(\s+)/).forEach(text => add(text.trim() ? 'UtilityClass' : 'Text', text))
            } else {
                add(/^\{(?!\})/.test(value!) ? 'MarkupExtension' : 'Value', value!)
            }

            add('Punctuation', end!)
        } else {
            add('Punctuation', match[0])
        }
    }

    add('Text', code.slice(position))
    return tokens
}

/** Something wrong in the code, from a position up to another one. */
export interface Finding {
    kind: 'error' | 'class'
    line: number
    start: number
    end: number
    text: string
}

/** Finds the places in the code that the texts from Show in Program.cs are about. */
export function locate(code: string, findings: string[]): Finding[] {
    const lineStarts = [0, ...[...code.matchAll(/\n/g)].map(({ index }) => index + 1)]
    const lineOf = (position: number) => lineStarts.findLastIndex(start => start <= position) + 1

    return findings.flatMap((finding): Finding[] => {
        const [kind, line, column, ...rest] = finding.split('\t')
        const text = rest.join('\t')
        const start = Number(line) > 0 ? (lineStarts[Number(line) - 1] ?? code.length) + Math.max(Number(column) - 1, 0) : -1

        if (kind === 'error') {
            return [{ kind, line: Number(line), start, end: start, text }]
        }

        // The class is in the tag that starts at the position.
        let position = start
        let isInClasses = false

        for (const token of tokenize(code.slice(start))) {
            if (token.kind === 'Attribute') {
                isInClasses = token.text === 'tw:Tw.Class'
            } else if (token.kind === 'Punctuation' && token.text.endsWith('>')) {
                break
            } else if (isInClasses && token.kind === 'UtilityClass' && token.text === text) {
                return [{ kind: 'class', line: lineOf(position), start: position, end: position + text.length, text }]
            }

            position += token.text.length
        }

        return []
    }).sort((a, b) => a.line - b.line || a.start - b.start)
}

/** Moves the findings along with a change of the code. Those in the changed part are left out. */
export function move(findings: Finding[], before: string, after: string): Finding[] {
    const shorter = Math.min(before.length, after.length)
    let same = 0
    let sameAtEnd = 0

    while (same < shorter && before[same] === after[same]) {
        same++
    }

    while (sameAtEnd < shorter - same && before.at(-1 - sameAtEnd) === after.at(-1 - sameAtEnd)) {
        sameAtEnd++
    }

    return findings.flatMap(finding => {
        if (finding.end < same) {
            return [finding]
        }

        const moved = after.length - before.length
        return finding.start > before.length - sameAtEnd ? [{ ...finding, start: finding.start + moved, end: finding.end + moved }] : []
    })
}
