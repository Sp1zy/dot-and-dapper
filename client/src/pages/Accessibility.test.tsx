import { beforeEach, describe, expect, it } from 'vitest'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import App from '../App'
import i18n from '../i18n'
import { axeViolations } from '../test/axe'
import { barbers, mockApi, renderWithProviders, servicesEn, shop } from '../test/utils'

const booking = {
  code: 'DD-K7Q2M', status: 'confirmed',
  service: { id: 'skin-fade', name: 'Skin Fade', durationMinutes: 50 }, barber: { id: 'vinnie', name: 'Vinnie' },
  start: '2026-12-07T10:15:00+01:00', end: '2026-12-07T11:05:00+01:00', priceSek: 450,
  customerName: 'Sara Ek', phone: '+46701234567', email: null, language: 'en', canCancel: true,
  cancelDeadline: '2026-12-06T10:15:00+01:00',
}

function api() {
  mockApi({
    '/api/shop': () => shop,
    '/api/services': () => servicesEn,
    '/api/barbers': () => barbers,
    '/api/availability/days': () => ({ serviceId: 'skin-fade', barberId: null, days: [{ date: '2026-12-07', freeTimes: 2 }] }),
    '/api/availability': () => ({
      date: '2026-12-07', serviceId: 'skin-fade', barberId: null,
      times: [{ start: '2026-12-07T10:00:00+01:00', time: '10:00', barbers: ['vinnie'] }],
    }),
    '/api/bookings/DD-K7Q2M': () => booking,
  })
}

const pages: [string, string, string][] = [
  ['home', '/', 'Sharp cuts, good times.'],
  ['service step', '/book', 'What are we doing today?'],
  ['barber step', '/book?service=skin-fade', 'Who do you want?'],
  ['time step', '/book?service=skin-fade&barber=any&date=2026-12-07', 'Free times on Monday 7 December'],
  ['details step', '/book?service=skin-fade&barber=any&date=2026-12-07&time=10:00', 'Your details'],
  ['manage page', '/booking/DD-K7Q2M?token=tok', 'Booking DD-K7Q2M'],
  ['404 page', '/nope', 'Wrong chair!'],
]

describe('accessibility', () => {
  beforeEach(() => {
    document.documentElement.classList.remove('motion-off')
    localStorage.clear()
    return i18n.changeLanguage('en')
  })

  it.each(pages)('%s has no axe violations', async (_name, route, heading) => {
    api()
    renderWithProviders(<App />, { route })
    await screen.findByRole('heading', { name: heading })
    await waitFor(() => expect(document.querySelector('[aria-busy="true"]')).toBeNull())
    expect(await axeViolations()).toEqual([])
    expect(screen.getAllByRole('heading', { level: 1 })).toHaveLength(1)
  })

  it('gives every page a descriptive, translated tab title', async () => {
    api()
    renderWithProviders(<App />, { route: '/book?service=skin-fade' })
    await waitFor(() => expect(document.title).toBe('Who do you want? · Book a chair · Dot & Dapper'))
    await i18n.changeLanguage('sv')
    await waitFor(() => expect(document.title).toBe('Vem vill du gå till? · Boka en stol · Dot & Dapper'))
  })

  it('has a skip link to the main content', async () => {
    api()
    renderWithProviders(<App />)
    await userEvent.tab()
    const skip = screen.getByRole('link', { name: 'Skip to content' })
    expect(skip).toHaveFocus()
    expect(skip).toHaveAttribute('href', '#main')
    expect(document.getElementById('main')).toBeInTheDocument()
  })

  it('lets you pause the spinning barber poles, and remembers it', async () => {
    api()
    renderWithProviders(<App />)
    const toggle = screen.getByRole('button', { name: 'Pause animations' })
    expect(toggle).toHaveAttribute('aria-pressed', 'false')

    await userEvent.click(toggle)

    expect(screen.getByRole('button', { name: 'Play animations' })).toHaveAttribute('aria-pressed', 'true')
    expect(document.documentElement).toHaveClass('motion-off')
    expect(localStorage.getItem('dd-motion')).toBe('off')
  })
})
