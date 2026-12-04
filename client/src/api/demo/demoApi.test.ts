import { beforeEach, describe, expect, it } from 'vitest'
import type { AvailableTime, Booking, CreateBookingResponse, DaysResponse } from '../types'
import { handle, localToUtc, toLocalIso } from './demoApi'

// Monday 7 Dec 2026, 08:00 in Malmö
const NOW = Date.parse('2026-12-07T07:00:00Z')
const get = (path: string, params: Record<string, string> = {}) => handle('GET', path, params, undefined, NOW)
const times = (barberId: string, date: string, serviceId = 'skin-fade') =>
  (get('/api/availability', { serviceId, barberId, date }).body as { times: AvailableTime[] }).times

describe('demo API (browser-only stand-in for the real API)', () => {
  beforeEach(() => localStorage.clear())

  it('converts shop time correctly across summer and winter time', () => {
    expect(toLocalIso(localToUtc('2026-12-07', '10:30'))).toBe('2026-12-07T10:30:00+01:00')
    expect(toLocalIso(localToUtc('2026-07-01', '10:30'))).toBe('2026-07-01T10:30:00+02:00')
  })

  it('only offers times inside working hours, 2 h ahead, where the whole service fits', () => {
    const vinnie = times('vinnie', '2026-12-07')
    expect(vinnie.length).toBeGreaterThan(0)
    for (const t of vinnie) {
      expect(t.time >= '10:00').toBe(true) // 08:00 now + 2 h lead
      const [h, m] = t.time.split(':').map(Number)
      const end = h * 60 + m + 50
      const inMorning = h * 60 + m >= 9 * 60 && end <= 12 * 60
      const inAfternoon = h * 60 + m >= 13 * 60 && end <= 17 * 60
      expect(inMorning || inAfternoon).toBe(true)
    }
    expect(times('sofia', '2026-12-07')).toEqual([]) // Sofia doesn't work Mondays
    expect(times('vinnie', '2026-12-06')).toEqual([]) // in the past
  })

  it('greys out Sundays in the day list', () => {
    const days = (get('/api/availability/days', { serviceId: 'skin-fade', barberId: 'any' }).body as DaysResponse).days
    expect(days).toHaveLength(31)
    expect(days.find(d => d.date === '2026-12-13')?.freeTimes).toBe(0)
  })

  it('books, blocks the time for others, and cancels', () => {
    const slot = times('vinnie', '2026-12-09')[0]
    const req = { serviceId: 'skin-fade', barberId: 'vinnie', start: slot.start, customerName: 'Sara Ek', phone: '070-123 45 67', language: 'en' }

    const created = handle('POST', '/api/bookings', {}, req, NOW)
    expect(created.status).toBe(201)
    const { booking, manageToken } = created.body as CreateBookingResponse
    expect(booking.phone).toBe('+46701234567')
    expect(times('vinnie', '2026-12-09').some(t => t.start === slot.start)).toBe(false)

    expect(handle('POST', '/api/bookings', {}, req, NOW).status).toBe(409) // no double booking
    expect(get(`/api/bookings/${booking.code}`, { token: 'wrong' }).status).toBe(404)

    const cancelled = handle('DELETE', `/api/bookings/${booking.code}`, { token: manageToken }, undefined, NOW)
    expect((cancelled.body as Booking).status).toBe('cancelled')
    expect(times('vinnie', '2026-12-09').some(t => t.start === slot.start)).toBe(true)
  })

  it('validates input like the real API', () => {
    const res = handle('POST', '/api/bookings', {}, { serviceId: 'skin-fade', barberId: 'any', start: '2026-12-09T10:00:00+01:00', customerName: 'S', phone: '12' }, NOW)
    expect(res.status).toBe(400)
    expect(Object.keys((res.body as { errors: object }).errors)).toEqual(['customerName', 'phone'])
  })
})
