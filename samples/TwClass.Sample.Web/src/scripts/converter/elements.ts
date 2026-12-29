import { split, type Look, type Reader } from './look'
import { node, type Node } from './write'

/** Fluent puts these on the left of the place they get, which also stops a FlexPanel from moving them. */
const leftAligned = /^(Button|HyperlinkButton|CheckBox|RadioButton|ComboBox|Expander|ToggleSwitch|CalendarDatePicker|TimePicker)$/
const pictures = /^(img|picture|video|audio|canvas|iframe|object|embed)$/

interface Parent {
    look: Look
    /** The children need a Border, because the panel draws lines between them. */
    divides: boolean
}

/** Makes the controls for an element and everything inside. */
export function convert(root: Element, reader: Reader): Node {
    const absolute: Node[] = []
    /** Elements that a control draws by itself. */
    const skipped = new Set<Element>()
    const result = element(root, null, absolute)
    return absolute.length ? node('Panel', [], [...(result ? [result] : []), ...absolute]) : (result ?? node('StackPanel'))

    function element(source: Element, parent: Parent | null, around: Node[]): Node | null {
        const look = reader.look(source)

        if (look.level === 'none' || skipped.has(source)) {
            return null
        }

        // Absolute elements inside go into a Panel around this one, or further out.
        const own: Node[] = look.isPositioned || !parent ? [] : around
        const isOwner = own !== around
        let result = control(source, look, own)

        if (isOwner && own.length) {
            result = withAbsolute(result, look, own)
        }

        if (!result) {
            return null
        }

        if (parent?.divides && result.name !== 'Border') {
            result = node('Border', [], [result])
        }

        if (leftAligned.test(result.name) && parent && parent.look.layout !== 'flow') {
            result.attributes['HorizontalAlignment'] = 'Stretch'
        }

        result.notes.unshift(...look.notes)

        if (look.isAbsolute && parent) {
            around.push(result)
            return null
        }

        return result
    }

    /** The Border stays outside, so that the edges count from its inside, as in CSS. */
    function withAbsolute(result: Node | null, look: Look, inside: Node[]): Node {
        if (result?.name === 'Border' && look.box.length) {
            const padding = result.classes.filter(name => /^-?p[xytrblse]?-/.test(split(name)[1]))
            result.classes = result.classes.filter(name => !padding.includes(name))
            const content = padding.length ? [node('Border', padding, result.children)] : result.children
            result.children = [node('Panel', [], [...content, ...inside])]
            return result
        }

        if (result) {
            const outer = result.classes.filter(name => look.outer.includes(name))
            result.classes = result.classes.filter(name => !outer.includes(name))
            return node('Panel', outer, [result, ...inside])
        }

        return node('Panel', look.outer, inside)
    }

    function control(source: Element, look: Look, own: Node[]): Node | null {
        const tag = source.localName
        const { outer, box } = look
        const all = [...outer, ...box]
        const get = (name: string) => source.getAttribute(name) ?? ''

        if (tag === 'svg') {
            return drawing(source, look)
        }

        if (pictures.test(tag)) {
            const address = get('src') || source.querySelector('img')?.getAttribute('src') || ''
            const text = tag === 'img' || tag === 'picture'
                ? `img: placeholder for ${address.startsWith('data:') ? 'an embedded picture' : address || 'a picture'}${get('alt') ? ` (${get('alt')})` : ''}`
                : `${tag}: placeholder, no such control`
            const size = [...outer, ...reader.size(source)]
            return node('Border', [...size, 'bg-gray-200', ...box.filter(name => /^(rounded|border|shadow|ring)/.test(split(name)[1]))], [], {}, [text])
        }

        switch (tag) {
            case 'br': case 'wbr': case 'template': case 'datalist': case 'source': case 'col': case 'colgroup':
                return null
            case 'hr':
                return node('Border', box.some(name => /^(border|bg|h)-/.test(split(name)[1])) || outer.some(name => /^h-/.test(name)) ? all : [...all, 'border-t', 'border-gray-300'])
            case 'input':
                return input(source as HTMLInputElement, look)
            case 'textarea':
                return node('TextBox', [...all, ...plain(source)], [], { ...placeholder(source), AcceptsReturn: 'True', TextWrapping: 'Wrap', MinLines: get('rows') || 2 })
            case 'select': {
                const options = [...source.querySelectorAll('option')]
                const chosen = options.findIndex(option => option.hasAttribute('selected'))
                return node('ComboBox', [...all, ...plain(source)], options.map(option => node('ComboBoxItem', [], [], { Content: clean(option.textContent).trim() })), { SelectedIndex: Math.max(chosen, 0) })
            }
            case 'progress': case 'meter':
                return node('ProgressBar', all, [], { Value: get('value') || 0, Maximum: get('max') || 1 })
            case 'dialog':
                if (!source.hasAttribute('open')) {
                    return node('Border', [], [], {}, ['dialog: left out while it is closed, no such control'])
                }
                break
            case 'details': {
                const summary = [...source.children].find(child => child.localName === 'summary')
                // The arrow that turns. An Expander has its own.
                const arrow = summary?.querySelector('svg')

                if (arrow && /open:/.test(`${arrow.getAttribute('class')} ${arrow.parentElement!.getAttribute('class')}`)) {
                    skipped.add(arrow)

                    if (arrow.parentElement !== summary && arrow.parentElement!.childElementCount === 1 && !arrow.parentElement!.textContent.trim()) {
                        skipped.add(arrow.parentElement!)
                    }
                }

                const kids = flow(source, look, own, child => child !== summary)
                const header = summary && element(summary, { look, divides: false }, own)
                const expander = node('Expander', outer, kids.length > 1 ? [node('StackPanel', look.panel, kids)] : kids, { HorizontalAlignment: 'Stretch', ...(source.hasAttribute('open') ? { IsExpanded: 'True' } : {}) })
                if (header) {
                    expander.children.unshift(node('Expander.Header', [], [header]))
                }
                return box.length ? node('Border', [...expander.classes.splice(0), ...box], [expander]) : expander
            }
            case 'fieldset': {
                const legend = [...source.children].find(child => child.localName === 'legend')
                if (legend && box.some(name => /^border/.test(name))) {
                    const kids = flow(source, look, own, child => child !== legend)
                    // Its border would be drawn twice with the classes.
                    return node('GroupBox', [...outer, ...box.filter(name => /^p[xytrblse]?-/.test(split(name)[1]))], kids.length > 1 ? [node('StackPanel', look.panel, kids)] : kids, { Header: clean(legend.textContent).trim() })
                }
                break
            }
            case 'table':
                return table(source as HTMLTableElement, look, own)
        }

        const isButtonLike = box.some(name => /^(bg|border|ring|inset-ring)/.test(name)) && box.some(name => /^p[xytrblse]?-/.test(name))

        if (tag === 'button' || (tag === 'a' && isButtonLike && !source.querySelector('p, h1, h2, h3, h4, h5, h6, li, article'))) {
            return button(source, look, own)
        }

        const isEmptyCustom = tag.includes('-') && !source.childNodes.length
        const kids = flow(source, look, own)
        const content = panel(look, kids)

        if (tag === 'a' && source.hasAttribute('href') && content) {
            return node('HyperlinkButton', [...outer, ...box, ...(has(box, /^p[xytrblse]?-/) ? [] : ['p-0'])], [unlined(content)], { ...address(source), HorizontalContentAlignment: 'Stretch', ...(look.level !== 'block' || has(outer, /^(w|size|max-w|m[xlrse]|justify-self|self)-/) ? {} : { HorizontalAlignment: 'Stretch' }) })
        }

        const result = wrap(look, content)

        if (isEmptyCustom) {
            return node('Border', all, [], {}, [`${tag}: its content is not in the copied HTML`])
        }

        return result
    }

    /** Puts a control that does not fill its place at the start of it, because Avalonia would put it in the middle. */
    function place(item: Node, look: Look, around: Look) {
        const isRow = around.layout === 'flex' && !has(around.panel, /^flex-col/)

        if (look.isAbsolute || isRow || has(around.panel, /^(items|justify-items|place-items)-/) || has(look.outer, /^(m[xlrse]-auto|(justify-)?self-.*|place-self-.*)$/)) {
            return
        }

        const name = around.layout === 'flex' ? 'self-start' : 'justify-self-start'

        for (const [variants, utility] of look.outer.map(split)) {
            if (/^(w|size)-(?!full|auto|screen|dvw)/.test(utility) || (/^max-w-(?!full|none)/.test(utility) && item.name === 'TextBlock')) {
                item.classes.push(variants + name)
            }
        }
    }

    /** The Border and the panel or text inside. */
    function wrap(look: Look, content: Node | null): Node | null {
        const { outer, box } = look

        if (box.length || (outer.length && !content)) {
            return node('Border', [...outer, ...box], content ? [content] : [])
        }

        if (content && outer.length) {
            const isOwn = /^(StackPanel|FlexPanel|Grid|TextBlock)$/.test(content.name) && !content.classes.some(name => outerNames.test(split(name)[1]))

            if (!isOwn) {
                return node('Border', outer, [content])
            }

            content.classes.unshift(...outer)
        }

        return content
    }

    function panel(look: Look, kids: Node[]): Node | null {
        if (look.layout === 'flex') {
            return kids.length ? node('FlexPanel', look.panel, kids) : null
        }

        if (look.layout === 'grid') {
            if (!kids.length) {
                return null
            }

            // A Grid cannot have its columns in the middle, but it can be in the middle itself.
            const isCentered = (name: string) => /^place-content-center$/.test(split(name)[1])
            const centered = look.panel.filter(isCentered).flatMap(name => ['justify-self-center', 'self-center'].map(center => split(name)[0] + center))
            return node('Grid', [...look.panel.filter(name => !isCentered(name)), ...centered], kids)
        }

        return kids.length > 1 ? node('StackPanel', look.panel, kids) : (kids[0] ?? null)
    }

    /** The children of an element: a control for each block, and one for the lines of text between them. */
    function flow(source: Element, look: Look, own: Node[], isWanted: (child: Element) => boolean = () => true): Node[] {
        const result: Node[] = []
        const parent = { look, divides: look.panel.some(name => /^divide-/.test(split(name)[1])) }
        const marker = source.localName === 'li' ? reader.marker(source) : ''
        let line: (Node | { text: string; classes: string[]; notes: string[] })[] = marker ? [{ text: marker, classes: [], notes: [] }] : []

        for (const child of source.childNodes) {
            if (child.nodeType === 3) {
                addText(child.nodeValue!, [])
            } else if (child.nodeType === 1) {
                const part = child as Element

                if (!isWanted(part)) {
                    continue
                }

                const { level, outer } = reader.look(part)

                // Only text can be next to other text in a flex or grid container.
                if (look.layout !== 'flow' && part.localName !== 'br') {
                    flush()
                }

                if (part.localName === 'br') {
                    line.push({ text: '\n', classes: [], notes: [] })
                } else if (level === 'inline' && look.layout === 'flow' && isText(part) && !isAlone(part)) {
                    addRuns(part)
                } else if (level === 'inline' && look.layout !== 'flow' && isText(part) && !isAlone(part)) {
                    // An item of a flex or grid container.
                    const text = textBlock(runsOf(part, part), part)
                    const itemLook = reader.look(part)
                    const item = text && wrap(itemLook, text)
                    if (item) {
                        item.notes.unshift(...itemLook.notes)
                        result.push(parent.divides && item.name !== 'Border' ? node('Border', [], [item]) : item)
                    }
                } else {
                    const isAtom = look.layout === 'flow' && (level === 'atom' || level === 'inline') && !outer.includes('w-full')

                    if (!isAtom && !reader.look(part).isAbsolute) {
                        flush()
                    }

                    const item = element(part, parent, own)

                    if (item && isAtom) {
                        line.push(item)
                    } else if (item) {
                        place(item, reader.look(part), look)
                        result.push(item)
                    }
                }
            }
        }

        flush()
        return result

        function addText(value: string, classes: string[], notes: string[] = []) {
            const text = isPreformatted(source) ? value : clean(value)

            if (text.trim() || (line.length && text)) {
                line.push({ text, classes, notes })
            }
        }

        function addRuns(part: Element) {
            for (const run of runsOf(part, source)) {
                addText(run.text, run.classes, run.notes)
            }
        }

        function flush() {
            const parts = line
            line = []

            if (parts.every(part => 'text' in part)) {
                const text = textBlock(parts, source)
                text && result.push(parent.divides ? node('Border', [], [text]) : text)
                return
            }

            // Boxes in a line of text, such as a badge or a picture.
            const items: Node[] = []
            let texts: { text: string; classes: string[]; notes: string[] }[] = []
            let hasSpace = false
            const addTexts = () => {
                const text = textBlock(texts, source)
                hasSpace ||= texts.some(part => /^\s|\s$/.test(part.text))
                text && items.push(text)
                texts = []
            }

            for (const part of parts) {
                if ('text' in part) {
                    texts.push(part)
                } else {
                    addTexts()
                    items.push(part)
                }
            }

            addTexts()
            const align = source.localName === 'button' ? 'center' : reader.text(source).find(name => /^text-(center|right)$/.test(name))?.slice(5)

            if (items.length === 1) {
                const [item] = items as [Node]

                if (!item.classes.some(name => /^(w-|size-|mx-auto|ml-auto|absolute)/.test(name))) {
                    item.classes.push(`justify-self-${align === 'center' ? 'center' : align === 'right' ? 'end' : 'start'}`)
                }

                result.push(item)
            } else {
                items.filter(item => leftAligned.test(item.name)).forEach(item => (item.attributes['HorizontalAlignment'] = 'Stretch'))
                result.push(node('FlexPanel', ['flex-wrap', 'items-center', ...(hasSpace ? ['gap-1'] : []), ...(align ? [`justify-${align === 'right' ? 'end' : align}`] : [])], items))
            }
        }
    }

    function isPreformatted(source: Element) {
        return reader.text(source).some(name => /^whitespace-pre/.test(name))
    }

    /** Whether there is only text in an element that is part of a line. */
    function isText(source: Element): boolean {
        return !/^(svg|input|button|select|textarea|details)$/.test(source.localName) && !pictures.test(source.localName) &&
            [...source.children].every(child => {
                const { level, isAbsolute } = reader.look(child)
                return level === 'none' || (level === 'inline' && !isAbsolute && isText(child))
            })
    }

    /** Whether a link is not in a line of text, but next to other controls or blocks. */
    function isAlone(source: Element): boolean {
        if (source.localName !== 'a' || !source.hasAttribute('href') || !source.textContent.trim()) {
            return false
        }

        const parent = source.parentElement!

        if (source !== root && reader.look(parent).layout !== 'flow') {
            return true
        }

        return [...parent.childNodes].every(child =>
            child === source || (child.nodeType === 1 ? /^(block|none)$/.test(reader.look(child as Element).level) : child.nodeType !== 3 || !child.nodeValue!.trim()))
    }

    function linkNote(source: Element) {
        return source.localName === 'a' && source.getAttribute('href') ? ['link in text: only its look is converted'] : []
    }

    function runsOf(source: Element, around: Element): { text: string; classes: string[]; notes: string[] }[] {
        const { level, notes } = reader.look(source)

        if (level === 'none') {
            return []
        }

        const classes = source === around ? [] : reader.run(source, around)
        const runs = [...source.childNodes].flatMap(child =>
            child.nodeType === 3
                ? [{ text: isPreformatted(source) ? child.nodeValue! : clean(child.nodeValue!), classes, notes: [] as string[] }]
                : child.nodeType !== 1
                    ? []
                    : (child as Element).localName === 'br' ? [{ text: '\n', classes: [], notes: [] }] : runsOf(child as Element, around))

        if (runs[0] && source !== around) {
            runs[0].notes = [...notes, ...linkNote(source), ...runs[0].notes]
        }

        return runs
    }

    function textBlock(parts: { text: string; classes: string[]; notes: string[] }[], source: Element): Node | null {
        const runs = parts.filter(part => part.text).map(part => ({ ...part }))

        if (!isPreformatted(source)) {
            while (runs[0] && !runs[0].text.trim()) {
                runs.shift()
            }

            while (runs.length && !runs.at(-1)!.text.trim()) {
                runs.pop()
            }

            if (runs.length) {
                runs[0]!.text = runs[0]!.text.trimStart()
                runs.at(-1)!.text = runs.at(-1)!.text.trimEnd()
            }

            // Of two spaces in a row only one counts, also when they are in different elements.
            runs.forEach((run, index) => {
                if (/\s$/.test(runs[index - 1]?.text ?? '') && run.text !== '\n') {
                    run.text = run.text.replace(/^ /, '')
                }
            })
        }

        const notes = runs.flatMap(run => run.notes)
        const joined = runs.filter(run => run.text).reduce<typeof runs>((list, run) => {
            const last = list.at(-1)

            if (last && last.text !== '\n' && run.text !== '\n' && last.classes.join() === run.classes.join()) {
                last.text += run.text
                return list
            }

            return [...list, run]
        }, [])

        if (!joined.length) {
            return null
        }

        const classes = reader.text(source)

        if (joined.length === 1) {
            return node('TextBlock', [...without(classes, joined[0]!.classes), ...joined[0]!.classes], [], { Text: joined[0]!.text }, notes)
        }

        const children = joined.map(run => (run.text === '\n' ? node('LineBreak') : node('Run', run.classes, [], { Text: run.text })))
        return { ...node('TextBlock', classes, children, {}, notes), isLine: true }
    }

    function button(source: Element, look: Look, own: Node[]): Node {
        const text = reader.text(source)
        const kids = flow(source, look, own)
        const { outer, box } = look
        const defaults = [
            ...(has(box, /^bg-/) ? [] : ['bg-transparent']),
            ...(has(box, /^p[xytrblse]?-/) ? [] : ['p-0']),
            ...(has(box, /^rounded/) ? [] : ['rounded-none']),
        ]
        const [first] = kids
        const isPlain = kids.length === 1 && first!.name === 'TextBlock' && first!.attributes['Text'] !== undefined && !has(text, /^(underline|line-through|overline)$/)
        const align = has(look.panel, /^justify-(between|around|evenly)$/) || kids.some(kid => has(kid.classes, /^(grow|flex-1|flex-auto)$/)) ? 'Stretch' : has(text, /^text-(left|start)$/) || (source.localName === 'a' && !has(text, /^text-(center|right|end)$/) && !has(look.panel, /^(justify|items|place-content|place-items)-center$/)) ? 'Left' : has(text, /^text-(right|end)$/) ? 'Right' : 'Center'
        const fills = look.level === 'block' && !has(outer, /^(w|size|max-w|m[xlrse]|justify-self|self)-/) && source.localName === 'a'
        const attributes = { ...(isPlain ? { Content: first!.attributes['Text']! } : {}), HorizontalContentAlignment: align, ...(fills ? { HorizontalAlignment: 'Stretch' } : {}) }
        // A Button has no use for the alignment, the wrapping and the line height of its text.
        const classes = text.filter(name => !/^(text-(left|center|right|justify|start|end|wrap|nowrap|pretty|balance)|whitespace-.*|leading-.*|truncate|line-clamp-.*|underline|line-through|overline|no-underline|decoration-.*|underline-offset-.*)$/.test(split(name)[1])).map(name => name.replace(/(text-(?:\w+|\[[\d.]+px\]))\/.*$/, '$1'))
        const content = isPlain ? null : panel(look, kids)
        const hidden = kids.some(kid => kid.attributes['Text'] || kid.children.some(child => child.attributes['Text'])) ? '' : clean(source.textContent).trim()
        const label = source.getAttribute('aria-label') || (isPlain ? '' : hidden)
        return node('Button', [...outer, ...defaults, ...box, ...classes], content ? [content] : [], { ...attributes, ...(label ? { 'AutomationProperties.Name': label } : {}) }, isPlain ? first!.notes : [])
    }

    function input(source: HTMLInputElement, look: Look): Node | null {
        const type = (source.getAttribute('type') ?? 'text').toLowerCase()
        const all = [...look.outer, ...look.box]
        const value = source.getAttribute('value') ?? ''
        const isChecked: Node['attributes'] = source.hasAttribute('checked') ? { IsChecked: 'True' } : {}
        const limits = Object.fromEntries((['min', 'max', 'step'] as const).filter(name => Number.isFinite(parseFloat(source.getAttribute(name) ?? ''))).map(name => [{ min: 'Minimum', max: 'Maximum', step: type === 'range' ? 'TickFrequency' : 'Increment' }[name], parseFloat(source.getAttribute(name)!)]))

        switch (type) {
            case 'hidden':
                return null
            case 'checkbox':
                return node('CheckBox', [...look.outer, 'p-0'], [], isChecked)
            case 'radio':
                return node('RadioButton', [...look.outer, 'p-0'], [], { ...(source.name ? { GroupName: source.name } : {}), ...isChecked })
            case 'range':
                return node('Slider', look.outer, [], { Minimum: 0, Maximum: 100, ...limits, Value: parseFloat(value) || 50 })
            case 'number':
                return node('NumericUpDown', [...all, ...plain(source)], [], { ...placeholder(source), ...limits, ...(Number.isFinite(parseFloat(value)) ? { Value: parseFloat(value) } : {}) })
            case 'date':
                return node('CalendarDatePicker', all)
            case 'time':
                return node('TimePicker', all)
            case 'submit': case 'button': case 'reset':
                return node('Button', [...all, ...plain(source)], [], { Content: value || (type === 'reset' ? 'Reset' : 'Submit'), HorizontalContentAlignment: 'Center' })
            case 'file': case 'color': case 'image': case 'month': case 'week': case 'datetime-local':
                return node('Border', [...all, 'bg-gray-200', ...(has(look.outer, /^(h|size)-/) ? [] : ['h-9'])], [], {}, [`input type="${type}": placeholder, no such control`])
            default:
                return node(source.hasAttribute('list') ? 'AutoCompleteBox' : 'TextBox', [...all, ...plain(source)], [], {
                    ...placeholder(source), ...(value ? { Text: value } : {}), ...(type === 'password' ? { PasswordChar: '•' } : {}),
                }, source.hasAttribute('list') ? ['datalist: its suggestions are not converted'] : [])
        }
    }

    /** The text classes that a control for typing can use. */
    function plain(source: Element) {
        return reader.text(source).filter(name => !/^(text-(left|start|wrap|nowrap|pretty|balance)|whitespace-.*|leading-.*|truncate|line-clamp-.*|underline|uppercase|lowercase|capitalize)$/.test(split(name)[1])).map(name => name.replace(/(text-(?:\w+|\[[\d.]+px\]))\/.*$/, '$1'))
    }

    function table(source: HTMLTableElement, look: Look, own: Node[]): Node | null {
        const rows = [...source.rows].filter(row => reader.look(row).level !== 'none')
        const count = Math.max(1, ...rows.map(row => [...row.cells].reduce((sum, cell) => sum + cell.colSpan, 0)))
        const cells = rows.flatMap((row, index) => {
            const section = row.parentElement!
            const isLast = rows[index + 1]?.parentElement !== section
            const lines = index === rows.length - 1 ? [] : (isLast ? look : reader.look(section)).panel.filter(name => /^divide-/.test(split(name)[1])).map(name => name.replace(/divide-y(?=$|-)/, 'border-b').replace('divide-', 'border-'))
            const outside = [...reader.look(section).box, ...reader.look(row).box].filter(name => !/^(rounded|shadow|p)/.test(split(name)[1]))

            return [...row.cells].flatMap(cell => {
                const cellLook = reader.look(cell)

                if (cellLook.level === 'none') {
                    return []
                }

                const kids = flow(cell, cellLook, own)
                const content = panel(cellLook, kids)

                if (content?.name === 'TextBlock') {
                    content.classes.push('self-center')
                }

                const span = [...(cell.colSpan > 1 ? [`col-span-${cell.colSpan}`] : []), ...(cell.rowSpan > 1 ? [`row-span-${cell.rowSpan}`] : [])]
                // The columns share the width, and the row has the height of its highest cell.
                const size = cellLook.outer.filter(name => !/^(min-|max-)?[wh]-/.test(split(name)[1]))
                return [node('Border', [...span, ...size, ...without(outside, cellLook.box), ...lines, ...cellLook.box], content ? [content] : [], {}, cellLook.notes)]
            })
        })

        if (!cells.length) {
            return null
        }

        const isWide = has(look.outer, /^(min-)?w-full$/)
        // Columns of the same width would cut off text that does not wrap.
        const isSame = isWide && !cells.some(cell => cell.children.some(child => has(child.classes, /^(text-nowrap|whitespace-nowrap|truncate)$/)))
        const columns = isSame ? `grid-cols-${count}` : isWide && count > 1 ? `grid-cols-[repeat(${count - 1},auto)_1fr]` : `grid-cols-[repeat(${count},auto)]`
        const grid = node('Grid', [columns], cells)
        const caption = source.caption && element(source.caption, { look, divides: false }, own)
        const content = caption ? node('StackPanel', [], [caption, grid]) : grid
        return look.box.length ? node('Border', [...look.outer, ...look.box], [content]) : (content.classes.unshift(...look.outer), content)
    }

    function drawing(source: Element, look: Look): Node {
        const box = source.getAttribute('viewBox')?.trim().split(/[\s,]+/).map(Number)
        const number = (part: Element, name: string) => parseFloat(part.getAttribute(name) ?? '') || 0
        const [left = 0, top = 0, width = number(source, 'width') || 24, height = number(source, 'height') || 24] = box ?? []
        const notes: string[] = []
        const inherited = (part: Element, name: string) => part.closest(`[${name}]`)?.getAttribute(name) ?? ''
        const shapes = [...source.querySelectorAll('path, circle, ellipse, rect, line, polyline, polygon, text, image, use')].flatMap(shape => {
            const tag = shape.localName

            if (shape.closest('defs, clipPath, mask, symbol, marker, pattern')) {
                return []
            }

            if (/^(text|image|use)$/.test(tag)) {
                notes.push(`svg ${tag}: not converted`)
                return []
            }

            if (shape.closest('[transform]') && source.contains(shape.closest('[transform]'))) {
                notes.push('svg transform: not converted')
            }

            const classes = reader.paint(shape)
            const get = (name: string) => number(shape, name)
            const place = (x: number, y: number) => ({ ...(x ? { 'Canvas.Left': x } : {}), ...(y ? { 'Canvas.Top': y } : {}) })
            const ends = {
                ...(inherited(shape, 'stroke-linecap') === 'round' ? { StrokeLineCap: 'Round' } : {}),
                ...(inherited(shape, 'stroke-linejoin') === 'round' ? { StrokeJoin: 'Round' } : {}),
            }
            // Without this Avalonia leaves out areas where parts of a path overlap.
            const rule = classes.some(name => /^fill-/.test(split(name)[1])) && !/evenodd/.test(inherited(shape, 'fill-rule')) ? 'F1 ' : ''

            switch (tag) {
                case 'path':
                    return shape.getAttribute('d') ? [node('Path', classes, [], { Data: rule + clean(shape.getAttribute('d')!).trim(), ...ends })] : []
                case 'circle': case 'ellipse': {
                    const [x, y] = tag === 'circle' ? [get('r'), get('r')] : [get('rx'), get('ry')]
                    // The stroke is on both sides of the edge in SVG, and inside of it in Avalonia.
                    const stroke = classes.some(name => /^stroke-/.test(split(name)[1])) ? parseFloat(inherited(shape, 'stroke-width')) || 1 : 0
                    return [node('Ellipse', classes, [], { ...place(get('cx') - x - stroke / 2, get('cy') - y - stroke / 2), Width: x * 2 + stroke, Height: y * 2 + stroke })]
                }
                case 'rect': {
                    const stroke = classes.some(name => /^stroke-/.test(split(name)[1])) ? parseFloat(inherited(shape, 'stroke-width')) || 1 : 0
                    const radius = get('rx') || get('ry')
                    return [node('Rectangle', classes, [], { ...place(get('x') - stroke / 2, get('y') - stroke / 2), Width: get('width') + stroke, Height: get('height') + stroke, ...(radius ? { RadiusX: radius, RadiusY: get('ry') || radius } : {}) })]
                }
                case 'line':
                    return [node('Path', classes, [], { Data: `M${get('x1')} ${get('y1')}L${get('x2')} ${get('y2')}`, ...ends })]
                default:
                    return [node('Path', classes, [], { Data: `${rule}M${clean(shape.getAttribute('points') ?? '').trim()}${tag === 'polygon' ? 'z' : ''}`, ...ends })]
            }
        })
        const canvas = node('Canvas', [], shapes, { Width: width, Height: height, ...(left || top ? { RenderTransform: `translate(${-left}px,${-top}px)` } : {}) })
        const view = node('Viewbox', [...look.outer, ...reader.size(source)], [canvas], {}, [...new Set(notes)])
        return look.box.length ? node('Border', [...view.classes.splice(0), ...look.box], [view]) : view
    }
}

