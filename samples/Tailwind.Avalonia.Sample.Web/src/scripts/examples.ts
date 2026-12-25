// Shows live Avalonia examples in the .stage elements of a page. Avalonia draws into a few views. A view moves from one
// example to the next while the reader scrolls, because a browser allows only about 16 WebGL canvases.

/** The methods of Program.cs in samples/Tailwind.Avalonia.Sample.Browser. */
interface Avalonia {
    CreateView(view: number, host: HTMLElement): void
    Show(view: number, address: string, example: number, stageWidth: number, compact: boolean, heightChanged: (height: number) => void): void
    Resize(view: number, stageWidth: number, compact: boolean): void
    Clear(view: number): void
    CanScroll(view: number, x: number, y: number, deltaX: number, deltaY: number): boolean
    SetTheme(dark: boolean): void
}

interface View {
    id: number
    host: HTMLElement
}

/** Examples this close to the visible part of the page are live. */
const LIVE_MARGIN = '600px'

/** Same limit as SampleLayout.NarrowWidth. */
const compact = matchMedia('(width < 60rem)')

const freeViews: View[] = []
const shown = new Map<HTMLElement, View>()
const waiting = new Set<HTMLElement>()

let avalonia: Avalonia | undefined
let started = false
let working = false
let dark = false
let address = ''
let viewCount = 0
let status = ''

const nearby = new IntersectionObserver(entries => {
    for (const { target, isIntersecting } of entries) {
        const stage = target as HTMLElement

        if (isIntersecting) {
            waiting.add(stage)
        } else {
            waiting.delete(stage)
            release(stage)
        }
    }

    void showWaiting()
}, { rootMargin: LIVE_MARGIN })

const resized = new ResizeObserver(entries => {
    for (const { target } of entries) {
        const stage = target as HTMLElement
        const view = shown.get(stage)

        if (view) {
            avalonia!.Resize(view.id, stage.clientWidth, compact.matches)
        }
    }
})

/** Shows the examples of a page instead of those of the page before. */
export function openPage(main: HTMLElement) {
    nearby.disconnect()
    resized.disconnect()
    waiting.clear()
    ;[...shown.keys()].forEach(release)
    address = main.dataset['address']!
    showStatus(status)

    for (const stage of main.querySelectorAll<HTMLElement>('.stage')) {
        nearby.observe(stage)
        resized.observe(stage)
    }

    if (!started) {
        started = true
        start().catch(error => {
            console.error(error)
            showStatus('The live examples could not start. Reload the page to try again.')
        })
    }
}

export function setDark(value: boolean) {
    dark = value
    avalonia?.SetTheme(value)
}

async function start() {
    // The version keeps the browser from taking the file of an earlier deployment out of its cache.
    const { dotnet } = await import(/* @vite-ignore */ `${import.meta.env.BASE_URL.replace(/\/$/, '')}/_framework/dotnet.js?v=${import.meta.env.DOTNET_VERSION}`)
    const { getAssemblyExports, getConfig, runMain } = await dotnet.withResourceLoader(download).create()
    const assembly = getConfig().mainAssemblyName
    await runMain(assembly)
    const program = (await getAssemblyExports(assembly)).Tailwind.Avalonia.Sample.Browser.Program as Avalonia
    program.SetTheme(dark)
    avalonia = program
    void showWaiting()
}

let received = 0

// Loads the large files, to say how far the download is. Returning undefined leaves a file to .NET.
function download(type: string, _name: string, url: string, integrity: string) {
    return type === 'assembly' || type === 'dotnetwasm' ? fetch(url, { integrity }).then(countBytes) : undefined
}

function countBytes(response: Response) {
    if (!response.ok || !response.body) {
        return response
    }

    const counter = new TransformStream<Uint8Array<ArrayBuffer>, Uint8Array<ArrayBuffer>>({
        transform(chunk, controller) {
            received += chunk.byteLength
            showStatus(`Loading the live examples… ${(received / 1e6).toFixed(1)} MB`)
            controller.enqueue(chunk)
        },
    })
    return new Response(response.body.pipeThrough(counter), response)
}

