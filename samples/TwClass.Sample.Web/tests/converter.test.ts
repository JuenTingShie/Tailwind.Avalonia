import { expect, test as plain, type Page } from '@playwright/test'
import { createServer } from 'node:http'
import type { AddressInfo } from 'node:net'
import { join } from 'node:path'
import { clickCopy, colorAt, dragLine, setWidth, share, side, sideOf, test } from './site'

const html = (page: Page) => page.getByRole('textbox', { name: 'HTML' })
const css = (page: Page) => page.getByRole('textbox', { name: 'CSS', exact: true })
const notes = (page: Page) => page.locator('#notes li')
const view = (page: Page, name: string) => page.locator(`#view-${name}`)
const original = (page: Page) => page.frameLocator('#original')

/** The lines of the AXAML. */
const lines = (page: Page) => page.locator('#axaml .line').allTextContents()

/** Converts HTML and gives the AXAML. */
async function convert(page: Page, source: string) {
    await html(page).fill('')
    await expect(page.locator('#copy')).toBeHidden()
    await html(page).fill(source)
    await expect(page.locator('#copy')).toBeVisible()
    return lines(page)
}

async function openCss(page: Page) {
    await page.locator('#css-box summary').click()
}

/** Clicks an element of the original page, which is smaller than it says because its frame is scaled. */
async function pick(page: Page, selector: string) {
    const frame = page.locator('#original')
    const outside = (await frame.boundingBox())!
    const scale = await frame.evaluate(element => Number(getComputedStyle(element).scale))
    const inside = await original(page).locator(selector).evaluate(element => {
        const { x, y, width, height } = element.getBoundingClientRect()
        return [x + width / 2, y + height / 2] as const
    })
    await page.mouse.click(outside.x + inside[0] * scale, outside.y + inside[1] * scale)
}

