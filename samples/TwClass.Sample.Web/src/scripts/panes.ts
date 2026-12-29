// The two parts of a page made with Panes.astro. The reader chooses the side of the second part, and moves the line between
// them with the mouse, a finger or the arrow keys.

/** How much of the space each part keeps, in percent. */
const LEAST = 15
const STEP = 2

/** Where the second part is on the right without a choice, and not below. Same limit as --breakpoint-wide. */
const wide = matchMedia('(width >= 60rem)')

/**
 * Lets the reader arrange the parts. The style of the page has the share of the first part, for parts that are next to each
 * other (wide) and for parts that are below each other (narrow). The page sets both and the side from localStorage before the
 * first paint.
 */
export function startPanes(page: HTMLElement, signal: AbortSignal) {
    const sides = page.querySelector('#side')!
    const divider = page.querySelector<HTMLElement>('#split')!
    const parts = divider.parentElement!
    const side = () => sides.querySelector<HTMLInputElement>(':checked')!.value
    const isBeside = () => ['left', 'right'].includes(side())
    /** Whether the second part comes first on the screen. */
    const isReversed = () => ['above', 'left'].includes(side())
    const name = () => (isBeside() ? 'wide' : 'narrow')
    const share = () => Number(page.style.getPropertyValue(`--${name()}`)) || 50

    function describe() {
        divider.setAttribute('aria-orientation', isBeside() ? 'vertical' : 'horizontal')
        divider.setAttribute('aria-valuenow', String(Math.round(share())))
    }

    function move(value: number) {
        const next = Math.min(Math.max(value, LEAST), 100 - LEAST)
        page.style.setProperty(`--${name()}`, String(next))
        localStorage.setItem(`${page.id}-split-${name()}`, String(next))
        describe()
    }

    divider.setAttribute('aria-controls', parts.firstElementChild!.id)
    divider.setAttribute('aria-valuemin', String(LEAST))
    divider.setAttribute('aria-valuemax', String(100 - LEAST))
    describe()

    sides.addEventListener('change', () => {
        localStorage.setItem(`${page.id}-side`, side())
        describe()
    })
    wide.addEventListener('change', () => {
        if (!localStorage.getItem(`${page.id}-side`)) {
            sides.querySelector<HTMLInputElement>(`[value="${wide.matches ? 'right' : 'below'}"]`)!.checked = true
            describe()
        }
    }, { signal })

    divider.addEventListener('pointerdown', event => {
        if (event.button === 0) {
            // Also gets the moves over the frames of the page.
            divider.setPointerCapture(event.pointerId)
        }
    })
    divider.addEventListener('pointermove', event => {
        if (divider.hasPointerCapture(event.pointerId)) {
            const box = parts.getBoundingClientRect()
            const place = isBeside() ? (event.clientX - box.left) / box.width : (event.clientY - box.top) / box.height
            move((isReversed() ? 1 - place : place) * 100)
        }
    })
    divider.addEventListener('dblclick', () => move(50))
    divider.addEventListener('keydown', event => {
        const step = { ArrowLeft: -STEP, ArrowUp: -STEP, ArrowRight: STEP, ArrowDown: STEP }[event.key]

        if (step) {
            event.preventDefault()
            move(share() + (isReversed() ? -step : step))
        }
    })
}
