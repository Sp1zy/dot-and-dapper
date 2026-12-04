import { beforeEach, describe, expect, it } from 'vitest'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import App from '../App'
import i18n from '../i18n'
import type { Booking, DayAvailability, DaysResponse } from '../api/types'
import { barbers, mockApi, renderWithProviders, servicesEn, shop } from '../test/utils'

const days: DaysResponse = {
  serviceId: 'skin-fade',
  barberId: null,
  days: [
    { date: '2026-12-06', freeTimes: 0 }, // Sunday, closed
    { date: '2026-12-07', freeTimes: 3 },
    { date: '2026-12-08', freeTimes: 5 },
  ],
}

const timesFor = (date: string, times = ['10:00', '10:15', '13:30']): DayAvailability => ({
  date,
  serviceId: 'skin-fade',
  barberId: null,
  times: times.map(time => ({ start: `${date}T${time}:00+01:00`, time, barbers: ['vinnie'] })),
})

const booking: Booking = {
  code: 'K7Q2MX',
  status: 'confirmed',
  service: { id: 'skin-fade', name: 'Skin Fade', durationMinutes: 50 },
  barber: { id: 'vinnie', name: 'Vinnie' },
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

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

type Options = { post?: (body: Record<string, unknown>) => Response; times?: (date: string) => DayAvailability }

function bookingApi({ post, times }: Options = {}) {
  const posted: Record<string, unknown>[] = []
  const fetchMock = mockApi({
    '/api/shop': () => shop,
    '/api/services': () => servicesEn,
    '/api/barbers': () => barbers,
    '/api/availability/days': () => days,
    '/api/availability': url => (times ?? timesFor)(url.searchParams.get('date')!),
    '/api/bookings': (_url, init) => {
      const body = JSON.parse(String(init?.body)) as Record<string, unknown>
      posted.push(body)
      return post ? post(body) : json({ booking, manageToken: 'tok', managePath: '/booking/K7Q2MX?token=tok' }, 201)
    },
    '/api/bookings/K7Q2MX': () => booking,
  })
  return { fetchMock, posted }
}

const heading = (name: string) => screen.findByRole('heading', { name, level: 2 })

async function fillDetails() {
  await heading('Your details')
  await userEvent.type(await screen.findByLabelText('Name'), 'Sara Ek')
  await userEvent.type(screen.getByLabelText('Phone'), '070-123 45 67')
}

describe('BookPage', () => {
  beforeEach(() => i18n.changeLanguage('en'))

  it('books a chair from start to finish', async () => {
    const { posted } = bookingApi()
    renderWithProviders(<App />, { route: '/book' })

    await userEvent.click(await screen.findByRole('button', { name: /Skin Fade/ }))
    await heading('Who do you want?')
    await userEvent.click(await screen.findByRole('button', { name: /Any barber/ }))

    await heading('Pick a day and time')
    // The closed Sunday is disabled; the first free day is picked automatically.
    expect(await screen.findByRole('button', { name: /Sunday 6 December, Closed or full/ })).toBeDisabled()
    expect(await screen.findByRole('button', { name: /Monday 7 December/ })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(await screen.findByRole('button', { name: '10:15' }))

    await fillDetails()
    const stub = screen.getByRole('complementary', { name: 'Your ticket' })
    expect(within(stub).getByText('Skin Fade')).toBeInTheDocument()
    expect(within(stub).getByText('Any barber')).toBeInTheDocument()
    expect(within(stub).getByText('Monday 7 December · 10:15')).toBeInTheDocument()
    expect(within(stub).getByText('450 kr')).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Confirm booking ✓' }))

    expect(await screen.findByRole('heading', { name: 'See you in the chair' })).toBeInTheDocument()
    expect(screen.getAllByText('K7Q2MX').length).toBeGreaterThan(0)
    expect(posted).toEqual([{
      serviceId: 'skin-fade', barberId: 'any', start: '2026-12-07T10:15:00+01:00',
      customerName: 'Sara Ek', phone: '070-123 45 67', language: 'en',
    }])
  })

  it('opens the right step straight from a shared link', async () => {
    bookingApi()
    renderWithProviders(<App />, { route: '/book?service=skin-fade&barber=vinnie&date=2026-12-08&time=13:30' })

    await heading('Your details')
    const stub = screen.getByRole('complementary', { name: 'Your ticket' })
    expect(await within(stub).findByText('Vinnie')).toBeInTheDocument()
    expect(within(stub).getByText('Tuesday 8 December · 13:30')).toBeInTheDocument()
  })

  it('lets you go back to an earlier step from the step list', async () => {
    bookingApi()
    renderWithProviders(<App />, { route: '/book?service=skin-fade&barber=any&date=2026-12-07&time=10:00' })
    await heading('Your details')

    await userEvent.click(screen.getByRole('link', { name: /Barber \(done\)/ }))

    expect(await heading('Who do you want?')).toHaveFocus()
  })

  it('sends you back to pick another time when someone else got there first', async () => {
    let taken = false
    const { fetchMock } = bookingApi({
      post: () => {
        taken = true
        return json({ title: 'Time just taken', status: 409 }, 409)
      },
      times: date => timesFor(date, taken ? ['10:00', '13:30'] : ['10:00', '10:15', '13:30']),
    })
    renderWithProviders(<App />, { route: '/book?service=skin-fade&barber=any&date=2026-12-07&time=10:15' })
    await fillDetails()

    await userEvent.click(screen.getByRole('button', { name: 'Confirm booking ✓' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Just taken!')
    await heading('Pick a day and time')
    // Fresh availability: the taken time is gone.
    await waitFor(() => expect(screen.queryByRole('button', { name: '10:15' })).not.toBeInTheDocument())
    expect(screen.getByRole('button', { name: '13:30' })).toBeInTheDocument()
    expect(fetchMock.mock.calls.filter(([u]) => String(u).includes('/api/availability?')).length).toBeGreaterThan(1)
  })

  it('treats a link to a time that is no longer free as taken', async () => {
    bookingApi()
    renderWithProviders(<App />, { route: '/book?service=skin-fade&barber=any&date=2026-12-07&time=17:45' })

    expect(await screen.findByRole('alert')).toHaveTextContent('Just taken!')
    await heading('Pick a day and time')
  })

  it('checks the form before sending and shows the API\'s field errors', async () => {
    const { posted } = bookingApi({
      post: () => json({ title: 'Validation', status: 400, errors: { phone: ['Enter a valid phone number.'] } }, 400),
    })
    renderWithProviders(<App />, { route: '/book?service=skin-fade&barber=any&date=2026-12-07&time=10:00' })
    await heading('Your details')
    await waitFor(() => expect(screen.getByRole('button', { name: 'Confirm booking ✓' })).toBeEnabled())

    await userEvent.click(screen.getByRole('button', { name: 'Confirm booking ✓' }))
    expect(screen.getByText('Enter your name (at least 2 characters).')).toBeInTheDocument()
    expect(screen.getByLabelText('Name')).toHaveFocus()
    expect(posted).toHaveLength(0)

    await userEvent.type(screen.getByLabelText('Name'), 'Sara Ek')
    await userEvent.type(screen.getByLabelText('Phone'), '12')
    await userEvent.click(screen.getByRole('button', { name: 'Confirm booking ✓' }))

    expect(await screen.findByText('Enter a valid phone number.')).toBeInTheDocument()
    expect(screen.getByLabelText('Phone')).toHaveAttribute('aria-invalid', 'true')
  })

  it('works in Swedish', async () => {
    bookingApi()
    await i18n.changeLanguage('sv')
    renderWithProviders(<App />, { route: '/book?service=skin-fade&barber=any' })

    await heading('Välj dag och tid')
    expect(await screen.findByRole('button', { name: /Måndag 7 december/ })).toHaveAttribute('aria-pressed', 'true')
    expect(await screen.findByRole('heading', { name: 'Lediga tider Måndag 7 december' })).toBeInTheDocument()
  })
})