function showStatus(text: string) {
    status = text

    for (const element of text ? document.querySelectorAll('.stage-status') : []) {
        element.textContent = text
    }
}

// One example per frame, the one closest to the middle of the window first, so that the page keeps responding.
async function showWaiting() {
    if (working || !avalonia) {
        return
    }

    working = true

    while (waiting.size > 0) {
        const stage = [...waiting].reduce((a, b) => (distance(b) < distance(a) ? b : a))
        waiting.delete(stage)

        if (stage.isConnected && !shown.has(stage)) {
            try {
                show(stage, avalonia)
            } catch (error) {
                console.error(error)
                const text = stage.querySelector('.stage-status')

                if (text) {
                    text.textContent = 'This example could not be shown.'
                }
            }
        }

        await new Promise(requestAnimationFrame)
    }

    working = false
}

function distance(stage: HTMLElement) {
    const { top, bottom } = stage.getBoundingClientRect()
    return Math.max(top - innerHeight / 2, innerHeight / 2 - bottom, 0)
}

function show(stage: HTMLElement, program: Avalonia) {
    const view = freeViews.pop() ?? { id: viewCount++, host: document.createElement('div') }
    const { id, host } = view
    const isNew = !host.className
    host.classList.add('view')
    host.classList.toggle('view-window', stage.dataset['usesWindow'] !== undefined)
    stage.append(host)

    if (isNew) {
        program.CreateView(id, host)
        keepPageScrolling(view, program)
        hoverOnTap(host)
    }

    shown.set(stage, view)
    program.Show(id, address, Number(stage.dataset['example']), stage.clientWidth, compact.matches, height => {
        stage.style.height = `${height}px`

        // The canvas still has the picture of the example before until Avalonia has drawn the new one.
        requestAnimationFrame(() => requestAnimationFrame(() => {
            if (shown.get(stage) === view) {
                host.classList.add('view-ready')
                stage.querySelector('.stage-status')?.remove()
            }
        }))
    })
}

function release(stage: HTMLElement) {
    const view = shown.get(stage)

    if (view) {
        shown.delete(stage)
        view.host.classList.remove('view-ready')
        avalonia!.Clear(view.id)
        view.host.remove()
        freeViews.push(view)
    }
}

// Avalonia takes every turn of the wheel over a view, which would stop the page there. The page gets the turns that
// nothing in the example can use.
function keepPageScrolling({ id, host }: View, program: Avalonia) {
    host.addEventListener('wheel', event => {
        const { left, top } = host.getBoundingClientRect()

        if (event.ctrlKey || !program.CanScroll(id, event.clientX - left, event.clientY - top, event.deltaX, event.deltaY)) {
            event.stopImmediatePropagation()
        }
    }, { capture: true, passive: true })
}

// A tap leaves the mouse where the finger was, as browsers do for :hover, so that hover: can be seen on a phone.
function hoverOnTap(host: HTMLElement) {
    let start: PointerEvent | undefined

    host.addEventListener('pointerdown', event => (start = event.pointerType === 'touch' ? event : undefined), { capture: true })
    host.addEventListener('pointerup', event => {
        if (start && event.target && Math.hypot(event.clientX - start.clientX, event.clientY - start.clientY) < 10) {
            const { target, offsetX, offsetY } = event
            // After Avalonia has finished with the finger.
            setTimeout(() => moveMouse(target, offsetX, offsetY))
            addEventListener('pointerdown', () => moveMouse(target, -1, -1), { capture: true, once: true })
        }
    }, { capture: true })
}

function moveMouse(target: EventTarget, offsetX: number, offsetY: number) {
    const move = new PointerEvent('pointermove', { bubbles: true, isPrimary: true, pointerId: 1, pointerType: 'mouse' })
    // Avalonia reads these. Chrome works them out from clientX and clientY, but wrongly on a high-density screen.
    Object.defineProperties(move, { offsetX: { value: offsetX }, offsetY: { value: offsetY } })
    target.dispatchEvent(move)
}
