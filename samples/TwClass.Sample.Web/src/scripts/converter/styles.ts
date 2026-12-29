import { color, length, sides, type Look, type Reader } from './look'

// Reads the look of a page from the styles that the browser worked out. The page has to be in a document that is shown.

const sized = [
    'width', 'height', 'min-width', 'min-height', 'max-width', 'max-height', 'margin-top', 'margin-right', 'margin-bottom', 'margin-left',
    'flex-basis', 'grid-template-columns', 'grid-template-rows', 'top', 'right', 'bottom', 'left',
] as const
const fontSizes: Record<number, string> = { 12: 'xs', 14: 'sm', 16: 'base', 18: 'lg', 20: 'xl', 24: '2xl', 30: '3xl', 36: '4xl', 48: '5xl', 60: '6xl', 72: '7xl', 96: '8xl', 128: '9xl' }
const fontWeights: Record<string, string> = { 100: 'thin', 200: 'extralight', 300: 'light', 400: 'normal', 500: 'medium', 600: 'semibold', 700: 'bold', 800: 'extrabold', 900: 'black' }
const radii: Record<number, string> = { 2: 'xs', 4: 'sm', 6: 'md', 8: 'lg', 12: 'xl', 16: '2xl', 24: '3xl', 32: '4xl' }

const pixels = (value: string) => parseFloat(value) || 0
const round = (value: number) => Number(value.toFixed(2))

export class StyleReader implements Reader {
    readonly #styles = new Map<Element, CSSStyleDeclaration>()
    readonly #set = new Map<Element, Record<(typeof sized)[number], string>>()
    readonly #view: Window

    constructor(readonly root: Element) {
        this.#view = root.ownerDocument.defaultView!
        const elements = [root, ...root.querySelectorAll('*')]

        // While nothing is shown, the browser gives the value that was set, such as auto or 50%, and not the size in pixels.
        const { style } = root.ownerDocument.documentElement
        style.setProperty('display', 'none', 'important')

        for (const element of elements) {
            const styles = this.#styleOf(element)
            this.#set.set(element, Object.fromEntries(sized.map(name => [name, styles.getPropertyValue(name)])) as Record<(typeof sized)[number], string>)
        }

        style.removeProperty('display')
    }

    look(element: Element): Look {
        const style = this.#styleOf(element)
        const set = this.#set.get(element)!
        const parent = element === this.root ? null : element.parentElement
        const parentStyle = parent && this.#styleOf(parent)
        const layout = /flex/.test(style.display) ? 'flex' : /grid/.test(style.display) ? 'grid' : 'flow'
        const look: Look = {
            level: 'block', layout, outer: [], box: [], panel: [],
            isPositioned: style.position !== 'static', isAbsolute: /absolute|fixed/.test(style.position), notes: [],
        }

        if (style.display === 'none' || style.visibility === 'hidden' || (look.isAbsolute && pixels(style.width) <= 1 && pixels(style.height) <= 1)) {
            look.level = 'none'
            return look
        }

        const isItem = !!parentStyle && /flex|grid/.test(parentStyle.display)
        this.#readBox(style, look)

        if (!parent) {
            this.#addPageColor(element, look)
        }

        this.#readPlace(element, style, set, parentStyle, look)

        if (!isItem && !look.isAbsolute && style.float === 'none') {
            look.level = style.display === 'inline' ? (look.box.some(name => /^(p|border|rounded|shadow)/.test(name)) ? 'atom' : 'inline') : /^inline-/.test(style.display) ? 'atom' : 'block'
        }

        // Floating elements in a row are the most common use.
        if (style.float !== 'none' && !isItem && !look.isAbsolute) {
            look.level = 'atom'
            look.notes.push(`float: ${style.float}: put in a row, because Avalonia has no floating elements`)

            if (style.float === 'right') {
                look.outer.push('ml-auto')
            }
        }

        if (layout !== 'flow') {
            this.#readPanel(style, set, look)
        }

        return look
    }

