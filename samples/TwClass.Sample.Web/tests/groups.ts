/**
 * The sections of the site whose examples are tested together. The workflow "Test" runs each group on a computer of its own,
 * so the groups should take about the same time.
 */
export const groups: Record<string, string[]> = {
    layout: ['core-concepts', 'layout', 'flexbox-grid'],
    text: ['getting-started', 'base-styles', 'spacing', 'sizing', 'typography', 'backgrounds', 'tables', 'svg', 'accessibility', 'examples'],
    effects: ['borders', 'effects', 'filters', 'transitions-animation', 'transforms', 'interactivity'],
}
