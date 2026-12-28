// Marks the section in "On this page" that the reader is in.

let headings: { link: HTMLAnchorElement; target: HTMLElement }[] = []
let waiting = false

export function followContents() {
    headings = [...document.querySelectorAll<HTMLAnchorElement>('.contents-list a')].flatMap(link => {
        const target = document.getElementById(link.hash.slice(1))
        return target ? [{ link, target }] : []
    })
    mark()
}

addEventListener('scroll', () => {
    if (!waiting) {
        waiting = true
        requestAnimationFrame(() => {
            waiting = false
            mark()
        })
    }
}, { passive: true })

function mark() {
    const open = headings.findLast(({ target }) => target.getBoundingClientRect().top < innerHeight / 4) ?? headings[0]

    for (const { link } of headings) {
        if (link === open?.link) {
            link.setAttribute('aria-current', 'location')
        } else {
            link.removeAttribute('aria-current')
        }
    }
}