    text(element: Element) {
        return this.#text(this.#styleOf(element))
    }

    run(element: Element, around: Element) {
        const style = this.#styleOf(element)
        const outside = this.#text(this.#styleOf(around))
        const background = color(style.backgroundColor)
        const lines: string[] = []

        // A line under the text is not inherited, but goes on under the elements inside.
        for (let part: Element | null = element; part && part !== around; part = part.parentElement) {
            const line = this.#styleOf(part).textDecorationLine
            lines.push(...['underline', 'line-through'].filter(name => line.includes(name)))
        }

        return [
            ...(background ? [`bg-${background}`] : []),
            // A line has one height, and the alignment is that of the whole text.
            ...this.#text(style).filter(name => !outside.includes(name) && !/^text-(left|center|right|justify|wrap|nowrap)$/.test(name)).map(name => name.replace(/^(text-(?:\w+|\[[\d.]+px\]))\/\[.*/, '$1')),
            ...new Set(lines),
        ]
    }

    size(element: Element) {
        const { width, height } = element.getBoundingClientRect()
        return [length('w', round(width)), length('h', round(height))]
    }

    paint(shape: Element) {
        const style = this.#styleOf(shape)
        const fill = style.fill === 'none' ? undefined : /^url/.test(style.fill) ? 'gray-400' : color(style.fill)
        const stroke = style.stroke === 'none' ? undefined : /^url/.test(style.stroke) ? 'gray-400' : color(style.stroke)
        const width = round(pixels(style.strokeWidth))
        return [
            ...(fill ? [`fill-${fill}`] : []),
            ...(stroke ? [`stroke-${stroke}`, Number.isInteger(width) ? `stroke-${width}` : `stroke-[${width}px]`] : []),
        ]
    }

    marker(item: Element) {
        const type = this.#styleOf(item).listStyleType
        const items = [...(item.parentElement?.children ?? [])].filter(child => child.localName === 'li')
        return type === 'none' || this.#styleOf(item).display !== 'list-item' ? '' : type === 'decimal' ? `${items.indexOf(item) + 1}. ` : '• '
    }

    #styleOf(element: Element) {
        let style = this.#styles.get(element)

        if (!style) {
            // It follows later changes by itself.
            style = this.#view.getComputedStyle(element)
            this.#styles.set(element, style)
        }

