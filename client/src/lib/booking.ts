import type { Lang } from '../i18n'
import { SHOP_TZ } from './time'

export type Step = 1 | 2 | 3 | 4

/** Booking choices live in the URL: /book?service=skin-fade&barber=any&date=2026-12-04&time=10:30 */
export type BookingParams = { service?: string; barber?: string; date?: string; time?: string }

const KEYS = ['service', 'barber', 'date', 'time'] as const
const DATE = /^\d{4}-\d{2}-\d{2}$/
const TIME = /^\d{2}:\d{2}$/

export function readParams(sp: URLSearchParams): BookingParams {
  const get = (k: string) => sp.get(k)?.trim() || undefined
  const date = get('date')
  const time = get('time')
  return {
    service: get('service'),
    barber: get('barber'),
    date: date && DATE.test(date) ? date : undefined,
    time: time && TIME.test(time) ? time : undefined,
  }
}

/**
 * New params after a choice. Changing an earlier choice clears the later ones
 * (a new service may not be offered by the barber; a new day has other times).
 */
export function withChoice(current: BookingParams, key: keyof BookingParams, value: string | undefined): URLSearchParams {
  const next: BookingParams = {}
  for (const k of KEYS) {
    if (k === key) {
      next[k] = value
      break
    }
    next[k] = current[k]
  }
  const sp = new URLSearchParams()
  for (const k of KEYS) if (next[k]) sp.set(k, next[k]!)
  return sp
}

/** Params that keep everything before `step` (used by "change" links and the step list). */
export function upToStep(current: BookingParams, step: Step): URLSearchParams {
  const keep: Record<Step, (keyof BookingParams)[]> = { 1: [], 2: ['service'], 3: ['service', 'barber'], 4: ['service', 'barber', 'date', 'time'] }
  const sp = new URLSearchParams()
  for (const k of keep[step]) if (current[k]) sp.set(k, current[k]!)
  return sp
}

/** "?service=…&time=10:30": keeps the colon readable in links people may copy and share. */
export const toSearch = (sp: URLSearchParams) => {
  const qs = sp.toString().replace(/%3A/g, ':')
  return qs ? `?${qs}` : ''
}

export function currentStep(p: BookingParams, known: { service?: boolean; barber?: boolean } = {}): Step {
  if (!p.service || known.service === false) return 1
  if (!p.barber || known.barber === false) return 2
  if (!p.date || !p.time) return 3
  return 4
}

const locale = (lang: Lang) => (lang === 'sv' ? 'sv-SE' : 'en-GB')
export const capitalize = (s: string) => s.charAt(0).toLocaleUpperCase() + s.slice(1)

/** "2026-12-04" → { weekday: "Fri", day: "4", month: "Dec" }. A calendar date, so no time-zone shift. */
export function dayParts(date: string, lang: Lang) {
  const at = new Date(`${date}T12:00:00Z`)
  const f = (o: Intl.DateTimeFormatOptions) => new Intl.DateTimeFormat(locale(lang), { timeZone: 'UTC', ...o }).format(at)
  return {
    weekday: capitalize(f({ weekday: 'short' }).replace('.', '')),
    day: f({ day: 'numeric' }),
    month: capitalize(f({ month: 'short' }).replace('.', '')),
  }
}

/** "2026-12-04" → "Friday 4 December" / "Fredag 4 december". */
export function longDate(date: string, lang: Lang) {
  const at = new Date(`${date}T12:00:00Z`)
  return capitalize(new Intl.DateTimeFormat(locale(lang), { timeZone: 'UTC', weekday: 'long', day: 'numeric', month: 'long' }).format(at))
}

/** An instant from the API → "Friday 4 December · 10:30", always in the shop's time zone. */
export function formatWhen(iso: string, lang: Lang) {
  const at = new Date(iso)
  const day = new Intl.DateTimeFormat(locale(lang), { timeZone: SHOP_TZ, weekday: 'long', day: 'numeric', month: 'long' }).format(at)
  const time = new Intl.DateTimeFormat('en-GB', { timeZone: SHOP_TZ, hour: '2-digit', minute: '2-digit', hourCycle: 'h23' }).format(at)
  return `${capitalize(day)} · ${time}`
}

export const formatPrice = (sek: number, lang: Lang) => `${new Intl.NumberFormat(locale(lang)).format(sek)} kr`
