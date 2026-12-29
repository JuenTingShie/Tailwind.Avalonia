// Builds what the site takes from .NET: the app that draws the examples, the one that shows the code of the playground, and
// the text and code of the pages.

import { execFileSync } from 'node:child_process'
import { cpSync, rmSync } from 'node:fs'
import { join } from 'node:path'

const site = join(import.meta.dirname, '..')
const repository = join(site, '../..')
const dotnet = (...args: string[]) => execFileSync('dotnet', args, { cwd: repository, stdio: 'inherit' })

for (const [name, output] of [['Browser', ''], ['Playground', '_playground']] as const) {
    const project = join(repository, `samples/TwClass.Sample.${name}`)
    // Without the compressed files, because GitHub Pages compresses files itself.
    dotnet('publish', project, '-c', 'Release', '-p:CompressionEnabled=false')

    for (const folder of ['_content', '_framework']) {
        const target = join(site, 'public', output, folder)
        rmSync(target, { recursive: true, force: true })
        cpSync(join(project, 'bin/Release/net10.0-browser/publish/wwwroot', folder), target, {
            recursive: true,
            filter: path => !/\.(br|gz|map)$/.test(path),
        })
    }
}

dotnet('run', '--project', 'tools/TwClass.SampleExport', '-c', 'Release', '--', join(site, 'src/data/pages.json'))
