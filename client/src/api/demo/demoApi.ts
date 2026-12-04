import type { AvailableTime, Barber, Booking, CreateBookingRequest, CreateBookingResponse, DaySummary, Service, Shop, Weekday } from '../types'
import { BARBERS, RULES, SERVICES, SHOP, type DemoBarber, type DemoService } from './data'

/**
 * A browser-only stand-in for the ASP.NET Core API, used by the public demo build (VITE_DEMO=true).
 * Same data, same availability rules (15-min slots, whole service must fit, 2 h lead time, 30 days ahead,
 * no double bookings, 24 h cancellation). Bookings are kept in this browser's localStorage only, and some
 * times are pre-filled as "taken" so the calendar looks like a real, busy shop.
 */

export type DemoResponse = { status: number; body: unknown }
type StoredBooking = Omit<Booking, 'canCancel' | 'cancelDeadline' | 'service' | 'barber'> & {
  serviceId: string; barberId: string; token: string; slots: number[]
}

const STORE = 'dd-demo-bookings'
const SLOT_MS = RULES.slotMinutes * 60_000
const WEEK: Weekday[] = ['sunday', 'monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday']

// ---------- time-zone helpers (shop time = Europe/Stockholm) ----------

const partsFmt = new Intl.DateTimeFormat('en-GB', {
  timeZone: SHOP.timeZone, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23',
})
function zoned(ms: number) {
  const p = Object.fromEntries(partsFmt.formatToParts(new Date(ms)).map(x => [x.type, x.value]))
  return { date: `${p.year}-${p.month}-${p.day}`, time: `${p.hour}:${p.minute}`, asUtc: Date.UTC(+p.year, +p.month - 1, +p.day, +p.hour, +p.minute, +p.second) }
}
const offsetMs = (ms: number) => zoned(ms).asUtc - Math.floor(ms / 1000) * 1000

/** Shop-local "2026-12-04" + "10:30" → UTC epoch ms. */
export function localToUtc(date: string, time: string) {
  const [y, m, d] = date.split('-').map(Number)
  const [h, min] = time.split(':').map(Number)
  const guess = Date.UTC(y, m - 1, d, h, min)
  let ms = guess - offsetMs(guess)
  ms = guess - offsetMs(ms) // second pass settles DST edges
  return ms
}

/** UTC ms → "2026-12-04T10:30:00+01:00" (what the real API returns). */
export function toLocalIso(ms: number) {
  const off = Math.round(offsetMs(ms) / 60_000)
  const z = zoned(ms)
  const sign = off >= 0 ? '+' : '-'
  const hh = String(Math.floor(Math.abs(off) / 60)).padStart(2, '0')
  const mm = String(Math.abs(off) % 60).padStart(2, '0')
  return `${z.date}T${z.time}:00${sign}${hh}:${mm}`
}

const addDays = (date: string, n: number) => {
  const d = new Date(`${date}T12:00:00Z`)
  d.setUTCDate(d.getUTCDate() + n)
  return d.toISOString().slice(0, 10)
}
const weekday = (date: string) => WEEK[new Date(`${date}T12:00:00Z`).getUTCDay()]

// ---------- storage ----------

function load(): StoredBooking[] {
  try {
    return JSON.parse(localStorage.getItem(STORE) ?? '[]') as StoredBooking[]
  } catch {
    return []
  }
}
const save = (all: StoredBooking[]) => localStorage.setItem(STORE, JSON.stringify(all))

/** Deterministic "other customers": about a third of slots are busy, in blocks, the same for every visitor. */
function seededTaken(barberId: string, slotMs: number) {
  const block = Math.floor(slotMs / (3 * SLOT_MS)) // 45-minute blocks
  let h = 2166136261
  for (const c of `${barberId}:${block}`) h = Math.imul(h ^ c.charCodeAt(0), 16777619)
  return (h >>> 0) % 100 < 32
}

function takenSet(barberId: string) {
  const taken = new Set<number>()
  for (const b of load()) if (b.barberId === barberId && b.status === 'confirmed') b.slots.forEach(s => taken.add(s))
  return taken
}

// ---------- availability ----------

