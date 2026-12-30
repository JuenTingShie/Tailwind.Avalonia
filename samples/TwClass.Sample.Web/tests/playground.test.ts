import { expect, test as plain, type Page } from '@playwright/test'
import { colorAt, dragLine, openPlayground, previewDone, share, showExample, side, sideOf, test } from './site'

const code = (page: Page) => page.getByRole('textbox', { name: 'AXAML' })
const findings = (page: Page) => page.locator('#findings li')

/** The color in the upper left corner of the preview. */
async function corner(page: Page) {
    const box = (await page.locator('iframe').boundingBox())!
    return colorAt(page, box.x + 20, box.y + 20)
}

test('the preview follows the code, which stays in the browser', async ({ page }) => {
    await page.emulateMedia({ colorScheme: 'light' })
    await openPlayground(page)
    const sample = await code(page).inputValue()
    await code(page).fill('<Border tw:Tw.Class="h-screen bg-[#ff0000] dark:bg-[#0000ff]" />')
    await expect.poll(() => corner(page)).toEqual([255, 0, 0])

    await page.locator('#theme [value="dark"]').check({ force: true })
    await expect.poll(() => corner(page)).toEqual([0, 0, 255])
    await page.reload()
    await previewDone(page)
    await expect.poll(() => corner(page)).toEqual([0, 0, 255])

    await page.getByRole('button', { name: 'Reset' }).click()
    await expect(code(page)).toHaveValue(sample)
    await expect.poll(() => corner(page)).toEqual([16, 20, 30])
    await page.keyboard.press('Control+z')
    await expect(code(page)).toHaveValue(/#ff0000/)
})

test('md: follows the width of the preview and not of the window', async ({ page }) => {
    await openPlayground(page)
    await code(page).fill('<Border tw:Tw.Class="h-screen bg-[#ff0000] md:bg-[#0000ff]" />')
    await expect.poll(() => corner(page)).toEqual([255, 0, 0])
})

test('the preview can be on each side of the code, which stays in the browser', async ({ page }) => {
    await openPlayground(page)
    await expect(side(page, 'right')).toBeChecked()
    expect(await sideOf(page)).toBe('right')

    // Without a choice it follows the width of the window.
    await page.setViewportSize({ width: 900, height: 900 })
    await expect(side(page, 'below')).toBeChecked()
    expect(await sideOf(page)).toBe('below')
    await page.setViewportSize({ width: 1280, height: 900 })
    await expect(side(page, 'right')).toBeChecked()

    // The preview keeps running, and md: follows its new width.
    await code(page).fill('<Border tw:Tw.Class="h-screen bg-[#ff0000] md:bg-[#0000ff]" />')
    await expect.poll(() => corner(page)).toEqual([255, 0, 0])

    for (const [name, color] of [['above', [0, 0, 255]], ['left', [255, 0, 0]], ['below', [0, 0, 255]], ['right', [255, 0, 0]]] as const) {
        await side(page, name).check({ force: true })
        expect(await sideOf(page)).toBe(name)
        await expect.poll(() => corner(page)).toEqual(color)
    }

    await side(page, 'left').check({ force: true })
    await page.reload()
    await expect(side(page, 'left')).toBeChecked()
    expect(await sideOf(page)).toBe('left')
    await page.setViewportSize({ width: 900, height: 900 })
    expect(await sideOf(page)).toBe('left')

    // Also after another page of the site.
    await page.setViewportSize({ width: 1280, height: 900 })
    await page.locator('header').getByRole('link', { name: 'Docs' }).click()
    await expect(page).not.toHaveTitle(/^Playground/)
    await page.locator('header').getByRole('link', { name: 'Playground' }).click()
    await expect(side(page, 'left')).toBeChecked()
    expect(await sideOf(page)).toBe('left')
})

test('the line between the code and the preview follows the mouse and the keys on every side', async ({ page }) => {
    await openPlayground(page)
    const line = page.getByRole('separator')
    const { x, y, width, height } = (await page.locator('div:has(> #split)').boundingBox())!

    // The place of the line, from the left or from the top, and how much of it is the code.
    for (const [name, place, code, forward] of [
        ['right', 0.3, 0.3, 'ArrowRight'],
        ['left', 0.3, 0.7, 'ArrowRight'],
        ['below', 0.6, 0.6, 'ArrowDown'],
        ['above', 0.6, 0.4, 'ArrowDown'],
    ] as const) {
        await side(page, name).check({ force: true })
        await dragLine(page, x + width * place, y + height * place)
        expect(await sideOf(page)).toBe(name)
        expect(await share(page)).toBeCloseTo(code, 2)

        // The line moves in the direction of the key, also where the code comes last.
        await line.press(forward)
        expect(await share(page)).toBeCloseTo(code + (code === place ? 0.02 : -0.02), 2)
        await expect(line).toHaveAttribute('aria-orientation', ['left', 'right'].includes(name) ? 'vertical' : 'horizontal')
    }

    // It stays, with a share for each direction.
    await page.reload()
    await expect(side(page, 'above')).toBeChecked()
    expect(await share(page)).toBeCloseTo(0.38, 2)
    await side(page, 'left').check({ force: true })
    expect(await share(page)).toBeCloseTo(0.68, 2)
    await line.dblclick()
    expect(await share(page)).toBeCloseTo(0.5, 2)
})

test('md: follows the line between the code and the preview', async ({ page }) => {
    await openPlayground(page)
    await code(page).fill('<Border tw:Tw.Class="h-screen bg-[#ff0000] md:bg-[#0000ff]" />')
    await expect.poll(() => corner(page)).toEqual([255, 0, 0])
    await dragLine(page, 1280 * 0.25, 400)
    await expect.poll(() => corner(page)).toEqual([0, 0, 255])
})

test('classes without effect and mistakes are marked', async ({ page }) => {
    await openPlayground(page)
    await code(page).fill('<StackPanel>\n    <Border tw:Tw.Class="h-4 fill-red-500 hover:nonsense" />\n    <Path tw:Tw.Class="fill-red-500" />\n</StackPanel>')
    await expect(findings(page)).toHaveText(['Line 2: fill-red-500 has no effect', 'Line 2: hover:nonsense has no effect'])
    await expect(page.locator('.no-effect')).toHaveText(['fill-red-500', 'hover:nonsense'])

    // The marks move along while the preview has not answered yet.
    await code(page).evaluate((element: HTMLTextAreaElement) => {
        element.setRangeText('\n', 0, 0)
        element.dispatchEvent(new InputEvent('input'))
    })
    expect(await page.locator('.no-effect').allTextContents()).toEqual(['fill-red-500', 'hover:nonsense'])

    await code(page).fill('<Border>\n    <Nothing />\n</Border>')
    await expect(findings(page)).toHaveText([/^Line 2: Unable to resolve type Nothing/])
    await expect(page.locator('.line-error')).toHaveText('    <Nothing />')
    await code(page).fill('<Border>')
    await expect(findings(page)).toHaveText([/^The 'Border' start tag .* the end of the code\.$/])
    await code(page).fill('<UserControl xmlns="https://github.com/avaloniaui"\n    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Class="App.View" />')
    await expect(findings(page)).toHaveCount(0)
})

test('classes with a variable that does not fit are marked', async ({ page }) => {
    await openPlayground(page)
    await code(page).fill('<StackPanel>\n    <Border tw:Tw.Class="h-4 bg-(--color-red-500) hover:bg-(--no)" />\n    <TextBlock tw:Tw.Class="text-(--text-lg) p-(--spacing)!" />\n</StackPanel>')
    await expect(findings(page)).toHaveText(['Line 2: hover:bg-(--no) has no effect', 'Line 3: text-(--text-lg) has no effect'])
    await expect(page.locator('.no-effect')).toHaveText(['hover:bg-(--no)', 'text-(--text-lg)'])
})

test('the theme is for the classes in the code, and stays in the browser', async ({ page }) => {
    const tab = (name: string) => page.getByRole('tab', { name })
    const theme = page.getByRole('textbox', { name: 'Theme variables' })
    await openPlayground(page)
    await expect(theme).toBeHidden()
    await code(page).fill('<Border tw:Tw.Class="h-screen bg-mine xs:bg-[#00ff00]" />')
    await expect(findings(page)).toHaveText(['Line 1: bg-mine has no effect', 'Line 1: xs:bg-[#00ff00] has no effect'])

    await tab('Theme').click()
    await expect(code(page)).toBeHidden()
    const sample = await theme.inputValue()
    await theme.fill('--color-mine: #ff0000;\n--breakpoint-xs: 200rem;')
    await expect(findings(page)).toHaveCount(0)
    await expect.poll(() => corner(page)).toEqual([255, 0, 0])
    await theme.fill('--color-mine: #ff0000;\n--breakpoint-xs: 10rem;')
    await expect.poll(() => corner(page)).toEqual([0, 255, 0])

    // What is right still counts, also while the code has a mistake.
    await theme.fill('--color-mine: #0000ff;\n--breakpoint-xs: 10em; /* : */ --radius-lg: 1px;\n--spacing:;')
    await expect(findings(page)).toHaveText([
        "Theme, line 2: '10em' is not a length that '--breakpoint-xs' can have. Use px or rem.",
        "Theme, line 2: '--radius-lg' is not supported yet.",
        "Theme, line 3: '' is not a length that '--spacing' can have. Use px or rem.",
        'Line 1: xs:bg-[#00ff00] has no effect',
    ])
    await expect(page.locator('#variables-panel .no-effect')).toHaveText(['10em', '--radius-lg', ':'])
    await expect.poll(() => corner(page)).toEqual([0, 0, 255])

    // The arrow keys change the tab, and what is wrong stays in sight.
    await tab('Theme').press('ArrowLeft')
    await expect(tab('Code')).toBeFocused()
    await expect(page.locator('#code-panel .no-effect')).toHaveText('xs:bg-[#00ff00]')
    await expect(findings(page)).toHaveCount(4)
    await code(page).fill('<Border')
    await expect(findings(page)).toHaveCount(4)
    await expect(findings(page).first()).toHaveText(/^Theme, line 2/)

    await page.reload()
    await tab('Theme').click()
    await expect(theme).toHaveValue(/10em/)
    await page.getByRole('button', { name: 'Reset' }).click()
    await expect(theme).toHaveValue(sample)
    await expect(page.locator('#code')).toHaveValue('<Border')
    await page.keyboard.press('Control+z')
    await expect(theme).toHaveValue(/10em/)
})

test('the sample of the theme has no mistake, and its classes work in the code', async ({ page }) => {
    await openPlayground(page)
    await code(page).fill('<Border tw:Tw.Class="h-screen bg-brand 3xl:p-8 nonsense" />')
    await expect(findings(page)).toHaveText(['Line 1: nonsense has no effect'])
})

// The error is wanted here.
plain('the preview starts again after an error that stopped it', async ({ page }) => {
    await openPlayground(page)
    await code(page).fill('<Border tw:Tw.Class="nonsense" />')
    await expect(findings(page)).toHaveText(['Line 1: nonsense has no effect'])
    await page.locator('iframe').contentFrame().locator('body').evaluate(() => void Promise.reject(new Error('Infinite layout loop detected')))
    await expect(findings(page)).toHaveText(['The preview stopped: Infinite layout loop detected'])
    await code(page).fill('<Border tw:Tw.Class="other" />')
    await previewDone(page)
    await expect(findings(page)).toHaveText(['Line 1: other has no effect'])
})

test('long lines scroll sideways inside the editor', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 })
    await openPlayground(page)
    await code(page).fill(`<Border tw:Tw.Class="${'p-4 '.repeat(60)}nonsense" />`)
    await expect(page.locator('.no-effect')).toHaveText('nonsense')
    const sizes = await page.locator('#code-panel .editor').evaluate(editor => {
        const [colored, text] = [editor.querySelector('pre')!, editor.querySelector('textarea')!]
        return {
            lineHeight: editor.querySelector('.line')!.clientHeight,
            sameWidth: colored.offsetWidth === text.offsetWidth && text.scrollWidth <= text.clientWidth,
            page: document.documentElement.scrollWidth,
        }
    })
    expect(sizes).toEqual({ lineHeight: 24, sameWidth: true, page: 390 })

    // The editor follows the caret to the end of the line and back.
    const scrolled = () => page.locator('#code-panel .editor').evaluate(editor => editor.parentElement!.scrollLeft)
    await code(page).press('Home')
    await expect.poll(scrolled).toBe(0)
    await code(page).press('End')
    await expect(page.locator('.no-effect')).toBeInViewport()
    await page.keyboard.type(' ')
    expect(await scrolled()).toBeGreaterThan(1000)
})