/** One small case for each rule: HTML, and AXAML that has to be in the result. */
const cases: [rule: string, html: string, ...axaml: string[]][] = [
    ['text', '<p class="text-lg">Hello</p>', '<TextBlock Text="Hello" tw:Tw.Class="text-wrap text-lg" />'],
    ['classes of the text around', '<div class="text-sm text-red-600"><p class="font-bold">A</p><p>B</p></div>', '    <TextBlock Text="A" tw:Tw.Class="text-wrap text-sm text-red-600 font-bold" />'],
    ['parts of a text', '<p>One <b>two</b> three</p>', '<TextBlock tw:Tw.Class="text-base text-wrap"><Run Text="One " /><Run Text="two" tw:Tw.Class="font-bold" /><Run Text=" three" /></TextBlock>'],
    ['line break', '<p>One<br>two</p>', '<TextBlock tw:Tw.Class="text-base text-wrap"><Run Text="One" /><LineBreak /><Run Text="two" /></TextBlock>'],
    ['escaped text', '<p>&lt;b&gt; "A" &amp; {B}</p>', '<TextBlock Text="&lt;b&gt; &quot;A&quot; &amp; {B}" tw:Tw.Class="text-base text-wrap" />'],
    ['text with a brace', '<p>{Binding}</p>', '<TextBlock Text="{}{Binding}" tw:Tw.Class="text-base text-wrap" />'],
    ['box', '<div class="rounded-lg bg-white p-4"><p>A</p><p>B</p></div>', '<Border tw:Tw.Class="rounded-lg bg-white p-4">', '    <StackPanel>'],
    ['flex', '<div class="flex items-center gap-2 p-2"><p>A</p><p>B</p></div>', '<Border tw:Tw.Class="p-2">', '    <FlexPanel tw:Tw.Class="items-center gap-2">'],
    ['flex from a width on', '<div class="md:flex"><p>A</p><p>B</p></div>', '<FlexPanel tw:Tw.Class="flex-col md:flex-row">'],
    ['shown from a width on', '<div class="hidden md:flex"><p>A</p><p>B</p></div>', '<FlexPanel tw:Tw.Class="hidden md:block">'],
    ['item that fills a column', '<div class="flex flex-col sm:flex-row"><p class="flex-1">A</p><p>B</p></div>', '    <TextBlock Text="A" tw:Tw.Class="flex-auto sm:flex-1 text-base text-wrap" />'],
    ['item that fills a column with a height', '<div class="flex h-screen flex-col"><p class="flex-1">A</p><p>B</p></div>', '    <TextBlock Text="A" tw:Tw.Class="flex-1 text-base text-wrap" />'],
    ['grid', '<div class="grid grid-cols-3 gap-4"><p>A</p><p class="col-span-2">B</p></div>', '<Grid tw:Tw.Class="grid-cols-3 gap-4">', '    <TextBlock Text="B" tw:Tw.Class="col-span-2 text-base text-wrap" />'],
    ['width that does not fill', '<div><div class="h-2 w-8 bg-red-500"></div><p>A</p></div>', '    <Border tw:Tw.Class="h-2 w-8 bg-red-500 justify-self-start" />'],
    ['old names', '<div class="rounded shadow flex-shrink-0 bg-black bg-opacity-50">A</div>', '<Border tw:Tw.Class="shrink-0 rounded-sm shadow-sm bg-black/50">'],
    ['border without a color', '<div class="border text-red-500">A</div>', '<Border tw:Tw.Class="border border-red-500">'],
    ['classes for the children', '<div class="*:text-red-500"><p>A</p><p>B</p></div>', '    <TextBlock Text="A" tw:Tw.Class="text-base text-wrap text-red-500" />'],
    ['absolute', '<div class="relative p-2">A<i class="absolute top-0 right-0">B</i></div>', '<Border>', '    <Panel>', '        <Border tw:Tw.Class="p-2">', '        <TextBlock Text="B" tw:Tw.Class="absolute top-0 right-0 text-base text-wrap italic" />'],
    ['style attribute', '<div style="width: 50px; padding: 1rem; background: #ff0000; color: rgb(0 0 255 / 50%)">A</div>', '<Border tw:Tw.Class="w-12.5 pt-4 pr-4 pb-4 pl-4 bg-[#ff0000]">', '    <TextBlock Text="A" tw:Tw.Class="text-base text-wrap text-[#0000ff]/50" />'],
    ['style next to classes', '<div class="p-4 rounded-md bg-red-500 hover:bg-red-600" style="padding: 2px; background: #00f"><p class="text-red-500 font-bold" style="color: #0000ff">A</p></div>', '<Border tw:Tw.Class="p-4 rounded-md bg-red-500 hover:bg-red-600 pt-0.5! pr-0.5! pb-0.5! pl-0.5! bg-[#0000ff]!">', '    <TextBlock Text="A" tw:Tw.Class="text-base text-wrap text-red-500 font-bold text-[#0000ff]!" />'],
    ['button', '<button class="rounded-md bg-blue-600 px-3 py-2 text-white">Save</button>', '<Button Content="Save" HorizontalContentAlignment="Center" tw:Tw.Class="rounded-md bg-blue-600 px-3 py-2 text-base text-white" />'],
    ['button without a box', '<button>Save</button>', '<Button Content="Save" HorizontalContentAlignment="Center" tw:Tw.Class="bg-transparent p-0 rounded-none text-base" />'],
    ['button with only a picture', '<button aria-label="Close"><svg viewBox="0 0 10 10"><path d="M0 0h10"/></svg></button>', 'AutomationProperties.Name="Close"'],
    ['link around blocks', '<a href="https://example.com/"><p>A</p><p>B</p></a>', 'NavigateUri="https://example.com/"'],
    ['link on its own', '<li><a href="/a" class="text-red-500">A</a></li>', '<HyperlinkButton HorizontalContentAlignment="Stretch" tw:Tw.Class="p-0 justify-self-start">', '    <TextBlock Text="A" tw:Tw.Class="text-base text-wrap text-red-500 no-underline" />'],
    ['text box', '<input type="email" placeholder="Mail" class="w-full">', '<TextBox PlaceholderText="Mail" tw:Tw.Class="w-full text-base" />'],
    ['number', '<input type="number" min="1" max="9" value="3">', '<NumericUpDown Minimum="1" Maximum="9" Value="3" tw:Tw.Class="text-base" />'],
    ['check box', '<input type="checkbox" checked>', '<CheckBox IsChecked="True" tw:Tw.Class="p-0" />'],
    ['radio button', '<input type="radio" name="a">', '<RadioButton GroupName="a" tw:Tw.Class="p-0" />'],
    ['slider', '<input type="range" min="1" max="5" value="2">', '<Slider Minimum="1" Maximum="5" Value="2" />'],
    ['date and time', '<div><p><input type="date"></p><p><input type="time"></p></div>', '    <CalendarDatePicker tw:Tw.Class="justify-self-start" />', '    <TimePicker tw:Tw.Class="justify-self-start" />'],
    ['list to choose from', '<select><option>A</option><option selected>B</option></select>', '<ComboBox SelectedIndex="1" tw:Tw.Class="text-base">', '    <ComboBoxItem Content="B" />'],
    ['long text', '<textarea rows="4"></textarea>', '<TextBox AcceptsReturn="True" TextWrapping="Wrap" MinLines="4" tw:Tw.Class="text-base" />'],
    ['details', '<details open><summary>More</summary><p>Text</p></details>', '<Expander HorizontalAlignment="Stretch" IsExpanded="True">', '    <Expander.Header>'],
    ['group', '<fieldset class="border p-2"><legend>Kind</legend><p>A</p></fieldset>', '<GroupBox Header="Kind" tw:Tw.Class="p-2">'],
    ['progress', '<progress value="3" max="10"></progress>', '<ProgressBar Value="3" Maximum="10" />'],
    ['table', '<table class="w-full"><tr><th>A</th><th>B</th></tr><tr><td colspan="2" class="p-2">C</td></tr></table>', '<Grid tw:Tw.Class="w-full grid-cols-2">', '    <Border tw:Tw.Class="col-span-2 p-2">'],
    ['row without its table', '<tr><td>A</td><td>B</td></tr>', '<Grid tw:Tw.Class="grid-cols-[repeat(2,auto)]">'],
    ['list with bullets', '<ul class="list-disc"><li>A</li><li>B</li></ul>', '    <TextBlock Text="• A" tw:Tw.Class="text-base text-wrap" />'],
    ['drawing', '<svg class="size-6 text-red-500" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M4 4h16"/><circle cx="12" cy="12" r="5"/></svg>', '<Viewbox tw:Tw.Class="size-6">', '        <Path Data="M4 4h16" tw:Tw.Class="stroke-red-500 stroke-2" />', '        <Ellipse Canvas.Left="6" Canvas.Top="6" Width="12" Height="12" tw:Tw.Class="stroke-red-500 stroke-2" />'],
    ['picture', '<img src="/cat.png" width="40" height="20" class="rounded-md">', '<Border tw:Tw.Class="w-10 h-5 bg-gray-200 rounded-md" />'],
]

