import { expect } from '@playwright/test'
import { colorAt, scrollTop, showExample, side, sideOf, test } from './site'

test('draws in the full resolution of the screen', async ({ page }) => {
    await page.goto('/backgrounds/gradients/')
    const stage = await showExample(page)

    const { drawn, wide } = await stage.evaluate(element => ({ drawn: element.querySelector('canvas')!.width, wide: element.clientWidth }))
    expect(drawn).toBe(wide * 3)
})

test('a swipe over an example scrolls the page', async ({ page, context }) => {
    await page.goto('/backgrounds/gradients/')
    const box = (await (await showExample(page)).boundingBox())!
    const before = await scrollTop(page)
    const x = box.x + box.width / 2
    const y = box.y + box.height / 2
    const session = await context.newCDPSession(page)

    await session.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] })
    for (let step = 1; step <= 10; step++) {
        await session.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x, y: y - step * 20 }] })
    }
    await session.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] })

    await expect.poll(() => scrollTop(page)).toBeGreaterThan(before + 100)
})

test('the menu opens, and closes for a page, also the open one', async ({ page }) => {
    await page.goto('/layout/grid/')
    const sidebar = page.locator('#sidebar')
    await expect(sidebar).toBeHidden()

    // The button has to be there without going back to the top.
    await page.evaluate(() => scrollTo({ top: 1500, behavior: 'instant' }))
    await expect(page.getByRole('button', { name: 'Menu' })).toBeInViewport()

    for (const name of ['Grid', 'Rotate']) {
        await page.getByRole('button', { name: 'Menu' }).tap()
        await expect(sidebar).toBeVisible()
        await sidebar.getByRole('link', { name, exact: true }).tap()
        await expect(page.getByRole('heading', { level: 1 })).toHaveText(name)
        await expect(sidebar).toBeHidden()
    }
})

test('long code scrolls in its box and not with the page', async ({ page }) => {
    await page.goto('/examples/form/')
    const code = page.locator('.code pre').first()

    expect(await code.evaluate(element => element.scrollWidth > element.clientWidth)).toBe(true)
    expect(await code.evaluate(element => getComputedStyle(element).whiteSpace)).toBe('pre')
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
})

test('a tap shows hover: until the next one', async ({ page }) => {
    await page.goto('/effects/transitions/')
    const box = (await (await showExample(page)).boundingBox())!
    // Left of the text of the button.
    const [x, y] = [box.x + box.width / 2 - 54, box.y + box.height / 2]
    const before = await colorAt(page, x, y)

    await page.touchscreen.tap(x, y)
    await expect.poll(() => colorAt(page, x, y)).toEqual([97, 95, 255])
    await page.getByRole('heading', { level: 3 }).first().tap()
    await expect.poll(() => colorAt(page, x, y)).toEqual(before)
})

test('the preview of the playground is below the code until a tap on another side', async ({ page }) => {
    await page.goto('/playground/')
    await expect(side(page, 'below')).toBeChecked()
    expect(await sideOf(page)).toBe('below')

    for (const name of ['above', 'left', 'right', 'below']) {
        await page.locator(`#side label:has([value="${name}"])`).tap()
        expect(await sideOf(page)).toBe(name)
        expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    }
})

test('a tap in the playground moves the caret, and a swipe scrolls its code sideways', async ({ page, context }) => {
    // The first answer of the preview draws the code again, which could take a token away between finding and measuring it.
    await page.addInitScript(() =>
        addEventListener('message', event => {
            if (event.data) {
                setTimeout(() => (document.documentElement.dataset['answered'] = 'true'))
            }
        })
    )
    await page.goto('/playground/')
    await expect(page.locator('html[data-answered]')).toHaveCount(1, { timeout: 60_000 })
    const code = page.getByRole('textbox', { name: 'AXAML' })
    const line = () => code.evaluate((element: HTMLTextAreaElement) => element.value.slice(0, element.selectionStart).split('\n').length)

    for (const number of [3, 6, 2]) {
        const text = (await page.locator('.line').nth(number - 1).locator('.token-Element').first().boundingBox())!
        await page.touchscreen.tap(text.x + text.width / 2, text.y + text.height / 2)
        await expect(code).toBeFocused()
        await expect.poll(line).toBe(number)
    }

    const session = await context.newCDPSession(page)
    const y = (await page.locator('.line').nth(3).boundingBox())!.y + 12
    await session.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: 300, y }] })
    for (let step = 1; step <= 10; step++) {
        await session.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: 300 - step * 20, y }] })
    }
    await session.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] })

    await expect.poll(() => page.locator('.editor').evaluate(editor => editor.parentElement!.scrollLeft)).toBeGreaterThan(100)
    expect(await page.evaluate(() => scrollX)).toBe(0)
})

test('the converter fits the screen, and a finger moves the line between its parts', async ({ page, context }) => {
    await page.goto('/html-to-axaml/')
    const divider = page.getByRole('separator')
    const top = async () => Math.round((await divider.boundingBox())!.y)
    const fits = () => page.evaluate(() => document.documentElement.scrollWidth <= innerWidth && document.documentElement.scrollHeight <= innerHeight)
    await page.getByRole('textbox', { name: 'HTML' }).fill(`<p class="p-4">${'long '.repeat(80)}</p>`)
    await expect(page.locator('#copy')).toBeVisible()
    expect(await fits()).toBe(true)

    const before = await top()
    const x = 195
    const session = await context.newCDPSession(page)
    // Beside the line itself, which is thinner than a finger.
    await session.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y: before + 8 }] })
    for (let step = 1; step <= 10; step++) {
        await session.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x, y: before - step * 10 }] })
    }
    await session.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] })
    expect(Math.abs((await top()) - (before - 100))).toBeLessThan(3)

    await page.locator('#css-box summary').tap()
    await expect(page.getByRole('textbox', { name: 'CSS', exact: true })).toBeVisible()
    expect(await fits()).toBe(true)
})
