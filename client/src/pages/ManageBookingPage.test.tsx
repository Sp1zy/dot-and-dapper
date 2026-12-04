import { beforeEach, describe, expect, it } from 'vitest'
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import App from '../App'
import i18n from '../i18n'
import type { Booking } from '../api/types'
import { mockApi, renderWithProviders } from '../test/utils'

const base: Booking = {
  code: 'K7Q2MX',
  status: 'confirmed',
  service: { id: 'skin-fade', name: 'Skin Fade', durationMinutes: 50 },
  barber: { id: 'sofia', name: 'Sofia' },
  start: '2026-12-07T10:15:00+01:00',
  end: '2026-12-07T11:05:00+01:00',
  priceSek: 450,
  customerName: 'Sara Ek',
  phone: '+46701234567',
  email: null,
  language: 'en',
  canCancel: true,
  cancelDeadline: '2026-12-06T10:15:00+01:00',
}

describe('ManageBookingPage', () => {
  beforeEach(() => i18n.changeLanguage('en'))

  it('shows the booking and cancels it after a confirmation', async () => {
    let current = base
    const fetchMock = mockApi({
      '/api/bookings/K7Q2MX': (url, init) => {
        if (url.searchParams.get('token') !== 'tok') return new Response('', { status: 404 })
        if (init?.method === 'DELETE') current = { ...current, status: 'cancelled', canCancel: false }
        return current
      },
    })
    renderWithProviders(<App />, { route: '/booking/K7Q2MX?token=tok' })

    expect(await screen.findByRole('heading', { name: 'Booking K7Q2MX' })).toBeInTheDocument()
    expect(screen.getByText('Monday 7 December · 10:15')).toBeInTheDocument()
    expect(screen.getByText('Sofia')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Cancel booking' }))
    await userEvent.click(screen.getByRole('button', { name: 'Yes, cancel it' }))

    expect(await screen.findByText(/This booking is cancelled/)).toBeInTheDocument()
    expect(screen.getAllByText('Cancelled').length).toBeGreaterThan(0)
    expect(fetchMock.mock.calls.some(([, init]) => init?.method === 'DELETE')).toBe(true)
  })

  it('says when it is too late to cancel online', async () => {
    mockApi({ '/api/bookings/K7Q2MX': () => ({ ...base, canCancel: false }) })
    renderWithProviders(<App />, { route: '/booking/K7Q2MX?token=tok' })

    expect(await screen.findByText(/Online cancellation closed Sunday 6 December · 10:15/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Cancel booking' })).not.toBeInTheDocument()
  })

  it('shows "not found" for a wrong or missing token', async () => {
    mockApi({ '/api/bookings/K7Q2MX': () => new Response('', { status: 404 }) })
    renderWithProviders(<App />, { route: '/booking/K7Q2MX?token=wrong' })
    expect(await screen.findByRole('heading', { name: 'Booking not found' })).toBeInTheDocument()
  })

  it('does not call the API without a token', async () => {
    const fetchMock = mockApi({})
    renderWithProviders(<App />, { route: '/booking/K7Q2MX' })
    expect(await screen.findByRole('heading', { name: 'Booking not found' })).toBeInTheDocument()
    expect(fetchMock.mock.calls.some(([u]) => String(u).includes('/api/bookings'))).toBe(false)
  })
})
