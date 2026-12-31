import json from './pages.json'

// The shape of pages.json, which tools/TwClass.SampleExport writes.

export interface Token {
    kind: 'Text' | 'Punctuation' | 'Element' | 'Attribute' | 'Value' | 'MarkupExtension' | 'UtilityClass'
    text: string
}

export interface Example {
    /** The number of the example on its page, or -1 when it is only code. */
    number: number
    usesWindow: boolean
    wideHeight: number
    compactHeight: number
    codeLabel: string | null
    snippets: Token[][]
}

export interface Table {
    nameHeading: string | null
    textHeading: string | null
    rows: { title: string; text: string }[]
}

export interface Block {
    title: string | null
    text: string[]
    example: Example | null
    table: Table | null
}

export interface Page {
    address: string
    section: string
    /** Title on its own, such as "filter: blur()". */
    title: string
    /** Name in the sidebar, such as "blur" below "filter". */
    name: string
    isNested: boolean
    intro: string | null
    supportedTitle: string
    supported: string | null
    collapsedRowCount: number
    utilities: { className: string; axamlStyle: string }[]
    classes: string[]
    words: { reference: string[]; text: string[] }
    gapsTitle: string
    gapsBody: string | null
    gaps: { title: string | null; text: string }[]
    sections: { heading: string | null; summary: string | null; blocks: Block[] }[]
}

/** Whether Avalonia draws the example. */
export const isLive = (example: Example) => example.number >= 0

/** Whether none of the classes of the page work. The pages about core concepts only explain how something is done here. */
export const isUnsupported = ({ section, utilities, gaps, sections }: Page) =>
    section !== 'Core concepts' && utilities.length === 0 && gaps.length > 0 && !sections.some(({ blocks }) => blocks.some(({ example }) => example && isLive(example)))

/** Every page in navigation order. */
export const pages = json as Page[]

const base = import.meta.env.BASE_URL.replace(/\/$/, '')

export const homeUrl = `${base}/`

export const playgroundUrl = `${base}/playground/`

export const converterUrl = `${base}/html-to-axaml/`

/** The page that is the home page of the site, with the text of the README. */
export const homeAddress = 'getting-started/installation'

export const urlOf = (page: Page) => (page.address === homeAddress ? homeUrl : `${base}/${page.address}/`)
