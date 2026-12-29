import { navigate } from 'astro:transitions/client'
import { findPages, findPagesByWords, type SearchIndex } from './classSearch'

const menu = document.getElementById('menu')!
const sidebar = document.getElementById('sidebar')!
const openPageName = document.getElementById('open-page')!
const dialog = document.getElementById('search-dialog') as HTMLDialogElement
const search = document.getElementById('search') as HTMLInputElement
const results = document.getElementById('search-results')!
const noMatch = document.getElementById('no-match')!
const links = [...results.querySelectorAll('a')]

let index: Promise<SearchIndex> | undefined

export function startNavigation() {
    menu.addEventListener('click', () => setMenuOpen(!isMenuOpen()))
    document.getElementById('backdrop')!.addEventListener('click', () => setMenuOpen(false))
    sidebar.addEventListener('click', followLink)
    results.addEventListener('click', followLink)
    document.addEventListener('astro:after-swap', close)

    document.querySelector('.open-search')!.addEventListener('click', openSearch)
    // The dialog has no space of its own around its content, so this is a click beside it.
    dialog.addEventListener('click', event => event.target === dialog && dialog.close())
    search.addEventListener('input', () => void filter())
    dialog.addEventListener('keydown', event => {
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault()
            select(event.key === 'ArrowDown' ? 1 : -1)
        } else if (event.key === 'Enter' && event.target === search) {
            const link = selected()

            if (link) {
                close()
                void navigate(link.href)
            }
        }
    })

    // Before Avalonia, which takes the keys while an example has the focus.
    addEventListener('keydown', event => {
        if (event.key.toLowerCase() === 'k' && (event.ctrlKey || event.metaKey)) {
            event.preventDefault()
            event.stopPropagation()
            openSearch()
        } else if (event.key === 'Escape' && isMenuOpen()) {
            setMenuOpen(false)
            menu.focus()
        }
    }, { capture: true })
}

function followLink(event: MouseEvent) {
    const link = event.target instanceof Element && event.target.closest('a')

    if (!link || event.ctrlKey || event.metaKey || event.shiftKey) {
        return
    }

    close()

    if (link.pathname === location.pathname) {
        // Loading the open page again would only draw its examples a second time.
        event.preventDefault()
        scrollTo({ top: 0 })
    }
}

function close() {
    setMenuOpen(false)
    dialog.close()
}

export function showOpenPage(path: string) {
    openPageName.replaceChildren()

    for (const link of sidebar.querySelectorAll('a')) {
        if (link.pathname === path) {
            link.setAttribute('aria-current', 'page')
            keepInView(link)
            const page = links.find(({ pathname }) => pathname === path)
            openPageName.textContent = page ? `${page.dataset['section']} › ${page.dataset['title']}` : link.textContent.trim()
        } else {
            link.removeAttribute('aria-current')
        }
    }
}

function keepInView(link: HTMLElement) {
    const { top, bottom } = link.getBoundingClientRect()
    const area = sidebar.getBoundingClientRect()

    if (top < area.top || bottom > area.bottom) {
        sidebar.scrollTop += top - area.top - area.height / 2
    }
}

const isMenuOpen = () => document.body.classList.contains('menu-open')

function setMenuOpen(open: boolean) {
    document.body.classList.toggle('menu-open', open)
    menu.setAttribute('aria-expanded', String(open))
}

function openSearch() {
    if (!dialog.open) {
        setMenuOpen(false)
        search.value = ''
        dialog.showModal()
    }

    search.focus()
    void filter()
}

async function filter() {
    index ??= fetch(`${import.meta.env.BASE_URL.replace(/\/$/, '')}/search.json`).then(response => response.json())
    const { classes, words } = await index.catch((): SearchIndex => {
        index = undefined
        return { classes: {}, words: {} }
    })
    const query = search.value.trim().toLowerCase()
    let found = show(query, query ? findPages(classes, query) : new Set())

    if (!found) {
        found = show(query, findPagesByWords(words, query))
    }

    noMatch.hidden = found
    results.scrollTop = 0
    select(0)
}

/** Shows the pages with the text in their title or section, and some more. */
function show(query: string, more: Set<string>) {
    for (const link of links) {
        const { address, section } = link.dataset
        link.parentElement!.hidden = !link.textContent.toLowerCase().includes(query) && !section!.toLowerCase().includes(query) && !more.has(address!)
    }

    return shown().length > 0
}

const shown = () => links.filter(link => !link.parentElement!.hidden)
const selected = () => links.find(link => link.ariaSelected === 'true')

/** Moves the mark that Enter follows, or puts it on the first page with 0. */
function select(step: number) {
    const pages = shown()
    const next = step === 0 ? 0 : Math.min(Math.max(pages.indexOf(selected()!) + step, 0), pages.length - 1)

    for (const link of links) {
        link.ariaSelected = String(link === pages[next])
    }

    if (step !== 0) {
        pages[next]?.scrollIntoView({ block: 'nearest' })
    }
}
