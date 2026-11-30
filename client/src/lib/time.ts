import type { OpeningHours, Weekday } from '../api/types'
import type { Lang } from '../i18n'

export const SHOP_TZ = 'Europe/Stockholm'
export const WEEK: Weekday[] = ['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday']

/** Weekday, "HH:mm" and "YYYY-MM-DD" for an instant, as seen in the shop's time zone. */
export function shopParts(at: Date): { day: Weekday; time: string; date: string } {
  const parts = Object.fromEntries(
    new Intl.DateTimeFormat('en-GB', {
      timeZone: SHOP_TZ, weekday: 'long', year: 'numeric', month: '2-digit', day: '2-digit',
      hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
    }).formatToParts(at).map(p => [p.type, p.value]),
  )
  return {
    day: parts.weekday.toLowerCase() as Weekday,
    time: `${parts.hour}:${parts.minute}`,
    date: `${parts.year}-${parts.month}-${parts.day}`,
  }
}

export type OpenStatus =
  | { open: true; until: string }
  | { open: false; opensIn: number; day: Weekday; at: string } // opensIn: 0 = later today, 1 = tomorrow…

/** Is the shop open right now, and if not, when does it next open? */
export function getOpenStatus(hours: OpeningHours[], now: Date): OpenStatus | null {
  const byDay = new Map(hours.map(h => [h.day, h]))
  const { day, time } = shopParts(now)
  const today = byDay.get(day)
  if (today?.open && today.close && time >= today.open && time < today.close) return { open: true, until: today.close }

  const start = WEEK.indexOf(day)
  for (let offset = 0; offset < 8; offset++) {
    const d = WEEK[(start + offset) % 7]
    const h = byDay.get(d)
    if (!h?.open) continue
    if (offset === 0 && time >= h.open) continue // already past opening today
    return { open: false, opensIn: offset, day: d, at: h.open }
  }
  return null
}

export type HoursGroup = { from: Weekday; to: Weekday; open: string | null; close: string | null }

/** Collapse consecutive days with identical hours: Mon–Fri 09–19, Sat 10–16, Sun closed. */
export function groupHours(hours: OpeningHours[]): HoursGroup[] {
  const sorted = WEEK.map(d => hours.find(h => h.day === d) ?? { day: d, open: null, close: null })
  const groups: HoursGroup[] = []
  for (const h of sorted) {
    const last = groups.at(-1)
    if (last && last.open === h.open && last.close === h.close) last.to = h.day
    else groups.push({ from: h.day, to: h.day, open: h.open, close: h.close })
  }
  return groups
}

/** "09:00" → "09" for the compact hours ticket; keeps minutes when they aren't :00. */
export const shortTime = (t: string) => (t.endsWith(':00') ? t.slice(0, 2) : t)

export type NextFreeLabel = { kind: 'today' | 'tomorrow'; time: string } | { kind: 'date'; date: string; time: string }

/** Describe a barber's next free time relative to now, in shop time. */
export function describeNextFree(iso: string, now: Date, lang: Lang): NextFreeLabel {
  const at = new Date(iso)
  const target = shopParts(at)
  const today = shopParts(now).date
  const tomorrow = shopParts(new Date(now.getTime() + 24 * 3600 * 1000)).date
  if (target.date === today) return { kind: 'today', time: target.time }
  if (target.date === tomorrow) return { kind: 'tomorrow', time: target.time }
  const date = new Intl.DateTimeFormat(lang === 'sv' ? 'sv-SE' : 'en-GB', {
    timeZone: SHOP_TZ, weekday: 'short', day: 'numeric', month: 'short',
  }).format(at)
  return { kind: 'date', date, time: target.time }
}
