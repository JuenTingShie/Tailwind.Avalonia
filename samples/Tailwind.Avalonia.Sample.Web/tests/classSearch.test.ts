import { expect, test } from '@playwright/test'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { findPages, findPagesByWords, type SearchIndex } from '../src/scripts/classSearch.ts'

// The same cases as in SampleClassSearchTests.cs, because both searches follow the same rules.

const { classes, words } = JSON.parse(readFileSync(join(import.meta.dirname, '../dist/search.json'), 'utf8')) as SearchIndex

for (const [query, address] of [
    ['p-4', 'spacing/padding'],
    ['P-4', 'spacing/padding'],
    ['px-[12px]', 'spacing/padding'],
    ['-mt-4', 'spacing/margin'],
    ['w-1/2', 'sizing/width'],
    ['text-2xl', 'typography/font-size'],
    ['text-red-500', 'typography/colors'],
    ['border-t-2', 'borders/width'],
    ['items-center', 'layout/items-alignment'],
    ['cursor-nesw-resize', 'interactivity/cursor'],
    ['bg-linear-45', 'backgrounds/gradients'],
    ['text-sm/6', 'typography/font-size'],
    ['hover:bg-sky-700', 'interactivity/pseudo-class-variants'],
]) {
    test(`${query} finds ${address}`, () => {
        const found = findPages(classes, query!)
        expect(Object.keys(classes).find(page => found.has(page))).toBe(address)
    })
}

for (const query of ['nonsense', 'nonsense:p-4', ':']) {
    test(`${query} finds nothing`, () => expect(findPages(classes, query).size).toBe(0))
}

for (const [query, address] of [
    ['Foreground', 'typography/colors'],
    ['text color', 'typography/colors'],
    ['font bold', 'typography/font-weight'],
    ['button', 'interactivity/pseudo-class-variants'],
    ['rounded corners', 'examples/card'],
]) {
    test(`the words ${query} find ${address}`, () => {
        const found = findPagesByWords(words, query!)
        expect([...found]).toContain(address)
        expect(found.size).toBeLessThan(Object.keys(words).length / 2)
    })
}

for (const query of ['nonsense', 'button nonsense', ':']) {
    test(`the words ${query} find nothing`, () => expect(findPagesByWords(words, query).size).toBe(0))
}