/** Classes with a variable, which are sorted by what they set. */
const variableCases: typeof cases = [
    ['size in a variable', '<div class="text-sm text-red-500"><p class="text-(length:--big)">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-red-500 text-(length:--big)" />'],
    ['size in square brackets with a type', '<div class="text-sm"><p class="text-[length:var(--big)]/6">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-[length:var(--big)]/6" />'],
    ['size of the window', '<div class="text-sm text-red-500"><p class="text-[5dvw] font-bold">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-red-500 text-[5dvw] font-bold" />'],
    ['size of the font', '<div class="text-sm text-red-500"><p class="text-[2lh] font-bold">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-red-500 text-[2lh] font-bold" />'],
    ['calculated size and weight', '<div class="text-sm font-bold text-red-500"><p class="text-[calc(1rem+2px)] font-[calc(3*100)]">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-red-500 text-[calc(1rem+2px)] font-[calc(3*100)]" />'],
    ['color in a variable', '<div class="text-sm text-red-500"><p class="text-(--ink)">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-sm text-(--ink)" />'],
    ['color in square brackets', '<div class="text-sm text-red-500"><p class="text-[var(--ink)]">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-sm text-[var(--ink)]" />'],
    ['size and color in variables in a text', '<p class="text-lg text-red-500"><b class="text-(--ink)">A</b></p>', '<TextBlock Text="A" tw:Tw.Class="text-wrap text-lg font-bold text-(--ink)" />'],
    ['weight in a variable', '<div class="font-mono font-bold"><p class="font-(--heavy)">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-base text-wrap font-mono font-(--heavy)" />'],
    ['font in a variable', '<div class="font-mono font-bold"><p class="font-(family-name:--my-font)">A</p></div>', '<TextBlock Text="A" tw:Tw.Class="text-base text-wrap font-bold font-(family-name:--my-font)" />'],
    ['bold text in a font', '<p class="font-mono"><b>A</b></p>', '<TextBlock Text="A" tw:Tw.Class="text-base text-wrap font-mono font-bold" />'],
    ['border color in a variable', '<div class="border border-(--line)">A</div>', '<Border tw:Tw.Class="border border-(--line)">'],
    ['border width in a variable', '<div class="border-(length:--thick) text-(--ink)">A</div>', '<Border tw:Tw.Class="border-(length:--thick) border-(--ink)">'],
    ['flex factor in a variable', '<div class="flex"><p class="flex-(--part)">A</p><p>B</p></div>', '    <TextBlock Text="A" tw:Tw.Class="flex-(--part) text-base text-wrap" />'],
    ['link with a color in a variable', '<li><a href="/a" class="text-(--ink)">A</a></li>', '    <TextBlock Text="A" tw:Tw.Class="text-base text-wrap text-(--ink) no-underline" />'],
    ['button with variables', '<button class="bg-(--brand) p-2 text-(length:--big)/6 text-white/70">Save</button>', '<Button Content="Save" HorizontalContentAlignment="Center" tw:Tw.Class="rounded-none bg-(--brand) p-2 text-(length:--big) text-white/70" />'],
    ['drawing with variables', '<svg class="size-6 text-(--ink)" viewBox="0 0 24 24" fill="none" stroke="currentColor"><path class="stroke-(length:--thin)" d="M4 4h16"/></svg>', '        <Path Data="M4 4h16" tw:Tw.Class="stroke-(--ink) stroke-(length:--thin)" />'],
    ['variables from before v4', '<p class="bg-[--brand] text-[length:--big] hover:text-[--ink]/50">A</p>', '<Border tw:Tw.Class="bg-(--brand)">', '    <TextBlock Text="A" tw:Tw.Class="text-wrap text-(length:--big) hover:text-(--ink)/50" />'],
    ['color of a style in a variable', '<p style="color: var(--ink)">A</p>', '<TextBlock Text="A" tw:Tw.Class="text-base text-wrap text-(--ink)" />'],
    ['background of a style in a variable', '<div style="background: var(--brand)">A</div>', '<Border tw:Tw.Class="bg-(--brand)">'],
    ['background color of a style in a variable', '<div style="background-color: var( --brand )">A</div>', '<Border tw:Tw.Class="bg-(--brand)">'],
    ['four sides of a style in a variable', '<div style="padding: var(--gap); margin: var(--gap); border-radius: var(--round)">A</div>', '<Border tw:Tw.Class="m-(--gap) rounded-(--round) p-(--gap)">'],
    ['sides of a style in a variable', '<div style="padding-top: var(--gap); width: var(--wide)">A</div>', '<Border tw:Tw.Class="w-(--wide) pt-(--gap)">'],
    ['gap of a style in a variable', '<div class="flex" style="gap: var(--gap)"><p>A</p><p>B</p></div>', '<FlexPanel tw:Tw.Class="gap-(--gap)">'],
    ['text of a style in variables', '<p style="font-size: var(--big); font-weight: var(--heavy); opacity: var(--faint)">A</p>', '<TextBlock Text="A" tw:Tw.Class="opacity-(--faint) text-wrap text-(length:--big) font-(--heavy)" />'],
    ['border color of a style in a variable', '<div class="border" style="border-color: var(--line)">A</div>', '<Border tw:Tw.Class="border border-(--line)">'],
    ['style in a variable next to a class', '<div class="border border-red-500 bg-white" style="background: var(--brand); border-color: var(--line)">A</div>', '<Border tw:Tw.Class="border border-red-500 bg-white bg-(--brand)! border-(--line)!">'],
    ['drawing with a variable in an attribute', '<svg viewBox="0 0 24 24"><path fill="var(--ink)" stroke="transparent" d="M4 4h16"/></svg>', '        <Path Data="F1 M4 4h16" tw:Tw.Class="fill-(--ink) stroke-transparent stroke-1" />'],
]

