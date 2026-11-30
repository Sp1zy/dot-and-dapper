import { render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import App from './App'

describe('App', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('shows the brand and reports the API as online', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ status: 'ok', service: 'DotDapper.Api', time: '' }), { status: 200 }),
    ))
    render(<App />)
    expect(screen.getByRole('heading', { name: /dot & dapper/i })).toBeInTheDocument()
    expect(await screen.findByText('API: online')).toBeInTheDocument()
  })

  it('reports the API as offline when the request fails', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('network')))
    render(<App />)
    expect(await screen.findByText('API: offline')).toBeInTheDocument()
  })

  it('renders decorative pole dividers hidden from screen readers', () => {
    vi.stubGlobal('fetch', vi.fn().mockReturnValue(new Promise(() => {})))
    render(<App />)
    for (const d of screen.getAllByTestId('pole-divider')) expect(d).toHaveAttribute('aria-hidden', 'true')
  })
})
