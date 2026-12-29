import json from './pages.json'

// The shape of pages.json, which tools/TwClass.SampleExport writes.

export interface Token {
    kind: 'Text' | 'Punctuation' | 'Element' | 'Attribute' | 'Value' | 'MarkupExtension' | 'UtilityClass'
    text: string
}

export interface Example {
    number: number
    usesWindow: boolean
    wideHeight: number
    compactHeight: number
    codeLabel: string | null
    snippets: Token[][]
}

export interface Block {
    title: string | null
    text: string[]
    example: Example | null
}

export interface Page {
    address: string
    section: string
    title: string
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

/** Every page in navigation order. */
export const pages = json as Page[]

const base = import.meta.env.BASE_URL.replace(/\/$/, '')

export const homeUrl = `${base}/`

export const playgroundUrl = `${base}/playground/`

export const converterUrl = `${base}/html-to-axaml/`

export const urlOf = (page: Page) => `${base}/${page.address}/`
