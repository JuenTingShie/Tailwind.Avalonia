import { pages } from './pages'

const classes = new Set(pages.flatMap(page => page.classes))
// p- of p-<number> and p-4. Names such as "right-to-left" only count with a value behind the dash.
const prefixes = new Set([...classes].flatMap(name => (/[<[]/.test(name) ? [name.replace(/[<[(].*$/, '')] : name.match(/^.+-(?=\d)/) ?? [])))
// "dark" of dark:<utility>.
const variants = new Set([...classes].flatMap(name => /^([^<]+):<utility>$/.exec(name)?.[1] ?? []))
const breakpoint = /^@?(?:max-)?(?:[23]?xs|sm|md|lg|xl|2xl)$/

const themeVariable = /^--(?:[a-z][\w-]*\*?(?:\(\d*\))?|\*)$/

/** Splits a text into class names and theme variables, which are shown as code, and the words around them. */
export function proseParts(text: string) {
    return text
        .split(/((?<![\w-])--(?:[a-z][\w-]*\*?(?:\(\d*\))?|\*)|(?:[a-z@*-][^\s,;"]*(?:<[^>]+>|\[[^\]]*\]|\([^\s()]*--[^\s()]*\))[^\s,;"]*)|(?:-?[a-z@*][\w/:.*%@-]*))/)
        .flatMap(part => {
            if (isVariant(part) || themeVariable.test(part)) {
                return [{ text: part, isCode: true }]
            }

            const [, word = part, end = ''] = /^(.*?\(.*?\)|.*?)([.:)]*)$/s.exec(part) ?? []
            return [
                { text: isClass(word) ? word : part, isCode: isClass(word) },
                { text: isClass(word) ? end : '', isCode: false },
            ]
        })
        .filter(({ text }) => text !== '')
}

function isClass(word: string) {
    const name = word.replace(/^(?:[^\s:[\]()]+(?:\[[^\]]*\])?:)+(?=.)/, '').replace(/^-(?=[a-z])/, '').replace(/(?<=-.*)\/[a-z][\w-]*$/, '')
    const start = /^(.+-)(?=[\d*<[(])/.exec(name)?.[1]
    // Plain words such as "flex" or "hidden" also belong to normal sentences.
    return (start !== undefined && prefixes.has(start)) || (name.includes('-') && classes.has(name))
}

function isVariant(word: string) {
    return word.endsWith(':') && word.slice(0, -1).split(':').every(name => variants.has(name) || breakpoint.test(name))
}
