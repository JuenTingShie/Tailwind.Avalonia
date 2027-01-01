import { length, namedColor, split, variable, type Look, type Reader } from './look'

// Reads the classes of a page that is made with Tailwind CSS. They stay as they are, with their variants, and only go to
// the control that can use them.

/** Names that Tailwind CSS v4.3 has replaced. */
const renamed: [RegExp, string][] = [
    [/^rounded(-(?:[trblse]|[tb][lr]|[se][se]))?$/, 'rounded$1-sm'],
    [/^shadow$/, 'shadow-sm'],
    [/^shadow-inner$/, 'inset-shadow-sm'],
    [/^drop-shadow$/, 'drop-shadow-sm'],
    [/^(backdrop-)?blur$/, '$1blur-sm'],
    [/^(-?)start-/, '$1inset-s-'],
    [/^(-?)end-/, '$1inset-e-'],
    [/^bg-gradient-to-/, 'bg-linear-to-'],
    [/^flex-(grow|shrink)/, '$1'],
    // Avalonia only knows whether text wraps.
    [/^text-(balance|pretty)$/, 'text-wrap'],
    [/^overflow-ellipsis$/, 'text-ellipsis'],
    [/^break-words$/, 'wrap-break-word'],
    [/^outline-none$/, 'outline-hidden'],
    [/^max-w-screen-sm$/, 'max-w-[40rem]'],
    [/^max-w-screen-md$/, 'max-w-[48rem]'],
    [/^max-w-screen-lg$/, 'max-w-[64rem]'],
    [/^max-w-screen-xl$/, 'max-w-[80rem]'],
    [/^max-w-screen-2xl$/, 'max-w-[96rem]'],
    [/^(leading-|text-[\w.]+\/)none$/, '$1[1]'],
    [/^(leading-|text-[\w.]+\/)tight$/, '$1[1.25]'],
    [/^(leading-|text-[\w.]+\/)snug$/, '$1[1.375]'],
    [/^(leading-|text-[\w.]+\/)normal$/, '$1[1.5]'],
    [/^(leading-|text-[\w.]+\/)relaxed$/, '$1[1.625]'],
    [/^(leading-|text-[\w.]+\/)loose$/, '$1[2]'],
    // Before v4 a variable was in square brackets.
    [/([-/])\[((?:[a-z-]+:)?--[\w-]+)\]/g, '$1($2)'],
]

