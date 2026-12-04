import { describe, expect, it } from 'vitest'
import { currentStep, dayParts, formatPrice, formatWhen, longDate, readParams, toSearch, upToStep, withChoice } from './booking'

describe('readParams', () => {
  it('reads the choices from the URL', () => {
    const p = readParams(new URLSearchParams('service=skin-fade&barber=any&date=2026-12-04&time=10:30'))
    expect(p).toEqual({ service: 'skin-fade', barber: 'any', date: '2026-12-04', time: '10:30' })
  })

  it('ignores malformed dates and times', () => {
    const p = readParams(new URLSearchParams('service=x&barber=y&date=tomorrow&time=1030'))
    expect(p.date).toBeUndefined()
    expect(p.time).toBeUndefined()
  })
})

describe('withChoice', () => {
  const full = { service: 'skin-fade', barber: 'sofia', date: '2026-12-04', time: '10:30' }

  it('clears later choices when an earlier one changes', () => {
    expect(withChoice(full, 'service', 'classic-cut').toString()).toBe('service=classic-cut')
    expect(withChoice(full, 'date', '2026-12-05').toString()).toBe('service=skin-fade&barber=sofia&date=2026-12-05')
  })

  it('adds the next choice', () => {
    expect(withChoice({ service: 'skin-fade' }, 'barber', 'any').toString()).toBe('service=skin-fade&barber=any')
  })
})

describe('toSearch', () => {
  it('keeps times readable in the URL', () => {
    expect(toSearch(withChoice({ service: 's', barber: 'b', date: '2026-12-04' }, 'time', '10:30'))).toBe('?service=s&barber=b&date=2026-12-04&time=10:30')
    expect(toSearch(new URLSearchParams())).toBe('')
  })
})

describe('upToStep', () => {
  it('keeps only what comes before the step', () => {
    const full = { service: 's', barber: 'b', date: '2026-12-04', time: '10:30' }
    expect(upToStep(full, 1).toString()).toBe('')
    expect(upToStep(full, 3).toString()).toBe('service=s&barber=b')
  })
})

describe('currentStep', () => {
  it('walks through the steps as choices are made', () => {
    expect(currentStep({})).toBe(1)
    expect(currentStep({ service: 's' })).toBe(2)
    expect(currentStep({ service: 's', barber: 'b', date: '2026-12-04' })).toBe(3)
    expect(currentStep({ service: 's', barber: 'b', date: '2026-12-04', time: '10:30' })).toBe(4)
  })

  it('goes back to a step whose choice turned out to be invalid', () => {
    expect(currentStep({ service: 'nope', barber: 'b' }, { service: false })).toBe(1)
    expect(currentStep({ service: 's', barber: 'ghost', date: '2026-12-04', time: '10:30' }, { barber: false })).toBe(2)
  })
})

describe('formatting', () => {
  it('formats a calendar day in both languages', () => {
    expect(dayParts('2026-12-04', 'en')).toEqual({ weekday: 'Fri', day: '4', month: 'Dec' })
    expect(dayParts('2026-12-04', 'sv')).toEqual({ weekday: 'Fre', day: '4', month: 'Dec' })
    expect(longDate('2026-12-04', 'sv')).toBe('Fredag 4 december')
  })

  it('shows times in shop time, whatever the visitor\'s zone', () => {
    expect(formatWhen('2026-12-04T09:30:00Z', 'en')).toBe('Friday 4 December · 10:30')
    expect(formatWhen('2026-12-04T10:30:00+01:00', 'sv')).toBe('Fredag 4 december · 10:30')
  })

  it('formats prices', () => {
    expect(formatPrice(450, 'en')).toBe('450 kr')
    expect(formatPrice(1200, 'sv')).toBe('1\u00a0200 kr')
  })
})
