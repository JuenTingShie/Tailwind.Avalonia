import { expect } from '@playwright/test'
import { colorAt, scrollTop, showExample, test } from './site'

test('text and code are there without Avalonia', async ({ browser }) => {
    const page = await (await browser.newContext({ javaScriptEnabled: false })).newPage()
    await page.goto('/backgrounds/gradients/')

    await expect(page).toHaveTitle('Gradients · Tailwind.Avalonia')
    await expect(page.getByRole('heading', { name: 'Radial gradients' })).toBeVisible()
    await expect(page.locator('.snippet').first()).toContainText('<Border tw:Tw.Class="bg-linear-to-r from-sky-500 to-indigo-600')
})

test('pages open without loading .NET again, also when going back', async ({ page }) => {
    await page.goto('/spacing/padding/')
    await showExample(page)

    await page.getByRole('link', { name: 'Next Margin' }).click()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Margin')
    await showExample(page, 6)
    await showExample(page)

    await page.goBack()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Padding')
    await showExample(page)
    await expect(page.locator('#sidebar [aria-current]')).toHaveText('Padding')
})

test('links of the earlier site still work', async ({ page }) => {
    await page.goto('/#layout/flex-items')
    await expect(page).toHaveURL('/layout/flex-items/')
    await page.goto('about:blank')
    await page.goto('/')
    await expect(page).toHaveURL('/spacing/padding/')
})

test('the wheel over an example scrolls the page, but first what can scroll in the example', async ({ page }) => {
    await page.goto('/layout/overflow/')
    const box = (await (await showExample(page, 1)).boundingBox())!
    await page.mouse.move(box.x + 80, box.y + 60)
    const start = await scrollTop(page)

    await page.mouse.wheel(0, 40)
    await page.waitForTimeout(500)
    expect(await scrollTop(page)).toBe(start)

    for (let turn = 0; turn < 10; turn++) {
        await page.mouse.wheel(0, 100)
        await page.waitForTimeout(50)
    }
    await expect.poll(() => scrollTop(page)).toBeGreaterThan(start + 100)
})

test('the theme reaches the examples and stays', async ({ page }) => {
    await page.emulateMedia({ colorScheme: 'light' })
    await page.goto('/backgrounds/gradients/')
    const corner = async () => {
        const box = (await (await showExample(page)).boundingBox())!
        return colorAt(page, box.x + box.width - 40, box.y + 40)
    }
    expect(await corner()).toEqual([255, 255, 255])

    await page.locator('#theme [value="dark"]').check({ force: true })
    await expect.poll(corner).toEqual([2, 6, 24])

    await page.reload()
    await expect.poll(corner).toEqual([2, 6, 24])
    await page.getByRole('link', { name: 'Margin', exact: true }).click()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Margin')
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark')

    await page.locator('#theme [value="system"]').check({ force: true })
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'light')
})

test('the search finds pages and classes', async ({ page }) => {
    await page.goto('/spacing/padding/')
    const visible = page.locator('#sidebar [data-address]:visible')
    const box = (await (await showExample(page)).boundingBox())!
    await page.mouse.click(box.x + 20, box.y + 20)
    await page.keyboard.press('Control+k')

    await page.keyboard.type('p-4')
    await expect(visible).toHaveText(['Padding'])
    await page.keyboard.press('Escape')
    await expect(visible).toHaveCount(77)
    await page.keyboard.type('nothing like this')
    await expect(page.getByText('No matching pages')).toBeVisible()
    await page.keyboard.press('Escape')
    await page.keyboard.type('flex it')
    await page.keyboard.press('Enter')
    await expect(page).toHaveURL('/layout/flex-items/')
})

test('md: in an example follows the window', async ({ page }) => {
    await page.goto('/interactivity/responsive-design/')
    const stage = await showExample(page)
    const height = async (width: number) => {
        await page.setViewportSize({ width, height: 900 })
        await page.waitForTimeout(500)
        return stage.evaluate(element => element.clientHeight)
    }
    const [wide, middle, narrow] = [await height(1300), await height(1000), await height(700)]

    expect(wide).toBeGreaterThan(middle)
    expect(middle).toBeGreaterThan(narrow)
})

test('code can be copied', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write'])
    await page.goto('/spacing/padding/')
    const snippet = page.locator('.snippet').first()
    const code = await snippet.locator('code').textContent()
    await snippet.getByRole('button', { name: 'Copy' }).click()

    await expect(snippet.getByRole('button', { name: 'Copied' })).toBeVisible()
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(code)
})

test('the class table opens and closes', async ({ page }) => {
    await page.goto('/backgrounds/gradients/')
    const row = page.getByRole('cell', { name: 'bg-none', exact: true })
    await expect(row).toBeHidden()
    await page.getByRole('button', { name: 'Show all 25 classes' }).click()
    await expect(row).toBeVisible()
    await page.getByRole('button', { name: 'Show fewer' }).click()
    await expect(row).toBeHidden()
})
