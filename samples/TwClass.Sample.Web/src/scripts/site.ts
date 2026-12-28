import { openPage } from './examples'
import { keepTheme, startTheme } from './theme'
import { startNavigation, showOpenPage } from './navigation'
import { followContents } from './contents'

// This module runs once. Later pages replace the content of the document, while .NET and everything here keep running.

startTheme()
startNavigation()

document.addEventListener('astro:before-swap', event => {
    // Nothing is animated, and until a transition ends the browser ignores every click. Skipping it rejects ready.
    event.viewTransition.ready.catch(() => {})
    event.viewTransition.skipTransition()

    const root = event.newDocument.documentElement
    keepTheme(root)
    // Avalonia keeps the safe area of the screen in variables on this element and fails without them.
    root.style.cssText = document.documentElement.style.cssText
})

document.addEventListener('astro:page-load', () => {
    const main = document.querySelector('main')!
    showOpenPage(location.pathname)
    openPage(main)
    followContents()
})

document.addEventListener('click', event => {
    if (!(event.target instanceof Element)) {
        return
    }

    const copy = event.target.closest<HTMLElement>('.copy')

    if (copy) {
        void copyCode(copy)
    }

    const showAll = event.target.closest<HTMLElement>('.show-all')

    if (showAll) {
        const table = showAll.closest<HTMLElement>('.utilities')!
        const expand = table.dataset['collapsed'] === 'true'
        table.dataset['collapsed'] = String(!expand)
        showAll.setAttribute('aria-expanded', String(expand))
        showAll.textContent = expand ? 'Show less' : showAll.dataset['label']!
    }
})

async function copyCode(button: HTMLElement) {
    const label = button.dataset['label'] ??= button.textContent.trim()
    const code = button.closest('.code')!.querySelector('code')!

    try {
        await navigator.clipboard.writeText(code.textContent)
        button.textContent = 'Copied'
    } catch {
        button.textContent = 'Failed'
    }

    setTimeout(() => (button.textContent = label), 1500)
}