for (const [name, list] of [['each rule of the converter', cases], ['classes with a variable', variableCases]] as const) {
    test(name, async ({ page }) => {
        await page.goto('/html-to-axaml/')

        for (const [rule, source, ...expected] of list) {
            const result = await convert(page, source)
            for (const part of expected) {
                expect(result.some(line => line === part || (!/^\s*</.test(part) && line.includes(part))), `${rule}: ${part}\n${result.join('\n')}`).toBe(true)
            }
        }
    })
}

test('what is lost is in the list, the same things once', async ({ page }) => {
    await page.goto('/html-to-axaml/')
    await convert(page, '<div class="select-none"><img src="/a.png" alt="Cat"><p>A <a href="/b">b</a> <a href="/c">c</a></p>\n<p class="before:block">D</p></div>')
    await expect(notes(page)).toHaveText([
        'Line 2: img: placeholder for /a.png (Cat)',
        'Line 3: link in text: only its look is converted (2 times)',
        'Line 4: before: is not converted, because controls have no such part',
        'Left out, because they make no difference here: select-none',
    ])

    await convert(page, '<div class="card shadow-lg"><p class="card-title">A</p></div>')
    await expect(notes(page).first()).toHaveText('Most of these classes are not from Tailwind CSS. Add the CSS of the page to get its look.')

    await html(page).fill('<p>A</p>'.repeat(2001))
    await expect(notes(page)).toHaveText(['This has 2,002 elements, and the limit is 2,000. Copy a smaller part of the page.'])
    await expect(page.locator('#copy')).toBeHidden()
})

