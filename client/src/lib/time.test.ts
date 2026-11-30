import { describe, expect, it } from 'vitest'
import { describeNextFree, getOpenStatus, groupHours, shortTime } from './time'
import { shop } from '../test/utils'

const at = (iso: string) => new Date(iso)

describe('getOpenStatus', () => {
  it('is open during opening hours', () => {
    expect(getOpenStatus(shop.openingHours, at('2026-12-01T10:00:00+01:00'))).toEqual({ open: true, until: '19:00' })
  })

  it('opens later today when it is early morning', () => {
    expect(getOpenStatus(shop.openingHours, at('2026-12-01T07:30:00+01:00')))
      .toEqual({ open: false, opensIn: 0, day: 'tuesday', at: '09:00' })
  })

  it('is closed exactly at closing time and opens tomorrow', () => {
    expect(getOpenStatus(shop.openingHours, at('2026-12-01T19:00:00+01:00')))
      .toEqual({ open: false, opensIn: 1, day: 'wednesday', at: '09:00' })
  })

  it('skips the closed Sunday after Saturday closing', () => {
    expect(getOpenStatus(shop.openingHours, at('2026-12-05T17:00:00+01:00')))
      .toEqual({ open: false, opensIn: 2, day: 'monday', at: '09:00' })
  })

  it('uses shop time even when the visitor is in another time zone (UTC instant)', () => {
    // 08:30 UTC = 09:30 in Malmö
    expect(getOpenStatus(shop.openingHours, at('2026-12-01T08:30:00Z'))).toEqual({ open: true, until: '19:00' })
  })
})

describe('groupHours', () => {
  it('collapses identical consecutive days', () => {
    expect(groupHours(shop.openingHours)).toEqual([
      { from: 'monday', to: 'friday', open: '09:00', close: '19:00' },
      { from: 'saturday', to: 'saturday', open: '10:00', close: '16:00' },
      { from: 'sunday', to: 'sunday', open: null, close: null },
    ])
  })

  it('shortens whole hours only', () => {
    expect(shortTime('09:00')).toBe('09')
    expect(shortTime('09:30')).toBe('09:30')
  })
})

describe('describeNextFree', () => {
  const now = at('2026-12-01T08:00:00+01:00') // Tuesday morning

  it('says today / tomorrow', () => {
    expect(describeNextFree('2026-12-01T10:00:00+01:00', now, 'en')).toEqual({ kind: 'today', time: '10:00' })
    expect(describeNextFree('2026-12-02T11:00:00+01:00', now, 'en')).toEqual({ kind: 'tomorrow', time: '11:00' })
  })

  it('formats later dates per language', () => {
    const en = describeNextFree('2026-12-04T09:15:00+01:00', now, 'en')
    const sv = describeNextFree('2026-12-04T09:15:00+01:00', now, 'sv')
    expect(en).toMatchObject({ kind: 'date', time: '09:15' })
    expect(en.kind === 'date' && en.date).toMatch(/Fri.*4.*Dec/)
    expect(sv.kind === 'date' && sv.date).toMatch(/fre.*4.*dec/)
  })
})
