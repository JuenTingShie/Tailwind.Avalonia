import { expect } from '@playwright/test'
import { addresses, showExample, test } from './site'

// The first page of the site has a layout of its own and is in desktop.test.ts.
const pages = addresses.filter(address => address !== 'getting-started/installation')

// All pages in one browser tab, as a reader would open them. Split up, so that two workers can share them.
const parts = 4

for (let part = 0; part < parts; part++) {
    test(`shows every example, pages ${part + 1} of ${parts}`, async ({ page }) => {
        await page.goto(`/${pages[part]}/`)

        for (const address of pages.filter((_, index) => index % parts === part)) {
            await page.locator(`#sidebar [data-address="${address}"]`).evaluate(link => (link as HTMLElement).click())
            await expect(page.locator('main')).toHaveAttribute('data-address', address)

            for (let number = 0; number < await page.locator('.stage').count(); number++) {
                await showExample(page, number)
            }

            const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
            expect(overflow, `${address} is wider than the window`).toBeLessThanOrEqual(0)
        }

        const runtimes = await page.evaluate(() => performance.getEntriesByType('resource').filter(entry => entry.name.includes('/dotnet.js')).length)
        expect(runtimes, '.NET should keep running between pages').toBe(1)
    })
}