        return style
    }

    #text(style: CSSStyleDeclaration) {
        const size = round(pixels(style.fontSize))
        const height = style.lineHeight === 'normal' ? '' : `/[${round(pixels(style.lineHeight))}px]`
        const classes = [`text-${fontSizes[size] ?? `[${size}px]`}${height}`]
        const add = (condition: boolean, name: string) => condition && classes.push(name)
        const align = style.textAlign.replace(/^-\w+-/, '')

        add(style.fontWeight !== '400', `font-${fontWeights[style.fontWeight] ?? `[${style.fontWeight}]`}`)
        add(/mono/i.test(style.fontFamily.split(',').at(-1)!) || /\bmono/i.test(style.fontFamily), 'font-mono')
        add(style.fontStyle !== 'normal', 'italic')
        classes.push(`text-${color(style.color) ?? 'transparent'}`)
        add(/^(center|right|justify)$/.test(align), `text-${align}`)
        add(align === 'end', 'text-right')
        add(style.letterSpacing !== 'normal' && pixels(style.letterSpacing) !== 0, `tracking-[${round(pixels(style.letterSpacing))}px]`)
        add(style.textTransform !== 'none', style.textTransform)
        add(/underline/.test(style.textDecorationLine), 'underline')
        add(/line-through/.test(style.textDecorationLine), 'line-through')

        const lines = style.getPropertyValue('-webkit-line-clamp')
        const whiteSpace = style.whiteSpace

        if (Number(lines)) {
            classes.push(`line-clamp-${lines}`)
        } else if (/nowrap/.test(whiteSpace)) {
            classes.push(style.textOverflow === 'ellipsis' ? 'truncate' : 'text-nowrap')
        } else {
            classes.push(/^pre/.test(whiteSpace) ? `whitespace-${whiteSpace}` : 'text-wrap')
        }

        return classes
    }

    /** Light text on a dark page could not be read without the color of the page. */
    #addPageColor(root: Element, look: Look) {
        if (!look.box.some(name => name.startsWith('bg-'))) {
            for (let part = root.parentElement; part; part = part.parentElement) {
                const page = color(this.#styleOf(part).backgroundColor)

                if (page) {
                    look.box.push(...(page === 'white' ? [] : [`bg-${page}`]))
                    return
                }
            }
        }
    }

    #readBox(style: CSSStyleDeclaration, look: Look) {
        const { box } = look
        const background = color(style.backgroundColor)
        const edges = ['top', 'right', 'bottom', 'left'] as const
        const get = (name: string) => style.getPropertyValue(name)

        if (background) {
            box.push(`bg-${background}`)
        }

        if (style.backgroundImage !== 'none') {
            const gradient = /^linear-gradient\((?:([\d.]+)deg|to ([\w ]+)|(?=rgb))(?:, )?(rgba?\([^)]+\))(?: 0%)?, (rgba?\([^)]+\))(?: 100%)?\)$/.exec(style.backgroundImage)

            if (gradient) {
                const [, degrees, side, from, to] = gradient
                const direction = side ? `to-${side.split(' ').map(word => word[0]).join('')}` : degrees ? `${round(Number(degrees))}` : 'to-b'
                box.push(`bg-linear-${direction}`, `from-${color(from!) ?? 'transparent'}`, `to-${color(to!) ?? 'transparent'}`)
            } else {
                look.notes.push(`background-image: ${style.backgroundImage.slice(0, 60)}: not converted`)
            }
        }

        const widths = edges.map(edge => (/none|hidden/.test(get(`border-${edge}-style`)) ? 0 : round(pixels(get(`border-${edge}-width`)))))
        const colors = edges.map(edge => color(get(`border-${edge}-color`)) ?? 'transparent')

        if (widths.some(Boolean)) {
            const width = (name: string, value: number) => (value === 1 ? name : Number.isInteger(value) ? `${name}-${value}` : `${name}-[${value}px]`)
            const drawn = edges.filter((_, index) => widths[index])

            if (widths.every(value => value === widths[0])) {
                box.push(width('border', widths[0]!))
            } else {
                drawn.forEach(edge => box.push(width(`border-${edge[0]}`, widths[edges.indexOf(edge)]!)))
            }

            const used = drawn.map(edge => colors[edges.indexOf(edge)]!)
            box.push(...(new Set(used).size === 1 ? [`border-${used[0]}`] : drawn.map((edge, index) => `border-${edge[0]}-${used[index]}`)))
            const line = get(`border-${drawn[0]}-style`)

            if (/dashed|dotted/.test(line)) {
                box.push(`border-${line}`)
            }
        }

        const corners = ['top-left', 'top-right', 'bottom-right', 'bottom-left'].map(corner => get(`border-${corner}-radius`))
        const radius = (name: string, value: string) => (/%/.test(value) || pixels(value) > 500 ? `${name}-full` : `${name}-${radii[pixels(value)] ?? `[${round(pixels(value))}px]`}`)

        if (corners.every(value => value === corners[0])) {
            pixels(corners[0]!) && box.push(radius('rounded', corners[0]!))
        } else {
            corners.forEach((value, index) => pixels(value) && box.push(radius(`rounded-${['tl', 'tr', 'br', 'bl'][index]}`, value)))
        }

        const shadows = [...style.boxShadow.matchAll(/(rgba?\([^)]+\)|\w+\([^)]+\)) (-?[\d.]+px) (-?[\d.]+px) (-?[\d.]+px) (-?[\d.]+px)( inset)?/g)]
            .filter(([, tone, ...lengths]) => color(tone!) && lengths.some(value => value && pixels(value)))
            .map(([, tone, x, y, blur, spread, inset]) => `${inset ? 'inset_' : ''}${[x, y, blur, spread].map(value => (pixels(value!) ? value : '0')).join('_')}_${tone!.replaceAll(', ', ',').replaceAll(' ', '_')}`)

        if (shadows.length) {
            box.push(`shadow-[${shadows.join(',')}]`)
        }

        box.push(...sides('p', edges.map(edge => round(pixels(get(`padding-${edge}`)))) as [number, number, number, number]))

        if (/hidden|clip/.test(style.overflowX) && (pixels(corners[0]!) || /hidden|clip/.test(style.overflowY))) {
            box.push('overflow-hidden')
        }
    }

    #readPlace(element: Element, style: CSSStyleDeclaration, set: Record<(typeof sized)[number], string>, parent: CSSStyleDeclaration | null, look: Look) {
        const { outer } = look
        const isFlexItem = !!parent && /flex/.test(parent.display)
        const isItem = isFlexItem || (!!parent && /grid/.test(parent.display))
        const isBorderBox = style.boxSizing === 'border-box'
        const extra = (...edges: string[]) => (isBorderBox ? 0 : edges.reduce((sum, edge) => sum + pixels(style.getPropertyValue(`padding-${edge}`)) + pixels(style.getPropertyValue(`border-${edge}-width`)), 0))

        if (parent) {
            const isAuto = (edge: 'left' | 'right') => set[`margin-${edge}`] === 'auto'
            const margin = (edge: string) => round(pixels(style.getPropertyValue(`margin-${edge}`)))
            const before = element.previousElementSibling && this.#styleOf(element.previousElementSibling)
            // Of the margins between two blocks only the larger one counts in CSS.
            const joined = !isItem && !look.isAbsolute && before && !/inline|none/.test(before.display) ? Math.min(Math.max(margin('top'), 0), Math.max(pixels(before.marginBottom), 0)) : 0
            outer.push(...sides('m', [round(margin('top') - joined), isAuto('right') ? 0 : margin('right'), margin('bottom'), isAuto('left') ? 0 : margin('left')]))

            if (isAuto('left') || isAuto('right')) {
                outer.push(isAuto('left') ? (isAuto('right') ? 'mx-auto' : 'ml-auto') : 'mr-auto')
            }
        }

        if (isFlexItem) {
            Number(style.flexGrow) && outer.push(style.flexGrow === '1' ? 'grow' : `grow-[${style.flexGrow}]`)
            style.flexShrink === '0' && outer.push('shrink-0')
            const basis = set['flex-basis']

            // An item of a column without a height starts from the height of its content. A FlexPanel makes it 0 high.
            const isFree = /^column/.test(parent.flexDirection) && !pixels(basis) && (this.#set.get(element.parentElement!)?.height ?? 'auto') === 'auto' && style.overflowY === 'visible'

            if (/^[\d.]+(px|%)$/.test(basis) && !isFree) {
                outer.push(pixels(basis) ? `basis-[${basis}]` : 'basis-0')
            }

            Number(style.order) && outer.push(`order-${style.order}`)
        }

        if (isItem && /^(flex-)?(start|end|center)$/.test(style.alignSelf)) {
            outer.push(`self-${style.alignSelf.replace('flex-', '')}`)
        }

        if (parent && /grid/.test(parent.display)) {
            for (const [name, start, end] of [['col', style.gridColumnStart, style.gridColumnEnd], ['row', style.gridRowStart, style.gridRowEnd]] as const) {
                const span = /^span (\d+)$/.exec(start) ?? /^span (\d+)$/.exec(end)
                span && outer.push(`${name}-span-${span[1]}`)
                Number(start) && outer.push(`${name}-start-${start}`)
                Number(end) && outer.push(`${name}-end-${end}`)
            }
        }

        for (const [name, property] of [['w', 'width'], ['h', 'height'], ['min-w', 'min-width'], ['min-h', 'min-height'], ['max-w', 'max-width'], ['max-h', 'max-height']] as const) {
            const value = set[property]

            if (/^[\d.]+px$/.test(value) && (pixels(value) || !name.startsWith('min'))) {
                outer.push(length(name, pixels(value) + (name.endsWith('w') ? extra('left', 'right') : extra('top', 'bottom'))))
            } else if (/^[\d.]+%$/.test(value) && pixels(value)) {
                outer.push(value === '100%' ? `${name}-full` : `${name}-[${value}]`)
            } else if (/^(calc|min|max|clamp)\(/.test(value) && /^(w|h)$/.test(name)) {
                outer.push(length(name, round(pixels(style.getPropertyValue(property)))))
            }
        }

        if (look.isAbsolute) {
            outer.push('absolute')
            style.position === 'fixed' && look.notes.push('position: fixed: converted to absolute, so it scrolls along')

            for (const edge of ['top', 'right', 'bottom', 'left'] as const) {
                const value = set[edge]

                if (/^-?[\d.]+(px|%)$/.test(value)) {
                    outer.push(value.endsWith('px') ? length(edge, pixels(value)) : `${edge}-[${value}]`)
                }
            }
        }

        if (Number(style.opacity) < 1) {
            outer.push(`opacity-${round(Number(style.opacity) * 100)}`)
        }

        if (style.transform !== 'none') {
            look.notes.push('transform: not converted')
        }
    }

    #readPanel(style: CSSStyleDeclaration, set: Record<(typeof sized)[number], string>, look: Look) {
        const { panel } = look
        const align = (value: string) => value.replace(/^(flex|space)-/, '')

        if (look.layout === 'flex') {
            style.flexDirection !== 'row' && panel.push(`flex-${style.flexDirection.replace('column', 'col')}`)
            style.flexWrap !== 'nowrap' && panel.push(`flex-${style.flexWrap}`)
            const justify = align(style.justifyContent)

            if (/^(center|end|between|around|evenly)$/.test(justify)) {
                panel.push(`justify-${justify}`)
            }
        } else {
            // Names of lines are of no use here.
            const tracks = (value: string) => value.replace(/\[[^\]]*\]/g, '').trim().replace(/,\s+/g, ',').replace(/\s+/g, '_')
            const columns = tracks(set['grid-template-columns'])

            if (/auto-(fill|fit)/.test(columns)) {
                panel.push(`grid-cols-${style.gridTemplateColumns.replace(/\[[^\]]*\]/g, '').trim().split(/\s+/).filter(size => pixels(size)).length}`)
            } else {
                const same = /^repeat\((\d+),(?:1fr|minmax\(0(?:px)?,1fr\))\)$/.exec(columns)
                panel.push(same ? `grid-cols-${same[1]}` : columns === 'none' ? 'grid-cols-1' : `grid-cols-[${columns}]`)
            }

            set['grid-template-rows'] !== 'none' && panel.push(`grid-rows-[${tracks(set['grid-template-rows'])}]`)
        }

        if (/^(center|start|end)$/.test(align(style.alignItems))) {
            panel.push(`items-${align(style.alignItems)}`)
        } else if (/baseline/.test(style.alignItems)) {
            look.notes.push('align-items: baseline: not converted')
        }

        const [row, column] = [round(pixels(style.rowGap)), round(pixels(style.columnGap))]

        if (row === column) {
            row && panel.push(length('gap', row))
        } else {
            row && panel.push(length('gap-y', row))
            column && panel.push(length('gap-x', column))
        }
    }
}