test('a style that cannot be converted is in the list, and does not become black', async ({ page }) => {
    await page.goto('/html-to-axaml/')
    const result = await convert(page, `<div class="text-red-500"><p style="color: var(--ink, red)">A</p>
<div style="padding: 1px var(--gap)">B</div>
<div style="background: var(--a) url(b.png)">C</div>
<div style="border: 1px solid var(--line)">D</div>
<div style="padding: var(--gap); padding-top: 4px">E</div>
<p style="text-align: var(--side); display: var(--shown)">F</p>
<p style="color: inherit; background: none">G</p></div>`)
    expect(result.join('\n')).not.toMatch(/black|NaN|text-var|undefined/)
    expect(result.filter(line => line.includes('Text="G"')).join()).toContain('text-red-500')
    await expect(notes(page)).toHaveText([
        'Line 2: style "color: var(--ink, red)": not converted',
        'Line 3: style "padding: 1px var(--gap)": not converted',
        'Line 4: style "background: var(--a) url(b.png)": not converted',
        'Line 5: style "border: 1px solid var(--line)": not converted',
        'Line 6: style "padding-right", "padding-bottom", "padding-left": not converted',
        'Line 9: style "text-align: var(--side)": not converted',
        'Line 9: style "display: var(--shown)": not converted',
    ])
})

test('the variables that the app has to add to its theme are in the list', async ({ page }) => {
    await page.goto('/html-to-axaml/')
    await convert(page, '<div class="rounded-(--radius-lg) bg-(--brand) p-[var(--gutter)] select-none"><p class="text-(--color-red-500) font-(family-name:--font-title) shadow-(--shadow-card) ring-(length:--default-shadow-width) shadow-nonsense">--no <b class="rounded-(--radius-card) text-(--brand)">B</b></p></div>')
    // The preview says which class has no effect, but not those that wait for a variable.
    await expect(notes(page)).toHaveText([
        'Line 2: shadow-nonsense has no effect',
        'Add these variables to Tw.Theme, with their values from the page: --brand --gutter --shadow-card --font-title --radius-card',
        'Tw.Theme cannot set these variables: --default-shadow-width. Give them another name, such as --my-color',
        'Left out, because they make no difference here: select-none',
    ], { timeout: 60_000 })
    await expect(page.locator('#axaml .no-effect')).toHaveText(['shadow-nonsense'])
})

