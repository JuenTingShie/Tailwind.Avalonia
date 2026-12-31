import { expect, test as anyTest } from '@playwright/test'
import { addresses, clickCopy, colorAt, scrollTop, showExample, test } from './site'

test('text and code are there without Avalonia', async ({ browser }) => {
    const page = await (await browser.newContext({ javaScriptEnabled: false })).newPage()
    await page.goto('/backgrounds/background-image/')

    await expect(page).toHaveTitle('background-image · TwClass')
    await expect(page.getByRole('heading', { name: 'Adding a radial gradient' })).toBeVisible()
    await expect(page.locator('.code').first()).toContainText('<Border tw:Tw.Class="')
})

test('pages open without loading .NET again, also when going back', async ({ page }) => {
    await page.goto('/spacing/padding/')
    await showExample(page)

    await page.getByRole('link', { name: 'Next: margin' }).click()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('margin')
    await showExample(page, 6)
    await showExample(page)

    await page.goBack()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('padding')
    await showExample(page)
    await expect(page.locator('#sidebar [aria-current]')).toHaveText('padding')
})

// The server lets browsers keep scripts for a day. One of an earlier deployment asks for files that are gone.
test('the scripts of .NET and Avalonia have an address of their own for each version', async ({ page }) => {
    const scripts: URL[] = []
    page.on('request', request => {
        const url = new URL(request.url())
        if (/^\/_(framework|content)\/.*\.js$/.test(url.pathname)) {
            scripts.push(url)
        }
    })
    await page.goto('/spacing/padding/')
    await showExample(page)

    expect(scripts.map(url => url.pathname)).toEqual(expect.arrayContaining(['/_framework/dotnet.js', '/_content/Avalonia.Browser/avalonia.js']))
    expect(scripts.filter(url => !url.search && !/\.[a-z0-9]{10}\.js$/.test(url.pathname)).map(String)).toEqual([])
})

// Without the check for errors, because the browser reports the missing page as one.
anyTest('an address that does not exist leads to the first page', async ({ page }) => {
    for (const address of ['/layout/flex-items/', '/nonsense', '/filters/filter-blur/nonsense/']) {
        await page.goto(address)
        await expect(page).toHaveURL('/')
        await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tailwind CSS classes for Avalonia')
    }
})

test('the parts of filter and backdrop-filter stand below them', async ({ page }) => {
    await page.goto('/filters/backdrop-filter-blur/')
    const sidebar = page.locator('#sidebar')
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('backdrop-filter: blur()')
    await expect(sidebar.locator('[aria-current]')).toHaveText('blur')
    const left = (name: string) => sidebar.getByRole('link', { name, exact: true }).last().evaluate(element => parseFloat(getComputedStyle(element).paddingLeft))
    expect(await left('sepia')).toBeGreaterThan(await left('backdrop-filter'))
})

test('a page about something that is not there says why', async ({ page }) => {
    await page.goto('/layout/float/')
    await expect(page.locator('main')).toContainText('TwClass does not support them')
    await expect(page.locator('main h2')).toHaveText(['What to use instead', 'Not available'])
    await expect(page.locator('.stage')).toHaveCount(0)
})

test('the sidebar marks the pages about something that is not there', async ({ page }) => {
    await page.goto('/layout/float/')
    const sidebar = page.locator('#sidebar')
    await expect(sidebar.getByRole('link', { name: 'float (not supported)', exact: true })).toHaveAttribute('aria-current', 'page')
    await expect(sidebar.getByTitle('Not supported')).toHaveCount(40)

    // Pages that only explain, or whose classes are on the pages below them, or work in part.
    for (const name of ['Preflight', 'Functions and directives', 'backdrop-filter', 'display']) {
        await expect(sidebar.getByRole('link', { name, exact: true })).toBeVisible()
    }

    // The mark stands in front of the name without moving it, also on a page below another one.
    const places = await sidebar.evaluate(element => {
        const textLeft = (address: string) => {
            const range = document.createRange()
            range.selectNodeContents(element.querySelector(`[data-address="${address}"]`)!.firstChild!)
            return range.getBoundingClientRect().left
        }
        const markRight = (address: string) => element.querySelector(`[data-address="${address}"] svg`)!.getBoundingClientRect().right
        return [
            [textLeft('layout/float'), textLeft('layout/display'), markRight('layout/float')],
            [textLeft('filters/backdrop-filter-sepia'), textLeft('filters/backdrop-filter-blur'), markRight('filters/backdrop-filter-sepia')],
        ]
    })
    for (const [marked, other, mark] of places) {
        expect(marked).toBe(other)
        expect(mark).toBeLessThan(marked!)
    }
})

