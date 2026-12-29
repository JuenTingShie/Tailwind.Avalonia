/** Copies text, and tells on the button for a moment how it went. */
export async function copyText(button: HTMLElement, text: string) {
    const label = button.dataset['label'] ??= button.textContent.trim()

    try {
        await navigator.clipboard.writeText(text)
        button.textContent = 'Copied'
    } catch {
        button.textContent = 'Failed'
    }

    setTimeout(() => (button.textContent = label), 1500)
}
