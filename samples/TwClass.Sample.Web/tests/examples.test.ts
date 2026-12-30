import { expect } from '@playwright/test'
import { groups } from './groups'
import { addresses, showExample, test } from './site'

// The first page of the site has a layout of its own and is in desktop.test.ts.
const pages = addresses.filter(address => address !== 'getting-started/installation')

const sectionOf = (address: string) => address.split('/')[0]

const sections = new Set(pages.map(sectionOf))
const grouped = new Set(Object.values(groups).flat())
const wrong = [...sections.symmetricDifference(grouped)]

// Otherwise the examples of a new section would never be tested.
if (wrong.length > 0) {
    throw new Error(`The sections of the site and of tests/groups.ts differ: ${wrong.join(', ')}`)
}

for (const [group, names] of Object.entries(groups)) {
    for (const section of names) {
        test(`${section} shows every example and fits the window`, { tag: `@${group}` }, async ({ page }) => {
            const list = pages.filter(address => sectionOf(address) === section)
            await page.goto(`/${list[0]}/`)

            // Opens the pages in one browser tab, as a reader would.
            for (const address of list) {
                await page.locator(`#sidebar [data-address="${address}"]`).evaluate(link => (link as HTMLElement).click())
                await expect(page.locator('main')).toHaveAttribute('data-address', address)

                for (let number = 0; number < await page.locator('.stage').count(); number++) {
                    await showExample(page, number)
                }

                const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
                expect(overflow, `${address} is wider than the window`).toBeLessThanOrEqual(0)
            }

            // Some sections have no examples, so .NET may not be needed at all.
            const runtimes = await page.evaluate(() => performance.getEntriesByType('resource').filter(entry => entry.name.includes('/dotnet.js')).length)
            expect(runtimes, '.NET should keep running between pages').toBeLessThanOrEqual(1)
        })
    }
}