const examples = {
    card: '<div class="max-w-sm rounded-xl bg-[#ff0000] p-6 shadow-lg"><div class="flex items-center gap-4"><svg class="size-10 text-sky-500" fill="none" viewBox="0 0 24 24" stroke="currentColor"><path d="M4.5 12.75l6 6 9-13.5"/></svg><div><h3 class="text-lg font-semibold">Title</h3><p>Some <strong>bold</strong> text and a <span class="rounded bg-green-100 px-2">badge</span></p></div></div><div class="mt-6 flex justify-end gap-3"><button class="rounded-md px-3 py-2">Later</button><a href="https://example.com" class="rounded-md bg-indigo-600 px-3 py-2 text-white">Now</a></div></div>',
    form: '<form class="space-y-4 bg-[#ff0000] p-6"><div><label class="block text-sm">Mail</label><input type="email" class="mt-1 w-full rounded-md border border-gray-300 px-3 py-2"></div><select class="w-full"><option>A</option></select><label class="flex gap-2"><input type="checkbox"> Remember</label><textarea class="w-full border"></textarea><input type="number"><input type="range"><input type="date"><input type="time"><input list="a"><progress value="1"></progress><details><summary>More</summary>Text</details><button class="w-full bg-blue-600 py-2 text-white">Send</button></form>',
    table: '<table class="min-w-full divide-y divide-gray-200 bg-[#ff0000]"><thead><tr><th class="px-4 py-2 text-left">A</th><th>B</th></tr></thead><tbody class="divide-y"><tr><td class="px-4 py-2">C</td><td><a href="#" class="inline-block rounded bg-indigo-600 px-4 py-2 text-white">D</a></td></tr></tbody></table>',
    navigation: '<header class="bg-[#ff0000] shadow"><div class="flex h-16 items-center justify-between px-4"><a href="#" class="text-xl font-bold">Logo</a><nav class="hidden sm:block"><ul class="flex gap-6"><li><a href="#" class="hover:text-gray-500">One</a></li><li><a href="#">Two</a></li></ul></nav><button class="sm:hidden">Menu</button></div></header>',
}

test('whole examples load in the preview, and all their classes have an effect', async ({ page }) => {
    // The preview has a light background in the dark theme too.
    await page.emulateMedia({ colorScheme: 'dark' })
    await page.goto('/html-to-axaml/')
    await view(page, 'preview').check({ force: true })
    const middle = async () => {
        const box = (await page.locator('#preview').boundingBox())!
        return [await colorAt(page, box.x + box.width / 2, box.y + 3), await colorAt(page, box.x + box.width / 2, box.y + box.height - 3)]
    }

    for (const [name, source] of Object.entries(examples)) {
        await convert(page, source)
        await expect.poll(middle, { message: name, timeout: 60_000 }).toEqual([[255, 0, 0], [255, 255, 255]])
        await expect(notes(page).filter({ hasText: /has no effect|Unable|error/i }), name).toHaveCount(0)
        await convert(page, '<div class="h-screen bg-[#0000ff]"></div>')
        await expect.poll(middle, { message: name }).toEqual([[0, 0, 255], [0, 0, 255]])
    }

    await convert(page, '<div class="columns-nonsense p-4"><p class="shadow-nonsense">A</p><p class="shadow-nonsense">B</p></div>')
    await expect(notes(page)).toContainText(['shadow-nonsense has no effect (2 times)'])
})

