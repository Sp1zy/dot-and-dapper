import { useEffect, useState } from 'react'

const KEY = 'dd-motion'

/**
 * The barber poles spin forever, so there's a visible way to stop them (WCAG 2.2.2), on top of the
 * prefers-reduced-motion media query that already turns all animation off. The choice is remembered.
 */
export function useMotionPaused() {
  const [paused, setPaused] = useState(() => typeof localStorage !== 'undefined' && localStorage.getItem(KEY) === 'off')
  useEffect(() => {
    document.documentElement.classList.toggle('motion-off', paused)
    localStorage.setItem(KEY, paused ? 'off' : 'on')
  }, [paused])
  return [paused, setPaused] as const
}
