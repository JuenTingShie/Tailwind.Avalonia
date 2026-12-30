/** How an element of the page looks, as classes that TwClass has. They are sorted by the control that gets them. */
export interface Look {
    /** Whether the element is part of a line of text, a box in such a line, or a block of its own. */
    level: 'none' | 'inline' | 'atom' | 'block'
    /** How the element lays out its children. */
    layout: 'flow' | 'flex' | 'grid'
    /** Size, margin, position and other classes for the outermost control of the element. */
    outer: string[]
    /** Background, border, padding and other classes that need a Border. */
    box: string[]
    /** Gap, alignment and other classes for the panel around the children. */
    panel: string[]
    /** Whether absolute elements inside count from this element. */
    isPositioned: boolean
    isAbsolute: boolean
    /** What cannot be converted. */
    notes: string[]
}

/** Reads the look of elements, from their classes or from the styles that the browser worked out. */
export interface Reader {
    look(element: Element): Look
    /** All classes for a TextBlock with the text of the element. */
    text(element: Element): string[]
    /** The classes for a Run in the TextBlock of an element around it. */
    run(element: Element, around: Element): string[]
    /** The size of an element that is drawn by the page itself, such as a picture. */
    size(element: Element): string[]
    /** The fill and stroke of a shape. */
    paint(shape: Element): string[]
    /** The bullet or number of a list item. */
    marker(item: Element): string
}

/** The part of a class before and after its variants. */
export function split(name: string): [variants: string, utility: string] {
    let depth = 0
    let end = 0

    for (let index = 0; index < name.length; index++) {
        if ('[('.includes(name[index]!)) {
            depth++
        } else if ('])'.includes(name[index]!)) {
            depth--
        } else if (name[index] === ':' && depth === 0) {
            end = index + 1
        }
    }

    return [name.slice(0, end), name.slice(end)]
}

const round = (value: number) => Number(value.toFixed(2))

/** A class with a length in pixels: a step of the spacing scale where there is one. */
export function length(name: string, pixels: number): string {
    const value = round(pixels)

    if (value < 0) {
        return `-${length(name, -value)}`
    }

    return Number.isInteger(value / 2) || value === 1 ? `${name}-${value === 1 ? 'px' : value / 4}` : `${name}-[${value}px]`
}

/** The part of a class for a CSS color, or nothing for a transparent one. */
export function color(value: string): string | undefined {
    const context = new OffscreenCanvas(1, 1).getContext('2d', { willReadFrequently: true })!
    context.fillStyle = value
    context.fillRect(0, 0, 1, 1)
    const [red, green, blue, alpha] = context.getImageData(0, 0, 1, 1).data

    if (!alpha) {
        return undefined
    }

    const hex = `#${[red!, green!, blue!].map(part => part.toString(16).padStart(2, '0')).join('')}`
    const name = hex === '#ffffff' ? 'white' : hex === '#000000' ? 'black' : `[${hex}]`
    return alpha < 255 ? `${name}/${Math.round((alpha / 255) * 100)}` : name
}

/** The part of a class for a variable: (--ink) for var(--ink). TwClass has no value to fall back on and no calculations. */
export function variable(value: string, type = ''): string | undefined {
    const name = /^var\(\s*(--[^\s,()]+)\s*\)$/i.exec(value.trim())?.[1]
    return name && `(${type}${name})`
}

/** The part of a class for a color that the page names itself, or nothing for one that cannot be read, such as var(--ink, red). */
export function namedColor(value: string): string | undefined {
    if (value === 'currentcolor') {
        return 'current'
    }

    const context = new OffscreenCanvas(1, 1).getContext('2d')!
    // The canvas keeps the color from before when it cannot read the new one.
    const [first, second] = ['black', 'white'].map(before => {
        context.fillStyle = before
        context.fillStyle = value
        return context.fillStyle
    })

    return variable(value) ?? (first === second ? color(value) ?? 'transparent' : undefined)
}

/** Classes for the four sides of a margin or padding: top, right, bottom, left. */
export function sides(name: string, [top, right, bottom, left]: [number, number, number, number]): string[] {
    const classes: string[] = []
    const add = (side: string, value: number) => value && classes.push(length(name + side, value))

    if (top === right && top === bottom && top === left) {
        add('', top)
        return classes
    }

    if (top === bottom) {
        add('y', top)
    } else {
        add('t', top)
        add('b', bottom)
    }

    if (left === right) {
        add('x', left)
    } else {
        add('l', left)
        add('r', right)
    }

    return classes
}
