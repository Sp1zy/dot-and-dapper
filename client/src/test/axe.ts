import axe from 'axe-core'

/**
 * Runs axe-core on the rendered page. Colour contrast is skipped because jsdom can't compute
 * styles; it is checked in a real browser instead (see README → Accessibility).
 */
export async function axeViolations(root: Element = document.body) {
  const result = await axe.run(root, {
    rules: { 'color-contrast': { enabled: false } },
    resultTypes: ['violations'],
  })
  return result.violations.map(v => `${v.id}: ${v.nodes.map(n => n.target.join(' ')).join(', ')}`)
}
