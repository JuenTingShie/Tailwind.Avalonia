import { navigate } from 'astro:transitions/client'
import { findPages, type ClassesByPage } from './classSearch'

const menu = document.getElementById('menu')!
const sidebar = document.getElementById('sidebar')!
const search = document.getElementById('search') as HTMLInputElement
const noMatch = document.getElementById('no-match')!
const sections = [...sidebar.querySelectorAll<HTMLElement>('[data-section]')]
const links = [...sidebar.querySelectorAll<HTMLAnchorElement>('[data-address]')]

let classes: Promise<ClassesByPage> | undefined

export function startNavigation() {
    menu.addEventListener('click', () => setMenuOpen(!isMenuOpen()))
    document.getElementById('backdrop')!.addEventListener('click', () => setMenuOpen(false))
    sidebar.addEventListener('click', event => {
        const link = event.target instanceof Element && event.target.closest('a')

        if (!link || event.ctrlKey || event.metaKey || event.shiftKey) {
            return
        }

        setMenuOpen(false)

        if (link.getAttribute('aria-current') === 'page') {
            // Loading the open page again would only draw its examples a second time.
            event.preventDefault()
            scrollTo({ top: 0 })
        }
    })
    document.addEventListener('astro:after-swap', () => setMenuOpen(false))
    search.addEventListener('input', () => void filter())
    search.addEventListener('keydown', event => {
        const first = links.find(link => !link.parentElement!.hidden)

        if (event.key === 'Enter' && first) {
            setMenuOpen(false)
            void navigate(first.href)
        }
    })

    // Before Avalonia, which takes the keys while an example has the focus.
    addEventListener('keydown', event => {
        if (event.key.toLowerCase() === 'k' && (event.ctrlKey || event.metaKey)) {
            event.preventDefault()
            event.stopPropagation()
            setMenuOpen(true)
            search.focus()
            search.select()
        } else if (event.key === 'Escape' && document.activeElement === search && search.value) {
            search.value = ''
            void filter()
        } else if (event.key === 'Escape' && isMenuOpen()) {
            setMenuOpen(false)
            menu.focus()
        }
    }, { capture: true })
}

export function showOpenPage(address: string) {
    for (const link of links) {
        if (link.dataset['address'] === address) {
            link.setAttribute('aria-current', 'page')
            keepInView(link)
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

async function filter() {
    classes ??= fetch(`${import.meta.env.BASE_URL.replace(/\/$/, '')}/search.json`).then(response => response.json())
    const classesByPage = await classes.catch((): ClassesByPage => {
        classes = undefined
        return {}
    })
    const query = search.value.trim().toLowerCase()
    const withClass = query ? findPages(classesByPage, query) : new Set<string>()
    let found = false

    for (const section of sections) {
        const wholeSection = section.dataset['section']!.toLowerCase().includes(query)
        section.hidden = true

        for (const link of section.querySelectorAll('a')) {
            const visible = wholeSection || link.textContent.toLowerCase().includes(query) || withClass.has(link.dataset['address']!)
            link.parentElement!.hidden = !visible

            if (visible) {
                section.hidden = false
                found = true
            }
        }
    }

    noMatch.hidden = found
}
