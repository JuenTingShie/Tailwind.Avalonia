import { tokenize, type Finding } from './axaml'

/** Shows code in its colors, one element for each line, with the findings marked. */
export function color(target: Element, code: string, findings: Finding[]) {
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
