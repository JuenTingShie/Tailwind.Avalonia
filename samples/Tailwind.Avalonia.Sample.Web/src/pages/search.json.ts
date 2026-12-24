import { pages } from '../data/pages'
import type { SearchIndex } from '../scripts/classSearch'

/** The classes and words of every page, which the search loads when it is first used. */
export const GET = () =>
    Response.json({
        classes: Object.fromEntries(pages.map(({ address, classes }) => [address, classes])),
        words: Object.fromEntries(pages.map(({ address, words }) => [address, words])),
    } satisfies SearchIndex)
