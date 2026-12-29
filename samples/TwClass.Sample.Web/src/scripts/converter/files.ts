import { fileOf, type Parsed } from './index'

interface Named {
    name: string
    text: string
}

export interface Files {
    html: Named[]
    css: Named[]
}

/** Reads the HTML and CSS files that are dropped, also those in folders. */
export async function readDropped(items: DataTransferItemList): Promise<Files> {
    // The list is only there until the first pause.
    const entries = [...items].filter(item => item.kind === 'file').map(item => item.webkitGetAsEntry() ?? item.getAsFile())
    const files = await Promise.all(entries.map(entry => (!entry ? [] : entry instanceof File ? [entry] : filesIn(entry))))
    return readFiles(files.flat())
}

export async function readFiles(files: File[]): Promise<Files> {
    const read = (pattern: RegExp) =>
        Promise.all(files.filter(file => pattern.test(file.name)).map(async file => ({ name: file.name, text: await file.text() })))
    const [html, css] = await Promise.all([read(/\.x?html?$/i), read(/\.css$/i)])
    return { html, css }
}

async function filesIn(entry: FileSystemEntry): Promise<File[]> {
    if (entry.isFile) {
        return /\.(css|x?html?)$/i.test(entry.name) ? [await new Promise<File>((resolve, reject) => (entry as FileSystemFileEntry).file(resolve, reject))] : []
    }

    const reader = (entry as FileSystemDirectoryEntry).createReader()
    const entries: FileSystemEntry[] = []

    // One call gives at most 100 of them.
    for (;;) {
        const next = await new Promise<FileSystemEntry[]>((resolve, reject) => reader.readEntries(resolve, reject))

        if (!next.length) {
            break
        }

        entries.push(...next)
    }

    return (await Promise.all(entries.map(filesIn))).flat()
}

/** Puts the style sheets into one, in the order of the page, and each one only for the media that the page says. */
export function join(css: Named[], links: Parsed['links']): string {
    const place = ({ name }: Named) => {
        const index = links.findIndex(link => link.file === name)
        return index < 0 ? links.length : index
    }
    return css
        .toSorted((a, b) => place(a) - place(b))
        .map(({ name, text }) => {
            const media = links.find(link => link.file === fileOf(name))?.media
            return media && media !== 'all' ? `/* ${name} */\n@media ${media} {\n${text}\n}` : `/* ${name} */\n${text}`
        })
        .join('\n\n')
}
