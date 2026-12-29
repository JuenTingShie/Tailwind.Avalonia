import { expect, type Page } from '@playwright/test'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { addresses, showExample, test } from './site'

// The first page of the site has a layout of its own and is in desktop.test.ts.
const pages = addresses.filter(address => address !== 'getting-started/installation')

const hasExamples = (address: string) =>
    readFileSync(join(import.meta.dirname, '../dist', address, 'index.html'), 'utf8').includes('class="stage')

const sectionOf = (address: string) => address.split('/')[0]

/** The first page with examples of each section. */
const samples = pages.filter(hasExamples).filter((address, index, all) => all.findIndex(other => sectionOf(other) === sectionOf(address)) === index)

/** Opens pages in one browser tab, as a reader would. */
async function openEach(page: Page, list: string[], check: (address: string) => Promise<void>) {
    await page.goto(`/${list[0]}/`)

    for (const address of list) {
        await page.locator(`#sidebar [data-address="${address}"]`).evaluate(link => (link as HTMLElement).click())
        await expect(page.locator('main')).toHaveAttribute('data-address', address)
        await check(address)
    }
}

async function showExamples(page: Page, list: string[]) {
    await openEach(page, list, async () => {
        for (let number = 0; number < await page.locator('.stage').count(); number++) {
            await showExample(page, number)
        }
    })

    const runtimes = await page.evaluate(() => performance.getEntriesByType('resource').filter(entry => entry.name.includes('/dotnet.js')).length)
    expect(runtimes, '.NET should keep running between pages').toBe(1)
}

test('no page is wider than the window', async ({ page }) => {
    // The page keeps the space of each example free, so .NET is not needed. It never gets an answer, because a failed
    // request would count as an error of the page.
    await page.route('**/_framework/**', () => {})

    await openEach(page, pages, async address => {
        const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
        expect(overflow, `${address} is wider than the window`).toBeLessThanOrEqual(0)
    })
})

test('shows the examples of one page of each section', async ({ page }) => {
    expect(samples.length).toBeGreaterThan(10)
    await showExamples(page, samples)
})

// Drawing every example takes minutes without a graphics card, so this only runs when it is asked for.
if (process.env['EVERY_EXAMPLE']) {
    // Split up, so that two workers can share the pages and each part stays far below the time limit of a test.
    const parts = 8

    for (let part = 0; part < parts; part++) {
        test(`shows every example, pages ${part + 1} of ${parts}`, async ({ page }) => {
            await showExamples(page, pages.filter((_, index) => index % parts === part))
        })
    }
}