test('a click places the caret and a drag selects text', async ({ page }) => {
    await openPlayground(page)
    await code(page).fill('<Border>\n    <TextBlock Text="Hello" />\n</Border>')
    // The answer draws the code again, which could take a token away between finding and measuring it.
    await previewDone(page)
    const text = (await page.locator('.token-Element', { hasText: 'TextBlock' }).boundingBox())!
    const y = text.y + text.height / 2
    const selected = () => code(page).evaluate((element: HTMLTextAreaElement) => element.value.slice(element.selectionStart, element.selectionEnd))

    await page.mouse.move(text.x + 1, y)
    await page.mouse.down()
    await page.mouse.move(text.x + text.width, y, { steps: 5 })
    await page.mouse.up()
    expect(await selected()).toBe('TextBlock')

    await page.mouse.click(text.x + 1, y)
    await page.keyboard.type('My')
    await expect(code(page)).toHaveValue(/<MyTextBlock /)
})

test('its download is only for the playground, and the other pages work after it', async ({ page }) => {
    const apps = new Set<string>()
    page.on('request', request => {
        const [app] = /(_playground\/)?_framework\/dotnet\.js/.exec(request.url()) ?? []
        if (app) {
            apps.add(app)
        }
    })
    await page.goto('/spacing/padding/')
    await showExample(page)
    expect([...apps]).toEqual(['_framework/dotnet.js'])

    await page.locator('header').getByRole('link', { name: 'Playground' }).click()
    await previewDone(page)
    await code(page).fill('<Border tw:Tw.Class="nonsense" />')
    await expect(findings(page)).toHaveCount(1)
    expect(apps.size).toBe(2)

    await page.goBack()
    await showExample(page)
})
