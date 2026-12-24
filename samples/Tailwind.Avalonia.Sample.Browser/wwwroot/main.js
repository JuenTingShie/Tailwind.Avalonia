import { dotnet } from './_framework/dotnet.js'

const isBrowser = globalThis.window !== undefined
const splash = isBrowser ? globalThis.document.querySelector('.tailwind-avalonia-splash') : null
const splashProgress = splash?.querySelector('.tailwind-avalonia-splash__progress')
const splashStatus = splash?.querySelector('.tailwind-avalonia-splash__status')
const splashContainer = isBrowser ? globalThis.document.getElementById('out') : null

if (!isBrowser) {
    throw new Error('Expected Tailwind.Avalonia.Sample.Browser to run in a browser environment.')
}

function nextFrame() {
    return new Promise(resolve => globalThis.requestAnimationFrame(() => resolve()))
}

function hideSplash() {
    if (!splash || splash.classList.contains('tailwind-avalonia-splash--hidden')) {
        return
    }

    splash.classList.add('tailwind-avalonia-splash--hidden')
    splash.addEventListener('transitionend', () => splash.remove(), { once: true })
    globalThis.setTimeout(() => splash.remove(), 300)
}

function showStartupError(error) {
    const splashElement = ensureSplash()
    if (!splashElement) {
        return
    }

    const titleElement = splashElement.querySelector('.tailwind-avalonia-splash__title')
    const bodyElement = splashElement.querySelector('.tailwind-avalonia-splash__body')

    splashElement.classList.remove('tailwind-avalonia-splash--hidden')
    splashElement.classList.add('tailwind-avalonia-splash--error')

    if (titleElement) {
        titleElement.textContent = 'Browser sample failed to start'
    }

    if (bodyElement) {
        const message = error instanceof Error
            ? [error.message, error.stack].filter(Boolean).join('\n\n')
            : String(error)
        bodyElement.textContent = message
    }
}

function ensureSplash() {
    if (!splashContainer) {
        return null
    }

    const currentSplash = splashContainer.querySelector('.tailwind-avalonia-splash')
    if (currentSplash) {
        return currentSplash
    }

    const restoredSplash = globalThis.document.createElement('div')
    restoredSplash.className = 'tailwind-avalonia-splash tailwind-avalonia-splash--error'
    restoredSplash.innerHTML = `
        <p class="tailwind-avalonia-splash__eyebrow">Tailwind.Avalonia</p>
        <h1 class="tailwind-avalonia-splash__title">Browser sample failed to start</h1>
        <p class="tailwind-avalonia-splash__body"></p>
    `

    splashContainer.appendChild(restoredSplash)
    return restoredSplash
}

globalThis.addEventListener('error', event => {
    showStartupError(event.error ?? event.message ?? 'Unknown browser startup error.')
})

globalThis.addEventListener('unhandledrejection', event => {
    showStartupError(event.reason ?? 'Unhandled promise rejection during browser startup.')
})

async function waitForCanvas(container) {
    if (!container) {
        return
    }

    const timeoutAt = (globalThis.performance?.now() ?? 0) + 15000

    while (!container.querySelector('canvas') && !container.querySelector('.avalonia-native-host')) {
        if ((globalThis.performance?.now() ?? timeoutAt) >= timeoutAt) {
            break
        }

        await nextFrame()
    }

    await nextFrame()
    await nextFrame()
}

// The site sends compressed files, so their real sizes are unknown up front: the bar counts finished files and the
// text counts the bytes that arrived, which also moves during the largest file.
const filesToDownload = new Map()
let finishedFiles = 0
let receivedBytes = 0

function listDownloads({ resources }) {
    for (const file of [...resources.wasmNative, ...(resources.coreAssembly ?? []), ...resources.assembly]) {
        filesToDownload.set(file.name, file)
    }
}

function showProgress() {
    if (!splashProgress || !splashStatus) {
        return
    }

    splashProgress.max = filesToDownload.size
    splashProgress.value = finishedFiles
    splashStatus.textContent = finishedFiles < filesToDownload.size
        ? `Downloading… ${(receivedBytes / 1e6).toFixed(1)} MB`
        : 'Starting…'
}

// Returning undefined leaves a file to the .NET loader.
function downloadWithProgress(type, name, url, integrity) {
    const file = filesToDownload.get(name)
    return file && fetch(url, { integrity, cache: file.cache ?? 'no-cache' }).then(countBytes)
}

function countBytes(response) {
    if (!response.ok || !response.body) {
        return response
    }

    const counter = new TransformStream({
        transform(chunk, controller) {
            receivedBytes += chunk.byteLength
            showProgress()
            controller.enqueue(chunk)
        },
        flush() {
            finishedFiles++
            showProgress()
        },
    })

    return new Response(response.body.pipeThrough(counter), response)
}

const BOOT_TIMEOUT_MS = 60000

function withTimeout(promise, ms, message) {
    let timer
    const timeout = new Promise((_, reject) => {
        timer = globalThis.setTimeout(() => reject(new Error(message)), ms)
    })

    return Promise.race([promise, timeout]).finally(() => globalThis.clearTimeout(timer))
}

try {
    const dotnetRuntime = await withTimeout(
        dotnet
            .withDiagnosticTracing(false)
            .withApplicationArgumentsFromQuery()
            .withModuleConfig({ onConfigLoaded: listDownloads })
            .withResourceLoader(downloadWithProgress)
            .create(),
        BOOT_TIMEOUT_MS,
        `Timed out after ${BOOT_TIMEOUT_MS / 1000}s starting the .NET WebAssembly runtime. Check your network connection and reload the page.`
    )

    const config = dotnetRuntime.getConfig()
    const runMainPromise = dotnetRuntime.runMain(config.mainAssemblyName, [globalThis.location.href])

    await waitForCanvas(globalThis.document.getElementById('out'))
    hideSplash()

    await runMainPromise
} catch (error) {
    showStartupError(error)
    throw error
}