// Finds the pages that list a class or talk about something, with the same rules as SampleClassIndex in the desktop sample.

export type ClassesByPage = Record<string, string[]>

/** The words of the title and the table of a page, and those of its other text. */
export type WordsByPage = Record<string, { reference: string[]; text: string[] }>

/** What search.json holds. */
export interface SearchIndex {
    classes: ClassesByPage
    words: WordsByPage
}

/** The addresses of the pages whose utility tables fit the text. */
export function findPages(classesByPage: ClassesByPage, query: string): Set<string> {
    const text = query.toLowerCase()
    const listed = best(classesByPage, className => (className.toLowerCase().startsWith(text) ? 1 : 0))
    return listed.size > 0 ? listed : best(classesByPage, className => match(className, text))
}

/** The addresses of the pages with all the words of the text, or with words that start like them. */
export function findPagesByWords(wordsByPage: WordsByPage, query: string): Set<string> {
    const words = query.toLowerCase().match(/[a-z0-9]+/g) ?? []
    const pagesWith = (wordsOf: (page: WordsByPage[string]) => string[]) =>
        new Set(
            Object.entries(wordsByPage)
                .filter(([, page]) => words.length > 0 && words.every(word => wordsOf(page).some(known => known.startsWith(word))))
                .map(([address]) => address),
        )
    const pages = pagesWith(({ reference }) => reference)
    return pages.size > 0 ? pages : pagesWith(({ reference, text }) => [...reference, ...text])
}

// Keeps the best matches only: border-t-2 fits border-t-<number> better than border-<color>.
function best(classesByPage: ClassesByPage, score: (className: string) => number) {
    const scores = Object.entries(classesByPage).map(([address, classes]) => [address, Math.max(0, ...classes.map(score))] as const)
    const highest = Math.max(...scores.map(([, value]) => value))
    return new Set(highest === 0 ? [] : scores.filter(([, value]) => value === highest).map(([address]) => address))
}

/** How many characters around the placeholders of a listed class such as p-<number> match, or 0 when the text does not fit. */
function match(className: string, text: string) {
    const parts = /^([^<]*)<([^>]*)>(?:(.*)<[^>]*>)?(.*)$/.exec(className)

    if (!parts) {
        return 0
    }

    const [, start = '', placeholder = '', middle = '', end = ''] = parts

    if (
        text.length <= start.length + end.length ||
        !text.startsWith(start.toLowerCase()) ||
        !text.endsWith(end.toLowerCase()) ||
        !text.slice(start.length).includes(middle)
    ) {
        return 0
    }

    return fits(placeholder, text.charAt(start.length)) ? start.length + end.length : 0
}

function fits(placeholder: string, value: string) {
    switch (placeholder) {
        case 'color':
        case 'name':
        case 'side':
        case 'mode':
            return /[a-z]/.test(value)
        case 'number':
        case 'n':
        case '0-100':
        case 'deg':
        case 'ms':
        case 'px':
        case 'fraction':
            return /[\d.]/.test(value)
        default:
            return true
    }
}
