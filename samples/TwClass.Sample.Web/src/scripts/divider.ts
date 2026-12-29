// The line between two parts of a page. It can be moved with the mouse, a finger or the arrow keys.

/** How much of the space each part keeps, in percent. */
const LEAST = 15
const STEP = 2

/**
 * Lets the reader move the line. The style of its parent has the share of the first part, for parts that are next to each
 * other and for parts that are below each other. The page sets both from localStorage before the first paint.
 */
export function startDivider(divider: HTMLElement, isSideBySide: MediaQueryList, signal: AbortSignal) {
    const parent = divider.parentElement!
    const name = () => (isSideBySide.matches ? 'wide' : 'narrow')
    const share = () => Number(parent.style.getPropertyValue(`--${name()}`)) || 50

    function describe() {
        divider.setAttribute('aria-orientation', isSideBySide.matches ? 'vertical' : 'horizontal')
        divider.setAttribute('aria-valuenow', String(Math.round(share())))
    }

    function move(value: number) {
        const next = Math.min(Math.max(value, LEAST), 100 - LEAST)
        parent.style.setProperty(`--${name()}`, String(next))
        localStorage.setItem(`${divider.id}-${name()}`, String(next))
        describe()
    }

    divider.setAttribute('aria-valuemin', String(LEAST))
    divider.setAttribute('aria-valuemax', String(100 - LEAST))
    describe()
    isSideBySide.addEventListener('change', describe, { signal })

    divider.addEventListener('pointerdown', event => {
        if (event.button === 0) {
            // Also gets the moves over the frames of the page.
            divider.setPointerCapture(event.pointerId)
        }
    })
    divider.addEventListener('pointermove', event => {
        if (divider.hasPointerCapture(event.pointerId)) {
            const box = parent.getBoundingClientRect()
            move(isSideBySide.matches ? ((event.clientX - box.left) / box.width) * 100 : ((event.clientY - box.top) / box.height) * 100)
        }
    })
    divider.addEventListener('dblclick', () => move(50))
    divider.addEventListener('keydown', event => {
        const step = { ArrowLeft: -STEP, ArrowUp: -STEP, ArrowRight: STEP, ArrowDown: STEP }[event.key]

        if (step) {
            event.preventDefault()
            move(share() + step)
        }
    })
}
