import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import i18n from '../i18n'
import App from '../App'
import { barbers, mockApi, renderWithProviders, servicesEn, servicesSv, shop } from '../test/utils'

describe('Home page', () => {
  beforeEach(async () => {
    // Freeze only Date (not timers) so TanStack Query still resolves: Tue 1 Dec 2026, 08:00 in Malmö.
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date('2026-12-01T08:00:00+01:00'))
    await i18n.changeLanguage('en')
  })

  afterEach(() => {
    vi.useRealTimers()
    vi.unstubAllGlobals()
  })

  const happyApi = () =>
    mockApi({
      '/api/shop': () => shop,
      '/api/services': url => (url.searchParams.get('lang') === 'sv' ? servicesSv : servicesEn),
      '/api/barbers': () => barbers,
    })

  it('shows the menu with prices and durations from the API', async () => {
    happyApi()
    renderWithProviders(<App />)

    const section = screen.getByRole('region', { name: 'The Menu' })
    expect(await within(section).findByRole('heading', { name: 'Classic Cut' })).toBeInTheDocument()
    expect(within(section).getByText('395 kr')).toBeInTheDocument()
    expect(within(section).getByText('50 min')).toBeInTheDocument()
  })

  it("shows each barber's next free time in words", async () => {
    happyApi()
    renderWithProviders(<App />)

    const section = screen.getByRole('region', { name: 'The Barbers' })
    const vinnie = await within(section).findByRole('article', { name: 'Vinnie' })
    expect(within(vinnie).getByText('Today 10:00')).toBeInTheDocument()
    expect(within(within(section).getByRole('article', { name: 'Sofia' })).getByText('Tomorrow 11:00')).toBeInTheDocument()
    expect(within(within(section).getByRole('article', { name: 'Ali' })).getByText('Fully booked for now')).toBeInTheDocument()
    // Service tags use the menu names, not the API ids
    expect(within(vinnie).getByText('Skin Fade')).toBeInTheDocument()
  })

  it('shows live opening status from the shop hours', async () => {
    happyApi()
    renderWithProviders(<App />)

    expect(await screen.findByText('Closed · opens today 09:00')).toBeInTheDocument()
    expect(screen.getByText('Mon – Fri')).toBeInTheDocument()
    expect(screen.getByText('09 – 19')).toBeInTheDocument()
  })

  it('switches to Swedish, translates the page and refetches data in Swedish', async () => {
    const fetchMock = happyApi()
    renderWithProviders(<App />)
    await screen.findByRole('heading', { name: 'Classic Cut' })

    await userEvent.click(screen.getByRole('button', { name: 'SV' }))

    expect(await screen.findByRole('heading', { name: 'Menyn' })).toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: 'Klassisk klippning' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'SV' })).toHaveAttribute('aria-pressed', 'true')
    expect(document.documentElement.lang).toBe('sv')
    await waitFor(() =>
      expect(fetchMock.mock.calls.some(([u]) => String(u).includes('/api/services?lang=sv'))).toBe(true),
    )
  })

  it('shows a retry button when the menu fails to load, and recovers', async () => {
    let fail = true
    mockApi({
      '/api/shop': () => shop,
      '/api/services': () => (fail ? new Response('boom', { status: 500 }) : servicesEn),
      '/api/barbers': () => barbers,
    })
    renderWithProviders(<App />)

    const section = screen.getByRole('region', { name: 'The Menu' })
    expect(await within(section).findByText("Couldn't load the menu.")).toBeInTheDocument()

    fail = false
    await userEvent.click(within(section).getByRole('button', { name: 'Try again' }))

    expect(await within(section).findByRole('heading', { name: 'Classic Cut' })).toBeInTheDocument()
  })

  it('keeps decorative barber poles away from screen readers', async () => {
    happyApi()
    renderWithProviders(<App />)

    const dividers = screen.getAllByTestId('pole-divider')
    expect(dividers.length).toBeGreaterThanOrEqual(4)
    for (const d of dividers) expect(d).toHaveAttribute('aria-hidden', 'true')
  })

  it('links "Book a chair" to the booking page', async () => {
    happyApi()
    renderWithProviders(<App />)

    await userEvent.click(screen.getAllByRole('link', { name: 'Book a chair →' })[0])

    expect(await screen.findByRole('heading', { name: 'Online booking opens soon' })).toBeInTheDocument()
  })
})
