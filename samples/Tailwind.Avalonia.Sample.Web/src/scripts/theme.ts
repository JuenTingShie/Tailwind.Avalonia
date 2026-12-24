import { setDark } from './examples'

// The choice of the reader is in localStorage; without one the site follows the system.

const systemDark = matchMedia('(prefers-color-scheme: dark)')

function apply() {
    const theme = localStorage.getItem('theme') ?? (systemDark.matches ? 'dark' : 'light')
    document.documentElement.dataset['theme'] = theme
    setDark(theme === 'dark')
}

export function startTheme() {
    const options = document.getElementById('theme')!
    const chosen = localStorage.getItem('theme') ?? 'system'
    options.querySelector<HTMLInputElement>(`[value="${chosen}"]`)!.checked = true

    options.addEventListener('change', event => {
        const { value } = event.target as HTMLInputElement

        if (value === 'system') {
            localStorage.removeItem('theme')
        } else {
            localStorage.setItem('theme', value)
        }

        apply()
    })
    systemDark.addEventListener('change', apply)
    apply()
}

/** Carries the theme over to the document of the next page. */
export function keepTheme(root: HTMLElement) {
    root.dataset['theme'] = document.documentElement.dataset['theme']!
}
