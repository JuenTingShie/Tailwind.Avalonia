import { expect, test as base, type Locator, type Page } from '@playwright/test'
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

/**
 * Waits until the preview of the playground has answered the code as it is now, so after opening the page and after each
 * change. Until then the page can draw the code again at any moment.
 */
export async function previewDone(page: Page) {
    // Starting .NET can take long on a busy computer.
    await expect(page.locator('#playground')).toHaveAttribute('data-state', 'done', { timeout: 60_000 })
}

export async function openPlayground(page: Page) {
    await page.goto('/playground/')
    await previewDone(page)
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

/**
 * Clicks a button that copies, and waits until it has said so and has its own name again. The browser keeps every name in
 * between, because a busy page can show one and take it away before the test looks.
 */
export async function clickCopy(button: Locator) {
    const element = (await button.elementHandle())!
    const names = await element.evaluateHandle(target => {
        const seen: (string | null)[] = []
        new MutationObserver(() => seen.push(target.textContent)).observe(target, { childList: true })
        return seen
    })
    await button.click()
    await expect.poll(() => names.jsonValue()).toEqual(['Copied', 'Copy'])
}

export const scrollTop = (page: Page) => page.evaluate(() => Math.round(scrollY))

/**
 * Changes the width of the window and waits until the page has followed. The styles change at once, but the browser only tells
 * the scripts about it when it draws the next frame.
 */
export async function setWidth(page: Page, width: number) {
    await page.setViewportSize({ width, height: 900 })
    await page.evaluate(() => new Promise(requestAnimationFrame))
}

/** The two parts of the playground or the converter, and the line between them. */
async function parts(page: Page) {
    const box = async (selector: string) => (await page.locator(selector).boundingBox())!
    return { first: await box('div:has(> #split) > :first-child'), line: await box('#split'), second: await box('div:has(> #split) > :last-child') }
}

/** The button that puts the second part, such as the preview of the playground, on a side of the first one. */
export const side = (page: Page, name: string) => page.locator(`#side [value="${name}"]`)

/** The side of the first part where the second one is. Both fill the page together with the line between them. */
export async function sideOf(page: Page) {
    const { first, line, second } = await parts(page)
    const near = (a: number, b: number) => Math.abs(a - b) < 0.1
    const sides = {
        above: near(second.y + second.height, line.y) && near(line.y + line.height, first.y),
        below: near(first.y + first.height, line.y) && near(line.y + line.height, second.y),
        left: near(second.x + second.width, line.x) && near(line.x + line.width, first.x),
        right: near(first.x + first.width, line.x) && near(line.x + line.width, second.x),
    }
    return Object.entries(sides).filter(([, isThere]) => isThere).map(([name]) => name).join()
}

/** How much of the space the first part has, from 0 to 1. */
export async function share(page: Page) {
    const { first, second } = await parts(page)
    return ['left', 'right'].includes(await sideOf(page))
        ? first.width / (first.width + second.width)
        : first.height / (first.height + second.height)
}

/** Drags the line between the two parts to a place on the screen. */
export async function dragLine(page: Page, x: number, y: number) {
    const { line } = await parts(page)
    // Beside the mark in its middle, where only the line itself is.
    await page.mouse.move(line.x + line.width / 4, line.y + line.height / 4)
    await page.mouse.down()
    await page.mouse.move(x, y, { steps: 5 })
    await page.mouse.up()
}