/** Without these the page looks almost the same, or a control does it by itself. */
const harmless =
    /^(select-(none|text|all|auto)|resize(-.*)?|appearance-.*|isolate|isolation-auto|transform(-gpu|-cpu)?|filter|backdrop-filter|will-change-.*|touch-.*|box-(border|content)|list-(none|inside|outside|disc|decimal)|flow-root|contents|table-(auto|fixed)|border-(collapse|separate|spacing-.*)|align-(middle|top|baseline)|not-prose|relative|\[-(webkit|moz)-.*)$/

const displays = /^(block|inline-block|inline|flex|inline-flex|grid|inline-grid|table|table-row|table-cell|table-row-group|table-header-group|contents|flow-root|list-item)$/

const outer =
    /^-?(m|mx|my|mt|mr|mb|ml|ms|me|w|h|size|min-w|min-h|max-w|max-h|self|justify-self|place-self|flex-(\d+|auto|initial|none|[[(].*)|grow|shrink|basis|order|col|row|absolute|sticky|static|top|right|bottom|left|inset(-(x|y|s|e|bs|be))?|z|hidden|visible|invisible|collapse|sr-only|not-sr-only|aspect|translate|rotate|scale|skew|origin|perspective|backface|opacity|transition|duration|delay|ease|animate|cursor|pointer-events|group|peer|@container|mix-blend)(-|\/|$)/

const panel =
    /^-?(gap|space|flex-(row|col|wrap|nowrap)|justify|items|content|place-(content|items)|grid|auto-(cols|rows)|divide)(-|$)/

const box =
    /^-?(p|px|py|pt|pr|pb|pl|ps|pe|bg|border|rounded|shadow|inset-shadow|ring|inset-ring|outline|overflow|overscroll|from|via|to|backdrop|blur|brightness|contrast|grayscale|hue-rotate|invert|saturate|sepia|drop-shadow|mask|scroll|snap|accent|caret|scheme|scrollbar)(-|$)/

// As in Tailwind, a variable is for the first thing that a class can set, unless there is a type in front of it:
// text-(--x) is a color, and text-(length:--x) a size.
const textGroups: [string, RegExp][] = [
    ['size', /^text-(xs|sm|base|lg|\d?xl|\[([\d.]+(px|r?em|ex|ch|ic|cap|lh|%|cm|mm|Q|in|p[ct]|[sld]?v([whib]|min|max)|cq([whib]|min|max))|(calc|min|max|clamp|--spacing)\(.*\))\]|[[(](length|percentage|size|absolute-size|relative-size):.*[\])])(\/|$)/],
    ['align', /^text-(left|center|right|justify|start|end)$/],
    ['wrap', /^(text-(wrap|nowrap|balance|pretty)|whitespace-.*)$/],
    ['cut', /^(truncate|text-(ellipsis|clip)|line-clamp-.*)$/],
    ['shadow', /^text-shadow(-|$)/],
    ['color', /^text-/],
    ['weight', /^font-(thin|extralight|light|normal|medium|semibold|bold|extrabold|black|\d+|\[\d+\]|\((?!family-name:|generic-name:).*|\[(var\(|number:|(calc|min|max|clamp)\().*)$/],
    ['family', /^font-/],
    ['leading', /^leading-/],
    ['tracking', /^-?tracking-/],
    ['italic', /^(not-)?italic$/],
    ['case', /^(uppercase|lowercase|capitalize|normal-case)$/],
    ['line', /^(underline|overline|line-through|no-underline)$/],
    ['decoration', /^decoration-/],
    ['offset', /^-?underline-offset-/],
    ['break', /^(break-(normal|all|keep)|wrap-.*|hyphens-.*)$/],
    ['indent', /^-?(indent|tab)-/],
    ['digits', /^(normal-nums|ordinal|slashed-zero|lining-nums|oldstyle-nums|proportional-nums|tabular-nums|diagonal-fractions|stacked-fractions)$/],
    ['smoothing', /^(subpixel-)?antialiased$/],
]

/** What elements look like in Tailwind CSS without a class. */
const textOfTag: Record<string, string[]> = {
    B: ['font-bold'], STRONG: ['font-bold'], TH: ['font-bold', 'text-center'], EM: ['italic'], I: ['italic'], CITE: ['italic'],
    CODE: ['font-mono'], KBD: ['font-mono'], SAMP: ['font-mono'], PRE: ['font-mono', 'whitespace-pre'],
    SMALL: ['text-[80%]'], U: ['underline'], INS: ['underline'], S: ['line-through'], DEL: ['line-through'], CAPTION: ['text-center'],
}

const inlineTags =
    /^(A|ABBR|B|BDI|BDO|BR|CITE|CODE|DATA|DEL|DFN|EM|FONT|I|INS|KBD|LABEL|MARK|Q|S|SAMP|SMALL|SPAN|STRONG|SUB|SUP|TIME|U|VAR|WBR)$/
const atomTags = /^(BUTTON|INPUT|SELECT|TEXTAREA|METER|PROGRESS)$/

/** What a class of a text sets. */
export const groupOf = (name: string) => textGroups.find(([, pattern]) => pattern.test(split(name)[1].replace(/!$/, '')))?.[0]

export const isBorderColor = (utility: string) =>
    /^border-([trblxyse]-)?(\[(#|rgb|hsl|okl|color:|var\()|\((?!length:|line-width:)|[a-z]+-\d+|white|black|transparent|current|inherit)/.test(utility)

/** Puts the text classes of an element over those of the elements around it. */
function over(around: string[], own: string[]): string[] {
    const replaced = new Set(own.map(name => split(name)[0] + groupOf(name)))
    const settled = new Set(own.filter(name => !split(name)[0]).map(groupOf))

    if (settled.has('size')) {
        settled.add('leading')
    }

    return [...around.filter(name => !settled.has(groupOf(name)) && !replaced.has(split(name)[0] + groupOf(name))), ...own]
}

export class ClassReader implements Reader {
    /** How many classes have a name that Tailwind CSS does not have, and how many there are. */
    unknown = 0
    total = 0
    /** The classes that are left out because they make no difference. */
    readonly harmless = new Set<string>()

    readonly #looks = new Map<Element, Look & { text: string[]; paint: string[] }>()
    readonly #texts = new Map<Element, string[]>()

    constructor(readonly root: Element) {}

    look(element: Element) {
        let look = this.#looks.get(element)

        if (!look) {
            look = this.#read(element)
            this.#looks.set(element, look)

            // Without a color a border has that of the text.
            const names = look.box.map(name => split(name)[1])

            if (names.some(name => /^border(-[trblxyse])?(-\d|-\[\d|-[[(](length|line-width):|$)/.test(name)) && !names.some(isBorderColor)) {
                const colors = this.text(element).filter(name => groupOf(name) === 'color' && !split(name)[0])
                look.box.push(colors.at(-1)?.replace(/^text-/, 'border-') ?? 'border-black')
            }
        }

        return look
    }

    text(element: Element): string[] {
        let text = this.#texts.get(element)

        if (!text) {
            const parent = element === this.root ? null : element.parentElement
            const around = parent ? this.text(parent).filter(name => groupOf(name) !== 'cut') : ['text-base', 'text-wrap']
            text = over(around, this.look(element).text)
            this.#texts.set(element, text)
        }

        return text
    }

    run(element: Element, around: Element) {
        const classes: string[] = []

        for (let part: Element | null = element; part && part !== around; part = part.parentElement) {
            const look = this.look(part)
            const background = look.box.filter(name => /^bg-/.test(split(name)[1]))
            classes.unshift(...background, ...look.text.filter(name => !/^(wrap|align|cut)$/.test(groupOf(name)!)))
        }

        return over([], classes)
    }

    size(element: Element) {
        const has = (pattern: RegExp) => this.look(element).outer.some(name => pattern.test(split(name)[1]))
        const box = element.getAttribute('viewBox')?.trim().split(/[\s,]+/).map(Number) ?? []
        const classes: string[] = []

        for (const [name, attribute, fallback] of [['w', 'width', box[2]], ['h', 'height', box[3]]] as const) {
            const value = parseFloat(element.getAttribute(attribute) ?? '') || fallback

            if (value && !has(new RegExp(`^(size|${name})-`)) && !(name === 'h' && has(/^aspect-/))) {
                classes.push(length(name, value))
            }
        }

        return classes
    }

    paint(shape: Element) {
        const own = (kind: 'fill' | 'stroke', pattern: RegExp): string[] => {
            for (let part: Element | null = shape; part; part = part.parentElement) {
                const classes = this.look(part).paint.filter(name => pattern.test(split(name)[1]))
                const value = part.getAttribute(kind)

                if (classes.length) {
                    return classes.flatMap(name => (split(name)[1] === `${kind}-current` ? this.#current(shape, kind) : [name]))
                }

                if (value) {
                    return value === 'none' ? [] : value === 'currentColor' ? this.#current(shape, kind) : /^url/.test(value) ? [`${kind}-gray-400`] : [`${kind}-${namedColor(value) ?? 'black'}`]
                }

                if (part.localName === 'svg') {
                    break
                }
            }

            return kind === 'fill' ? ['fill-black'] : []
        }

        const isWidth = /^stroke-(\d+(\.\d+)?|\[[\d.]+.*\]|[[(](length|percentage|number):.*)$/
        const fill = own('fill', /^fill-/).filter(name => !name.endsWith('fill-none'))
        const stroke = own('stroke', /^stroke-(?!\d|\[[\d.]|[[(](length|percentage|number):)/).filter(name => !name.endsWith('stroke-none'))

        if (stroke.length) {
            for (let part: Element | null = shape; part; part = part.localName === 'svg' ? null : part.parentElement) {
                const classes = this.look(part).paint.filter(name => isWidth.test(split(name)[1]))
                const value = parseFloat(part.getAttribute('stroke-width') ?? '')

                if (classes.length || value) {
                    return [...fill, ...stroke, ...(classes.length ? classes : [strokeWidth(value)])]
                }
            }

            stroke.push('stroke-1')
        }

        return [...fill, ...stroke]
    }

    marker(item: Element) {
        const list = item.closest('ul, ol')
        const style = /(?:^|\s)list-(disc|decimal)(?:\s|$)/.exec(`${list?.getAttribute('class')} ${item.getAttribute('class')}`)?.[1]
        return style === 'disc' ? '• ' : style ? `${[...list!.children].filter(child => child.localName === 'li').indexOf(item) + 1}. ` : ''
    }

    /** The color of the text around a shape. */
    #current(shape: Element, kind: string) {
        const colors = this.text(shape).filter(name => groupOf(name) === 'color')
        return colors.length ? colors.map(name => split(name)[0] + split(name)[1].replace(/^text-/, `${kind}-`)) : [`${kind}-current`]
    }

    #read(element: Element) {
        const tag = element.tagName.toUpperCase()
        const look: Look & { text: string[]; paint: string[] } = {
            level: 'block', layout: 'flow', outer: [], box: [], panel: [], text: [], paint: [],
            isPositioned: false, isAbsolute: false, notes: [],
        }
        const shown: [variants: string, value: string][] = []
        const own = classesOf(element)
        const parent = element === this.root ? null : element.parentElement
        // With *: a class is for the children.
        const names = withOpacity([...(parent ? classesOf(parent).filter(name => name.startsWith('*:')).map(name => name.slice(2)) : []), ...own.filter(name => !name.startsWith('*:'))])
        let floats = false
        const isInset = names.some(name => split(name)[1] === 'ring-inset')

        for (const original of names) {
            const [variants, raw] = split(original)
            const important = /^!|!$/.test(raw) ? '!' : ''
            let utility = raw.replace(/^!|!$/g, '')

            for (const [pattern, name] of renamed) {
                utility = utility.replace(pattern, name)
            }

            if (isInset) {
                utility = utility.replace(/^ring(?=-|$)/, 'inset-ring')
            }

            this.total++

            if (/^(before|after|backdrop|marker|file|first-letter|first-line|details-content|selection):|:(before|after|backdrop|marker|file):/.test(variants)) {
                look.notes.push(`${variants.split(':').findLast(name => /^(before|after|backdrop|marker|file|first-|details|selection)/.test(name))}: is not converted, because controls have no such part`)
                continue
            }

            // For the parts that a browser draws.
            if (/::?-(webkit|moz)-/.test(variants)) {
                this.harmless.add(original)
                continue
            }

            const add = (list: string[], name = utility) => list.push(variants + name + important)

            if (displays.test(utility)) {
                shown.push([variants, utility])
            } else if (utility === 'inset-ring-inset') {
                continue
            } else if (utility === 'fixed') {
                look.notes.push('fixed: converted to absolute, so it scrolls along')
                add(look.outer, 'absolute')
            } else if (harmless.test(utility)) {
                if (utility === 'relative') {
                    look.isPositioned = true
                } else {
                    this.harmless.add(original)
                }
            } else if (/^(fill|stroke)-/.test(utility)) {
                add(look.paint)
            } else if (/^float-(left|right|start|end)$/.test(utility)) {
                look.notes.push(`${original}: put in a row, because Avalonia has no floating elements`)
                floats = true

                if (/right|end/.test(utility)) {
                    add(look.outer, 'ml-auto')
                }
            } else if (/^object-/.test(utility)) {
                // There is no picture to fit.
                continue
            } else if (groupOf(utility)) {
                add(look.text)
            } else if (panel.test(utility) && !/^-?justify-self/.test(utility)) {
                add(look.panel)
            } else if (outer.test(utility)) {
                add(look.outer)
            } else if (box.test(utility)) {
                add(look.box)
            } else if (/^\[[\w-]+:.+\]$/.test(utility)) {
                look.notes.push(`${original}: not converted`)
            } else {
                this.unknown++
                look.notes.push(`${original}: not a class of Tailwind CSS`)
            }
        }

        if (parent) {
            look.outer = look.outer.flatMap(name => growing(name, classesOf(parent), names))
        }

        this.#readStyle(element, look, shown)
        look.text = over(textOfTag[tag] ?? [], look.text)

        // Only the header cells that have no alignment around them are centered.
        if (tag === 'TH' && [...ancestors(element, this.root)].some(part => classesOf(part).some(name => groupOf(name) === 'align'))) {
            look.text = look.text.filter(name => name !== 'text-center' || own.includes(name))
        }

        this.#setLayout(look, shown, tag)
        look.isAbsolute = look.outer.includes('absolute')

        if (floats && !look.isAbsolute) {
            look.level = 'atom'
        }

        if (look.outer.includes('sr-only') && !look.outer.some(name => name.endsWith('not-sr-only'))) {
            look.level = 'none'
        }

        look.isPositioned ||= look.outer.some(name => /^(absolute|sticky)!?$/.test(name))
        return look
    }

    #setLayout(look: Look, shown: [string, string][], tag: string) {
        const base = shown.findLast(([variants]) => !variants)?.[1]
        const other = shown.filter(([variants]) => variants)
        const kindOf = (value?: string) => (/flex/.test(value ?? '') ? 'flex' : /grid/.test(value ?? '') ? 'grid' : 'flow')
        const isHidden = look.outer.includes('hidden')
        const kinds = new Set(other.map(([, value]) => kindOf(value)).filter(kind => kind !== 'flow'))

        look.layout = kindOf(base)
        look.level = base ? (base === 'inline' ? 'inline' : /^inline-/.test(base) ? 'atom' : 'block') : inlineTags.test(tag) ? 'inline' : atomTags.test(tag) ? 'atom' : 'block'

        for (const [variants, value] of other) {
            // A panel cannot change its kind, only whether it is shown.
            if (isHidden || look.outer.some(name => split(name)[1] === 'hidden')) {
                look.outer.push(`${variants}block`)
            }

            const kind = kindOf(value)

            if (kind !== 'flow' && look.layout === 'flow') {
                look.layout = kind
                look.level = 'block'

                // Until then the children are below each other.
                if (kind === 'flex' && !isHidden) {
                    look.panel.unshift('flex-col')

                    if (!look.panel.some(name => name.startsWith(`${variants}flex-`))) {
                        look.panel.push(`${variants}flex-row`)
                    }
                }
            } else if (kind !== look.layout && kinds.size) {
                look.notes.push(`${variants}${value}: a panel cannot change its kind`)
            }
        }

        if (look.layout === 'grid' && !look.panel.some(name => /^(grid-(cols|rows|flow)|auto-)/.test(name))) {
            look.panel.unshift('grid-cols-1')
        }

        // A box in the text, such as a badge.
        if (look.level === 'inline' && look.box.some(name => /^-?(p|px|py|border|rounded|ring|inset-ring|shadow)(-|$)/.test(split(name)[1]))) {
            look.level = 'atom'
        }

        if (look.isAbsolute || look.outer.includes('absolute')) {
            look.level = 'block'
        }
    }

    /** Classes for what a style attribute sets. It wins over the classes. */
    #readStyle(element: Element, { notes, ...lists }: Look & { text: string[] }, shown: [string, string][]) {
        const style = (element as HTMLElement).style
        const look = { outer: [] as string[], box: [] as string[], panel: [] as string[], text: [] as string[], notes }

        const add = (name: string, value: string) => {
            const target = styleClasses[name]
            const pixels = /^-?[\d.]+(px|rem)$/.test(value) ? parseFloat(value) * (value.endsWith('rem') ? 16 : 1) : value === '0' ? 0 : undefined

            if (hasVariable.test(value)) {
                const [list, start, type] = variableClasses[name] ?? []
                const read = variable(value, type)

                if (list && read) {
                    look[list].push(`${start}-${read}`)
                } else {
                    look.notes.push(`style "${name}: ${value}": not converted`)
                }
            } else if (name === 'display') {
                value === 'none' ? look.outer.push('hidden') : shown.push(['', value])
            } else if (target && pixels !== undefined) {
                look[target[0]].push(length(target[1], pixels))
            } else if (target && /^[\d.]+%$/.test(value)) {
                look[target[0]].push(value === '100%' ? `${target[1]}-full` : `${target[1]}-[${value}]`)
            } else if (name === 'color' && /^(inherit|unset|revert|revert-layer|currentcolor)$/.test(value)) {
                // The text has the color of the text around it anyway.
                return
            } else if (name === 'color' && namedColor(value)) {
                look.text.push(`text-${namedColor(value)}`)
            } else if (name === 'background-color' && ['initial', 'unset', 'revert', 'revert-layer'].includes(value)) {
                look.box.push('bg-transparent')
            } else if (name === 'background-color' && namedColor(value)) {
                look.box.push(`bg-${namedColor(value)}`)
            } else if (name === 'opacity') {
                look.outer.push(`opacity-${Math.round(Number(value) * 100)}`)
            } else if (name === 'font-weight' && Number(value)) {
                look.text.push(`font-[${value}]`)
            } else if (name === 'font-size' && pixels) {
                look.text.push(`text-[${pixels}px]`)
            } else if (name === 'text-align') {
                look.text.push(`text-${value}`)
            } else if (/^border-(top|bottom)-(left|right)-radius$/.test(name) && pixels) {
                const [, vertical, horizontal] = name.split('-')
                look.box.push(`rounded-${vertical![0]}${horizontal![0]}-[${pixels}px]`)
            } else if (!name.startsWith('--') && !/^(background(?!-color)|animation|transition|-webkit|-moz)/.test(name) && !['initial', 'auto', 'none', 'normal'].includes(value)) {
                look.notes.push(`style "${name}: ${value}": not converted`)
            }
        }

        // With a variable in it, only the short property such as padding has a value, and the ones for each side are empty.
        const lost: string[] = []

        for (const name of style ? [...style] : []) {
            const value = style.getPropertyValue(name)

            if (value) {
                add(name, value)
            } else if (!shortened.some(short => style.getPropertyValue(short) && belongsTo(name, short)) && !/^background-(?!color)/.test(name)) {
                lost.push(`"${name}"`)
            }
        }

        for (const name of shortened) {
            const value = style?.getPropertyValue(name)

            if (value && hasVariable.test(value)) {
                add(name, value)
            }
        }

        if (lost.length) {
            notes.push(`style ${lost.join(', ')}: not converted`)
        }

        // The order of classes does not count, so next to a class for the same thing it takes a ! to win.
        for (const list of ['outer', 'box', 'panel', 'text'] as const) {
            const taken = lists[list].map(kindOfClass)
            lists[list].push(...look[list].map(name => (taken.includes(kindOfClass(name)) ? `${name}!` : name)))
        }
    }
}

const styleClasses: Record<string, ['outer' | 'box' | 'panel', string]> = {
    width: ['outer', 'w'], height: ['outer', 'h'],
    'min-width': ['outer', 'min-w'], 'min-height': ['outer', 'min-h'], 'max-width': ['outer', 'max-w'], 'max-height': ['outer', 'max-h'],
    'margin-top': ['outer', 'mt'], 'margin-right': ['outer', 'mr'], 'margin-bottom': ['outer', 'mb'], 'margin-left': ['outer', 'ml'],
    top: ['outer', 'top'], right: ['outer', 'right'], bottom: ['outer', 'bottom'], left: ['outer', 'left'],
    'padding-top': ['box', 'pt'], 'padding-right': ['box', 'pr'], 'padding-bottom': ['box', 'pb'], 'padding-left': ['box', 'pl'],
    'row-gap': ['panel', 'gap-y'], 'column-gap': ['panel', 'gap-x'],
}

/** What a class sets, without the side: p for pt-4 and px-(--gap). */
function kindOfClass(name: string) {
    const utility = split(name)[1].replace(/^-|!$/g, '')
    const start = /^(min-|max-)?[a-z]+/.exec(utility)?.[0] ?? ''
    return groupOf(utility) ?? (isBorderColor(utility) ? 'border color' : /^[pm][trblxyse]$/.test(start) ? start[0]! : /^(top|right|bottom|left)$/.test(start) ? 'inset' : /^(w|h)$/.test(start) ? 'size' : start)
}

const hasVariable = /\bvar\(/i

/** Properties that take the place of others, which are empty when there is a variable. */
const shortened = ['background', 'border', 'border-color', 'border-radius', 'border-style', 'border-width', 'flex', 'font', 'gap', 'inset', 'margin', 'padding']

const parts: Record<string, RegExp> = {
    border: /^border-(?!.*radius)/, 'border-radius': /^border-.*radius$/, 'border-color': /^border-.*color$/,
    'border-style': /^border-.*style$/, 'border-width': /^border-.*width$/,
    gap: /^(row|column)-gap$/, inset: /^(top|right|bottom|left)$/, font: /^(font|line-height)/,
}

const belongsTo = (name: string, short: string) => parts[short]?.test(name) ?? name.startsWith(`${short}-`)

/** The classes for a variable, with a type where a class can set more than one thing. */
const variableClasses: Record<string, ['outer' | 'box' | 'panel' | 'text', name: string, type?: string]> = {
    ...styleClasses,
    margin: ['outer', 'm'], inset: ['outer', 'inset'], padding: ['box', 'p'], gap: ['panel', 'gap'],
    background: ['box', 'bg'], 'background-color': ['box', 'bg'], color: ['text', 'text'], opacity: ['outer', 'opacity'],
    'font-size': ['text', 'text', 'length:'], 'font-weight': ['text', 'font'],
    'border-color': ['box', 'border'], 'border-radius': ['box', 'rounded'], 'border-top-left-radius': ['box', 'rounded-tl'], 'border-top-right-radius': ['box', 'rounded-tr'],
    'border-bottom-left-radius': ['box', 'rounded-bl'], 'border-bottom-right-radius': ['box', 'rounded-br'],
}

const classesOf = (element: Element) => (element.getAttribute('class') ?? '').split(/\s+/).filter(Boolean)

function* ancestors(element: Element, root: Element) {
    for (let part = element === root ? null : element.parentElement; part; part = part === root ? null : part.parentElement) {
        yield part
    }
}

export const strokeWidth = (value: number) => (Number.isInteger(value) ? `stroke-${value}` : `stroke-[${value}px]`)

/** Before v4 the opacity of a color was a class of its own: bg-black bg-opacity-50. */
function withOpacity(names: string[]) {
    const opacities = new Map<string, string>()

    for (const name of names) {
        const [, variants, kind, value] = /^(.*:)?(bg|text|border|ring|divide)-opacity-(\d+)$/.exec(name) ?? []

        if (kind) {
            opacities.set(`${variants ?? ''}${kind}`, value!)
        }
    }

    return opacities.size
        ? names.flatMap(name => {
            const [variants, utility] = split(name)
            const [, kind, rest] = /^(bg|text|border|ring|divide)-(.+)$/.exec(utility) ?? []
            const opacity = kind && opacities.get(variants + kind)
            return rest?.startsWith('opacity-') ? [] : opacity && /^(black|white|[a-z]+-\d+|\[#.*\])$/.test(rest!) ? [`${name}/${opacity}`] : [name]
        })
        : names
}

/** An item of a column starts from the height of its content, also with flex-1, unless the column has a height. A FlexPanel makes it 0 high. */
function growing(name: string, column: string[], own: string[]) {
    const isFree = column.includes('flex-col') && !column.some(other => /^(h|size)-(?!auto|fit|min|max)/.test(split(other)[1])) && !own.some(other => /^(min-h-0|overflow-(y-)?(auto|scroll|hidden))$/.test(split(other)[1]))

    if (!isFree || !/^flex-1$/.test(name)) {
        return [name]
    }

    return ['flex-auto', ...column.filter(other => split(other)[1] === 'flex-row').map(other => `${split(other)[0]}flex-1`)]
}