const outerNames = /^-?(m[xytrblse]?|w|h|size|min|max|self|justify-self|grow|shrink|basis|absolute|top|left|right|bottom|inset|flex-1|flex-auto|col|row|order|opacity)(-|$)/
const clean = (text: string) => text.replace(/[ \t\n\r\f]+/g, ' ')
const has = (names: string[], pattern: RegExp) => names.some(name => pattern.test(name.replace(/!$/, '')))

/** Leaves out the color and size that the classes of a Run replace. */
function without(names: string[], others: string[]) {
    const kind = (name: string) => {
        const [variants, utility] = split(name)
        const match = /^(bg|text|font|border)-/.exec(utility)
        return match && variants + match[1] + (match[1] === 'text' ? (/^text-(xs|sm|base|lg|\d?xl|\[\d)/.test(utility) ? 'size' : /^text-(left|center|right|wrap|nowrap|justify)/.test(utility) ? utility : 'color') : match[1] === 'border' ? (/^border-(\[#|\w+-\d+|white|black|transparent)/.test(utility) ? 'color' : utility) : '')
    }
    const replaced = new Set(others.map(kind).filter(Boolean))
    return names.filter(name => !replaced.has(kind(name)))
}

const placeholder = (source: Element): Node['attributes'] => (source.getAttribute('placeholder') ? { PlaceholderText: source.getAttribute('placeholder')! } : {})
const address = (source: Element): Node['attributes'] => (/^https?:\/\//.test(source.getAttribute('href') ?? '') ? { NavigateUri: source.getAttribute('href')! } : {})

/** Text in a HyperlinkButton is blue and has a line under it without this. */
function unlined(item: Node): Node {
    if (item.name === 'TextBlock' && !item.classes.some(name => /^(underline|line-through)$/.test(split(name)[1]) && !split(name)[0])) {
        item.classes.push('no-underline')
    }

    if (item.name === 'TextBlock' && !item.classes.some(name => /^text-(\[(#|rgb|hsl|okl)|[a-z]+-\d|white|black|transparent|current|inherit)/.test(name))) {
        item.classes.push('text-black')
    }

    item.children.forEach(unlined)
    return item
}