// Chrome reports the scripts of Playwright in this frame, which allows none, as errors.
plain('with CSS the styles count and not the classes, and a click picks a part', async ({ page }) => {
    await page.goto('/html-to-axaml/')
    await expect(page.getByText('Original', { exact: true })).toBeHidden()
    await openCss(page)
    await css(page).fill('.card { padding: 16px 13px; background: #fafafa; border: 1px solid red; border-radius: 8px } .card h2 { font-size: 24px; margin: 0 0 10px } .go { display: inline-block; padding: 4px 8px; background: blue; color: white; text-decoration: none; animation: come 1s } .go:hover { background: lime } @keyframes come { from { opacity: 0 } }')
    await html(page).fill('<div class="card p-20"><h2>Title</h2><a class="go" href="https://example.com/">Go</a></div>')
    await expect(page.locator('#copy')).toBeVisible()
    expect((await lines(page))[0]).toBe('<Border tw:Tw.Class="bg-[#fafafa] border border-[#ff0000] rounded-lg py-4 px-[13px]">')

    await page.getByText('Original', { exact: true }).click()
    await pick(page, '.go')
    await expect(page.locator('#picked')).toHaveText('<a>')
    expect(await lines(page)).toEqual([expect.stringMatching(/^<Button Content="Go" .*bg-\[#0000ff\] py-1 px-2 text-base text-white/)])
    // The link was not followed.
    await expect(original(page).locator('.card')).toBeVisible()

    await page.getByRole('button', { name: 'Convert all' }).click()
    await expect(page.locator('#axaml')).toContainText('Title')

    await css(page).fill('')
    await expect(page.getByText('Original', { exact: true })).toBeHidden()
    await expect(view(page, 'axaml')).toBeChecked()
    await expect(page.locator('#axaml')).toContainText('p-20')

    // Without a height of its own, a column is as high as its content.
    await css(page).fill('.page { display: flex; flex-direction: column } main { flex: 1 }')
    await html(page).fill('<div class="page"><main>A</main><p>B</p></div>')
    await expect(page.locator('#axaml')).toContainText('Text="A" tw:Tw.Class="grow ')
    await expect(page.locator('#axaml')).not.toContainText('basis')
})

test('a saved page is taken from its folder, with the style sheets in the order of the page', async ({ page }, testInfo) => {
    const { mkdir, writeFile } = await import('node:fs/promises')
    const folder = testInfo.outputPath('saved')
    await mkdir(join(folder, 'page_files', 'more'), { recursive: true })
    await Promise.all([
        writeFile(join(folder, 'page.html'), '<!doctype html><html><head><link rel="stylesheet" href="page_files/z.css"><link rel="stylesheet" href="page_files/more/a.css?v=1"><link rel="stylesheet" media="print" href="page_files/print.css"></head><body><p>A</p></body></html>'),
        writeFile(join(folder, 'page_files', 'z.css'), 'p { color: red }'),
        writeFile(join(folder, 'page_files', 'more', 'a.css'), 'p { color: blue }'),
        writeFile(join(folder, 'page_files', 'print.css'), 'p { color: lime }'),
        writeFile(join(folder, 'page_files', 'script.js'), 'p'),
    ])
    await page.goto('/html-to-axaml/')
    const box = (await html(page).boundingBox())!
    const session = await page.context().newCDPSession(page)
    const data = { items: [], files: [folder], dragOperationsMask: 1 }

    for (const type of ['dragEnter', 'dragOver', 'drop'] as const) {
        await session.send('Input.dispatchDragEvent', { type, x: box.x + 50, y: box.y + 50, data })
    }

    await expect(css(page)).toHaveValue('/* z.css */\np { color: red }\n\n/* a.css */\np { color: blue }\n\n/* print.css */\n@media print {\np { color: lime }\n}')
    await expect(page.locator('#axaml')).toContainText('text-[#0000ff]')
})

// Chrome reports everything that it blocks as an error.
plain('nothing in the pasted page runs or loads', async ({ page }) => {
    const asked: string[] = []
    // Chrome also tells about requests that it blocks, so this counts those that arrive.
    const server = createServer((request, response) => {
        asked.push(request.url!)
        response.end()
    }).listen(0)
    const outside = `http://localhost:${(server.address() as AddressInfo).port}`
    await page.goto('/html-to-axaml/')
    await openCss(page)
    await css(page).fill(`@import "${outside}/a.css"; @font-face { font-family: x; src: url(${outside}/a.woff) } p { font-family: x } div { background: url(${outside}/b.png) } </style><script>top.ran = 1</script>`)
    await html(page).fill(`<div onclick="top.ran = 2"><p>Text</p><a href="javascript:top.ran = 9">Link</a><form action="${outside}/j"><button>Send</button></form><script>top.ran = 3</script><img src="${outside}/c.png" onerror="top.ran = 4"><img src="x" onerror="top.ran = 5">
        <svg onload="top.ran = 6"><script>top.ran = 7</script><image href="${outside}/d.png" /></svg><iframe src="${outside}/e.html"></iframe><iframe srcdoc="<script>top.ran = 8</script>"></iframe>
        <object data="${outside}/f"></object><video src="${outside}/g.mp4" autoplay></video><link rel="stylesheet" href="${outside}/h.css"><meta http-equiv="refresh" content="0;url=${outside}/i">
        <details open ontoggle="top.ran = 10"><summary>A</summary></details></div>`)
    await expect(page.locator('#axaml')).toContainText('Text')
    await page.getByText('Original', { exact: true }).click()
    await pick(page, 'a')
    await expect(page.locator('#picked')).toHaveText('<a>')
    await pick(page, 'button')
    await expect(page.locator('#picked')).toHaveText('<button>')
    // Time for what would come later.
    await page.waitForTimeout(500)
    expect(asked).toEqual([])
    expect(await page.evaluate(() => (window as { ran?: number }).ran)).toBeUndefined()

    // The same without CSS, where the page has no frame.
    await css(page).fill('')
    await expect(page.getByText('Original', { exact: true })).toBeHidden()
    await page.waitForTimeout(500)
    expect(asked).toEqual([])
    expect(await page.evaluate(() => (window as { ran?: number }).ran)).toBeUndefined()
    server.close()
})

test('the line between the two parts moves with the mouse and the keys, and stays', async ({ page }) => {
    await page.goto('/html-to-axaml/')
    const divider = page.getByRole('separator')
    expect(await share(page)).toBeCloseTo(0.5, 2)

    // Over the frame of the preview too.
    await convert(page, '<p>A</p>')
    await view(page, 'preview').check({ force: true })
    await dragLine(page, 1280 * 0.7, 400)
    expect(await share(page)).toBeCloseTo(0.7, 2)
    await dragLine(page, 5, 400)
    expect(await share(page)).toBeCloseTo(0.15, 2)
    await divider.press('ArrowRight')
    expect(await share(page)).toBeCloseTo(0.17, 2)
    await expect(divider).toHaveAttribute('aria-valuenow', '17')

    await page.reload()
    expect(await share(page)).toBeCloseTo(0.17, 2)
    // Parts below each other have a share of their own.
    await setWidth(page, 900)
    expect(await share(page)).toBeCloseTo(0.5, 2)
    await expect(divider).toHaveAttribute('aria-orientation', 'horizontal')
    await setWidth(page, 1280)
    await divider.dblclick()
    expect(await share(page)).toBeCloseTo(0.5, 2)
})

test('the result can be on each side of the input, which stays in the browser', async ({ page }) => {
    await page.goto('/html-to-axaml/')
    const before = await convert(page, '<p class="p-4">A</p>')
    await expect(side(page, 'right')).toBeChecked()

    for (const name of ['above', 'left', 'below', 'right', 'left']) {
        await side(page, name).check({ force: true })
        expect(await sideOf(page)).toBe(name)
        expect(await lines(page)).toEqual(before)
    }

    await page.reload()
    await expect(side(page, 'left')).toBeChecked()
    expect(await sideOf(page)).toBe('left')
    // The playground keeps a choice of its own.
    await page.goto('/playground/')
    await expect(side(page, 'right')).toBeChecked()
})

test('Copy copies the whole AXAML', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write'])
    await page.goto('/html-to-axaml/')
    const code = await convert(page, '<div class="p-4"><p>A</p><p>B</p></div>')
    await clickCopy(page.locator('#copy'))
    expect(await page.evaluate(() => navigator.clipboard.readText().then(text => text.replaceAll('\r', '')))).toBe(code.join('\n'))
})