function freeTimes(service: DemoService, barbers: DemoBarber[], date: string, now: number): AvailableTime[] {
  const today = zoned(now).date
  if (date < today || date > addDays(today, RULES.maxDaysAhead)) return []
  const need = Math.ceil(service.minutes / RULES.slotMinutes)
  const earliest = now + RULES.minLeadMinutes * 60_000
  const byStart = new Map<number, string[]>()

  for (const b of barbers) {
    const taken = takenSet(b.id)
    for (const [from, to] of b.hours[weekday(date)] ?? []) {
      const end = localToUtc(date, to)
      for (let start = localToUtc(date, from); start + need * SLOT_MS <= end; start += SLOT_MS) {
        if (start < earliest) continue
        let free = true
        for (let i = 0; i < need && free; i++) {
          const s = start + i * SLOT_MS
          if (taken.has(s) || seededTaken(b.id, s)) free = false
        }
        if (free) byStart.set(start, [...(byStart.get(start) ?? []), b.id])
      }
    }
  }
  return [...byStart.entries()].sort((a, b) => a[0] - b[0]).map(([ms, ids]) => ({
    start: toLocalIso(ms), time: zoned(ms).time, barbers: ids.sort(),
  }))
}

// ---------- request handling ----------

const ok = (body: unknown, status = 200): DemoResponse => ({ status, body })
const problem = (status: number, title: string, detail?: string, errors?: Record<string, string[]>): DemoResponse =>
  ({ status, body: { status, title, detail, errors } })

function resolve(serviceId?: string, barberId?: string) {
  const service = SERVICES.find(s => s.id === serviceId)
  if (!service) return { error: problem(404, 'Not found', `Unknown service '${serviceId}'.`) }
  const any = !barberId || barberId === 'any'
  const barbers = BARBERS.filter(b => b.services.includes(service.id) && (any || b.id === barberId))
  if (!any && barbers.length === 0) {
    return { error: BARBERS.some(b => b.id === barberId)
      ? problem(400, 'Validation', undefined, { barberId: [`'${barberId}' doesn't offer '${serviceId}'.`] })
      : problem(404, 'Not found', `Unknown barber '${barberId}'.`) }
  }
  return { service, barbers, any }
}

function normalizePhone(input: string) {
  let s = input.replace(/[\s\-().]/g, '')
  if (s.startsWith('00')) s = `+${s.slice(2)}`
  else if (s.startsWith('0')) s = `+46${s.slice(1)}`
  return /^\+[1-9]\d{7,14}$/.test(s) ? s : null
}

const code = () => {
  const abc = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789'
  return `DD-${Array.from(crypto.getRandomValues(new Uint8Array(5)), n => abc[n % abc.length]).join('')}`
}
const token = () => btoa(String.fromCharCode(...crypto.getRandomValues(new Uint8Array(24)))).replace(/[+/=]/g, c => ({ '+': '-', '/': '_', '=': '' })[c]!)

function toDto(b: StoredBooking, lang: string, now: number): Booking {
  const service = SERVICES.find(s => s.id === b.serviceId)!
  const barber = BARBERS.find(x => x.id === b.barberId)!
  const deadline = new Date(b.start).getTime() - RULES.cancelHours * 3600_000
  const { token: _t, slots: _s, serviceId: _si, barberId: _bi, ...rest } = b
  return {
    ...rest,
    service: { id: service.id, name: lang === 'sv' ? service.sv : service.en, durationMinutes: service.minutes },
    barber: { id: barber.id, name: barber.name },
    canCancel: b.status === 'confirmed' && now < deadline,
    cancelDeadline: toLocalIso(deadline),
  }
}

