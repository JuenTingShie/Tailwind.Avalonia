import { expect, test as base, type Page } from '@playwright/test'
import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import type { SearchIndex } from '../src/scripts/classSearch'

const { classes } = JSON.parse(readFileSync(join(import.meta.dirname, '../dist/search.json'), 'utf8')) as SearchIndex

/** The addresses of all pages. */
export const addresses = Object.keys(classes)

/** The trace of Playwright tries to run a script in every frame, also in the one of the converter that allows none. */
const tracing = /^Blocked script execution in 'about:(blank|srcdoc)'/

/** A test that also fails when a script on the page fails. */
export const test = base.extend<{ noErrors: void }>({
    noErrors: [async ({ page }, use) => {
        const errors: string[] = []
        page.on('pageerror', error => errors.push(error.message))
        page.on('console', message => message.type() === 'error' && !tracing.test(message.text()) && errors.push(message.text()))
        await use()
        expect(errors).toEqual([])
    }, { auto: true }],
})

/** Scrolls to an example and waits until Avalonia has drawn it. */
export async function showExample(page: Page, number = 0) {
    const stage = page.locator('.stage').nth(number)
    // More than once, because the browser can restore the scroll position of a page at any moment.
    await expect(async () => {
        await stage.evaluate(element => element.scrollIntoView({ block: 'center', behavior: 'instant' }))
        await expect(stage.locator('.view-ready')).toBeVisible({ timeout: 2_000 })
    }).toPass({ timeout: 60_000 })
    return stage
}

/** The color of one point of an element, as red, green and blue. */
export async function colorAt(page: Page, x: number, y: number) {
    const image = (await page.screenshot({ clip: { x, y, width: 1, height: 1 } })).toString('base64')
    return page.evaluate(async source => {
        const bitmap = await createImageBitmap(await (await fetch(`data:image/png;base64,${source}`)).blob())
        const context = new OffscreenCanvas(1, 1).getContext('2d')!
        context.drawImage(bitmap, 0, 0)
        return [...context.getImageData(0, 0, 1, 1).data.slice(0, 3)]
    }, image)
}

export const scrollTop = (page: Page) => page.evaluate(() => Math.round(scrollY))

/** The button that puts the preview of the playground on a side of the code. */
export const side = (page: Page, name: string) => page.locator(`#side [value="${name}"]`)

/** The side of the code where the preview of the playground is. Both fill the page together. */
export async function sideOf(page: Page) {
    const code = (await page.locator('main section').boundingBox())!
    const preview = (await page.locator('iframe').boundingBox())!
    const near = (a: number, b: number) => Math.abs(a - b) < 0.1
    const sides = {
        above: near(preview.y + preview.height, code.y),
        below: near(code.y + code.height, preview.y),
        left: near(preview.x + preview.width, code.x),
        right: near(code.x + code.width, preview.x),
    }
    return Object.entries(sides).filter(([, isThere]) => isThere).map(([name]) => name).join()
}
