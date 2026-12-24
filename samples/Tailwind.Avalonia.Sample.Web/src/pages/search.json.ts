import { pages } from '../data/pages'

/** The classes of every page, which the search loads when it is first used. */
export const GET = () => Response.json(Object.fromEntries(pages.map(({ address, classes }) => [address, classes])))