export function handle(method: string, path: string, params: Record<string, string | undefined>, body: unknown, now = Date.now()): DemoResponse {
  const lang = params.lang === 'sv' ? 'sv' : 'en'

  if (method === 'GET' && path === '/api/health') return ok({ status: 'ok', service: 'demo', time: new Date(now).toISOString() })

  if (method === 'GET' && path === '/api/shop') {
    const shop: Shop = {
      name: SHOP.name, timeZone: SHOP.timeZone,
      openingHours: (['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday', 'sunday'] as Weekday[])
        .map(day => ({ day, open: SHOP.hours[day]?.[0] ?? null, close: SHOP.hours[day]?.[1] ?? null })),
    }
    return ok(shop)
  }

  if (method === 'GET' && path === '/api/services') {
    return ok(SERVICES.map<Service>(s => ({
      id: s.id, name: lang === 'sv' ? s.sv : s.en, description: lang === 'sv' ? s.descSv : s.descEn, durationMinutes: s.minutes, priceSek: s.price,
    })))
  }

  if (method === 'GET' && path === '/api/barbers') {
    const service = params.serviceId ? SERVICES.find(s => s.id === params.serviceId) : undefined
    if (params.serviceId && !service) return problem(404, 'Not found', `Unknown service '${params.serviceId}'.`)
    const today = zoned(now).date
    return ok(BARBERS.filter(b => !service || b.services.includes(service.id)).map<Barber>(b => {
      const svc = service ?? SERVICES.filter(s => b.services.includes(s.id)).sort((x, y) => x.minutes - y.minutes)[0]
      let next: string | null = null
      for (let i = 0; i < 14 && !next; i++) next = freeTimes(svc, [b], addDays(today, i), now)[0]?.start ?? null
      return {
        id: b.id, name: b.name, initial: b.initial, color: b.color, tagline: lang === 'sv' ? b.taglineSv : b.taglineEn,
        services: SERVICES.filter(s => b.services.includes(s.id)).map(s => s.id), nextFree: next,
      }
    }))
  }

  if (method === 'GET' && path === '/api/availability') {
    const r = resolve(params.serviceId, params.barberId)
    if (r.error) return r.error
    const date = params.date ?? ''
    if (!/^\d{4}-\d{2}-\d{2}$/.test(date)) return problem(400, 'Validation', undefined, { date: ['Required, format yyyy-MM-dd.'] })
    return ok({ date, serviceId: r.service.id, barberId: r.any ? null : params.barberId, times: freeTimes(r.service, r.barbers, date, now) })
  }

  if (method === 'GET' && path === '/api/availability/days') {
    const r = resolve(params.serviceId, params.barberId)
    if (r.error) return r.error
    const today = zoned(now).date
    const days: DaySummary[] = Array.from({ length: RULES.maxDaysAhead + 1 }, (_, i) => {
      const date = addDays(today, i)
      return { date, freeTimes: freeTimes(r.service, r.barbers, date, now).length }
    })
    return ok({ serviceId: r.service.id, barberId: r.any ? null : params.barberId, days })
  }

  if (method === 'POST' && path === '/api/bookings') {
    const req = body as Partial<CreateBookingRequest>
    const errors: Record<string, string[]> = {}
    const name = (req.customerName ?? '').trim()
    if (name.length < 2 || name.length > 100) errors.customerName = ['Enter your name (2–100 characters).']
    const phone = normalizePhone(req.phone ?? '')
    if (!phone) errors.phone = ['Enter a valid phone number.']
    const email = req.email?.trim() || null
    if (email && !/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email)) errors.email = ['Enter a valid email address.']
    if (!req.start) errors.start = ['Required.']
    if (Object.keys(errors).length) return problem(400, 'One or more validation errors occurred.', undefined, errors)

    const r = resolve(req.serviceId, req.barberId)
    if (r.error) return r.error
    const startMs = new Date(req.start!).getTime()
    const date = zoned(startMs).date
    const slot = freeTimes(r.service, r.barbers, date, now).find(t => new Date(t.start).getTime() === startMs)
    if (!slot) return problem(409, 'Time just taken', 'Someone just booked that time. Please pick another.')

    // "Any barber" → whoever has the fewest bookings that day.
    const all = load()
    const load_ = (id: string) => all.filter(b => b.barberId === id && b.status === 'confirmed' && b.start.startsWith(date)).length
    const barberId = [...slot.barbers].sort((a, b) => load_(a) - load_(b))[0]
    const need = Math.ceil(r.service.minutes / RULES.slotMinutes)
    const stored: StoredBooking = {
      code: code(), status: 'confirmed', serviceId: r.service.id, barberId,
      start: toLocalIso(startMs), end: toLocalIso(startMs + r.service.minutes * 60_000), priceSek: r.service.price,
      customerName: name, phone: phone!, email, language: req.language === 'sv' ? 'sv' : 'en',
      token: token(), slots: Array.from({ length: need }, (_, i) => startMs + i * SLOT_MS),
    }
    save([...all, stored])
    const res: CreateBookingResponse = {
      booking: toDto(stored, stored.language, now), manageToken: stored.token,
      managePath: `/booking/${stored.code}?token=${encodeURIComponent(stored.token)}`,
    }
    return ok(res, 201)
  }

  const m = /^\/api\/bookings\/([^/]+)$/.exec(path)
  if (m && (method === 'GET' || method === 'DELETE')) {
    const all = load()
    const b = all.find(x => x.code === decodeURIComponent(m[1]) && x.token === params.token)
    if (!b) return problem(404, 'Not found', 'No booking with that code and token.')
    if (method === 'GET') return ok(toDto(b, params.lang ?? b.language, now))
    if (b.status === 'confirmed') {
      if (!toDto(b, b.language, now).canCancel) return problem(409, 'Too late to cancel', 'Online cancellation closes 24 hours before your appointment.')
      b.status = 'cancelled'
      save(all)
    }
    return ok(toDto(b, b.language, now))
  }

  return problem(404, 'Not found')
}
