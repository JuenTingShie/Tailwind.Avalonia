import defaults from 'tailwindcss/theme.css?raw'
import type { Node, Note } from './write'

// Finds the theme variables that the classes of the result read, and that an app has to set by itself.

/** The variables of Tailwind's default theme, which TwClass has too. */
const known = new Set(defaults.match(/--[\w-]+(?=:)/g))

/** Names that Tailwind has classes for, but that Tw.Theme does not take yet. ThemeNamespace.cs has the same list. */
const unsupported =
    /^--(text-(color|decoration-color|decoration-thickness|indent|underline-offset)|shadow|inset-shadow|drop-shadow|text-shadow|animate|default(?!-transition-(duration|timing-function)$))-/

/** The variables that a class reads, without functions such as --spacing(4). */
const variablesIn = (name: string) => name.match(/--[^\s()[\],:;/]+(?=[),])/g) ?? []

const classesOf = (item: Node): string[] => [...item.classes, ...item.children.flatMap(classesOf)]

/** The variables of the result that Tailwind's default theme does not have. */
export const missingVariables = (root: Node) => [...new Set(classesOf(root).flatMap(variablesIn))].filter(name => !known.has(name))

export const reads = (name: string, variables: string[]) => variablesIn(name).some(variable => variables.includes(variable))

/** Tells what to do with the variables. */
export function notesFor(variables: string[]): Note[] {
    const own = variables.filter(name => !unsupported.test(name))
    const others = variables.filter(name => unsupported.test(name))
    return [
        ...(own.length ? [`Add these variables to Tw.Theme, with their values from the page: ${own.join(' ')}`] : []),
        ...(others.length ? [`Tw.Theme cannot set these variables yet: ${others.join(' ')}. Give them another name, such as --my-shadow`] : []),
    ].map(text => ({ line: 0, text, count: 1 }))
}
