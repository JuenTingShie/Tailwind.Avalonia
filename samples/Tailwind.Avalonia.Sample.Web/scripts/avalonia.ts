// Builds what the site takes from .NET: the app that draws the examples, and the text and code of the pages.

import { execFileSync } from 'node:child_process'
import { cpSync, rmSync } from 'node:fs'
import { join } from 'node:path'

const site = join(import.meta.dirname, '..')
const repository = join(site, '../..')
const browser = join(repository, 'samples/Tailwind.Avalonia.Sample.Browser')
const dotnet = (...args: string[]) => execFileSync('dotnet', args, { cwd: repository, stdio: 'inherit' })

dotnet('publish', browser, '-c', 'Release')

for (const folder of ['_content', '_framework']) {
    const target = join(site, 'public', folder)
    rmSync(target, { recursive: true, force: true })
    // GitHub Pages compresses files itself.
    cpSync(join(browser, 'bin/Release/net10.0-browser/publish/wwwroot', folder), target, {
        recursive: true,
        filter: path => !/\.(br|gz|map)$/.test(path),
    })
}

dotnet('run', '--project', 'tools/Tailwind.Avalonia.SampleExport', '-c', 'Release', '--', join(site, 'src/data/pages.json'))