test('the first page has the steps of the README and a live example', async ({ page }) => {
    await page.goto('/')
    await expect(page.locator('#sidebar [aria-current]')).toHaveText('Installation')
    await expect(page.locator('.readme').first()).toContainText('dotnet add package TwClass')
    await expect(page.locator('header').getByRole('link', { name: 'NuGet', exact: true })).toHaveAttribute('href', 'https://www.nuget.org/packages/TwClass')
    await expect(page.locator('header').getByRole('link', { name: 'GitHub', exact: true })).toHaveAttribute('href', /^https:\/\/github\.com\//)
    await showExample(page)

    await page.locator('#classes ~ ul').getByRole('link', { name: 'padding', exact: true }).click()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('padding')
    await showExample(page)
})

test('the classes come first, then the examples', async ({ page }) => {
    await page.setViewportSize({ width: 1400, height: 900 })
    await page.goto('/sizing/width/')
    await expect(page.locator('main h2, main table')).toHaveText([/^\s*Class/, 'Examples', 'Good to know', 'Not available'])

    const contents = page.getByRole('navigation', { name: 'On this page' })
    await contents.getByRole('link', { name: 'Using the container scale' }).click()
    await expect(page.getByRole('heading', { name: 'Using the container scale' })).toBeInViewport()
    await expect(contents.locator('[aria-current]')).toHaveText('Using the container scale')
})

test('a wide window is filled, with the text in the middle', async ({ page }) => {
    for (const address of ['/', '/spacing/padding/']) {
        await page.goto(address)

        for (const width of [1280, 1536, 1920, 2560]) {
            await page.setViewportSize({ width, height: 900 })
            const places = await page.evaluate(() => {
                const place = (selector: string) => document.querySelector(selector)!.getBoundingClientRect()
                const [columns, main, footer] = [place('.page-columns'), place('main'), place('footer p')]
                const [left, right] = [place('.hatched'), place('.hatched:last-child')]
                return {
                    unused: document.documentElement.clientWidth - right.right,
                    offCenter: columns.left - left.right - (right.left - columns.right),
                    text: main.width,
                    footer: footer.left - main.left,
                }
            })

            expect(places).toEqual({ unused: 0, offCenter: 0, text: width === 1280 ? 560 : 672, footer: 0 })
        }
    }
})

test('the wheel over an example scrolls the page, but first what can scroll in the example', async ({ page }) => {
    await page.goto('/layout/overflow/')
    const box = (await (await showExample(page, 2)).boundingBox())!
    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2)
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
    await page.goto('/backgrounds/background-image/')
    const corner = async () => {
        const box = (await (await showExample(page)).boundingBox())!
        return colorAt(page, box.x + 40, box.y + 10)
    }
    expect(await corner()).toEqual([255, 255, 255])

    await page.locator('#theme [value="dark"]').check({ force: true })
    await expect.poll(corner).toEqual([16, 20, 30])

    await page.reload()
    await expect.poll(corner, { timeout: 60_000 }).toEqual([16, 20, 30])
    await page.getByRole('link', { name: 'margin', exact: true }).click()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('margin')
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark')

    await page.locator('#theme [value="system"]').check({ force: true })
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'light')
})

test('the search finds pages and classes', async ({ page }) => {
    await page.goto('/spacing/padding/')
    const visible = page.locator('#search-results [data-address]:visible')
    const box = (await (await showExample(page)).boundingBox())!
    await page.mouse.click(box.x + 20, box.y + 20)
    await page.keyboard.press('Control+k')

    await page.keyboard.type('p-4')
    await expect(visible).toHaveText([/^\s*padding/])
    await page.keyboard.press('Escape')
    await expect(visible).toHaveCount(0)
    await page.getByRole('button', { name: 'Search' }).click()
    await expect(visible).toHaveCount(addresses.length)
    await page.keyboard.type('nonsense')
    await expect(page.getByText('No matching pages')).toBeVisible()
    await page.locator('#search').fill('text color')
    await expect(visible.and(page.locator('[data-address="typography/color"]'))).toBeVisible()
    await expect(visible.filter({ hasText: 'aspect-ratio' })).toHaveCount(0)
    await page.locator('#search').fill('flex-b')
    await page.keyboard.press('Enter')
    await expect(page).toHaveURL('/flexbox-grid/flex-basis/')
})

test('md: in an example follows the window', async ({ page }) => {
    await page.goto('/core-concepts/responsive-design/')
    const stage = await showExample(page)
    const height = async (width: number) => {
        await page.setViewportSize({ width, height: 900 })
        await page.waitForTimeout(500)
        return stage.evaluate(element => element.clientHeight)
    }
    const [wide, narrow] = [await height(1000), await height(500)]

    // The picture is next to the text in a wide window and above it in a narrow one.
    expect(narrow).toBeGreaterThan(wide + 100)
})

test('code can be copied', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write'])
    await page.goto('/spacing/padding/')
    const example = page.locator('.code').first()
    const code = await example.locator('code').textContent()
    await example.hover()
    await clickCopy(example.getByRole('button', { name: 'Copy' }))

    // Windows keeps text with its own line ends in the clipboard.
    expect((await page.evaluate(() => navigator.clipboard.readText())).replaceAll('\r\n', '\n')).toBe(code)
})

test('the class table opens and closes', async ({ page }) => {
    await page.goto('/backgrounds/background-image/')
    const row = page.getByRole('cell', { name: 'bg-none', exact: true })
    const bottom = async () => {
        const [cell, table] = [(await row.boundingBox())!, (await page.locator('.utilities').boundingBox())!]
        return table.y + table.height - cell.y - cell.height
    }
    expect(await bottom()).toBeLessThan(0)
    await page.getByRole('button', { name: 'Show more' }).click()
    expect(await bottom()).toBeGreaterThan(0)
    await page.getByRole('button', { name: 'Show less' }).click()
    expect(await bottom()).toBeLessThan(0)
})
