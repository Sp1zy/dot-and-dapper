import type { ReactElement } from 'react'
import { render } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'
import type { Barber, Service, Shop } from '../api/types'

export function renderWithProviders(ui: ReactElement, { route = '/' } = {}) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter initialEntries={[route]}>{ui}</MemoryRouter>
    </QueryClientProvider>,
  )
}

export const shop: Shop = {
  name: 'Dot & Dapper',
  timeZone: 'Europe/Stockholm',
  openingHours: [
    { day: 'monday', open: '09:00', close: '19:00' },
    { day: 'tuesday', open: '09:00', close: '19:00' },
    { day: 'wednesday', open: '09:00', close: '19:00' },
    { day: 'thursday', open: '09:00', close: '19:00' },
    { day: 'friday', open: '09:00', close: '19:00' },
    { day: 'saturday', open: '10:00', close: '16:00' },
    { day: 'sunday', open: null, close: null },
  ],
}

export const servicesEn: Service[] = [
  { id: 'classic-cut', name: 'Classic Cut', description: 'Scissor & clipper cut, wash and style.', durationMinutes: 45, priceSek: 395 },
  { id: 'skin-fade', name: 'Skin Fade', description: 'Zero fade blended to perfection.', durationMinutes: 50, priceSek: 450 },
]
export const servicesSv: Service[] = [
  { id: 'classic-cut', name: 'Klassisk klippning', description: 'Sax- och maskinklippning, tvätt och styling.', durationMinutes: 45, priceSek: 395 },
  { id: 'skin-fade', name: 'Skin Fade', description: 'Fade från noll med perfekt övergång.', durationMinutes: 50, priceSek: 450 },
]

export const barbers: Barber[] = [
  { id: 'vinnie', name: 'Vinnie', initial: 'V', color: '#c8102e', tagline: 'The fade king', services: ['classic-cut', 'skin-fade'], nextFree: '2026-12-01T10:00:00+01:00' },
  { id: 'sofia', name: 'Sofia', initial: 'S', color: '#1d2a44', tagline: 'Scissor wizard', services: ['classic-cut'], nextFree: '2026-12-02T11:00:00+01:00' },
  { id: 'ali', name: 'Ali', initial: 'A', color: '#2c8a74', tagline: 'Razor sharp', services: ['skin-fade'], nextFree: null },
]

type Routes = Record<string, (url: URL, init: RequestInit | undefined) => unknown>

/** Stub global fetch with a tiny router: path → JSON body. Unknown paths → 404. */
export function mockApi(routes: Routes) {
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = new URL(String(input), 'http://localhost')
    const handler = routes[url.pathname]
    if (!handler) return new Response('not found', { status: 404 })
    const body = handler(url, init)
    if (body instanceof Response) return body
    return new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}
