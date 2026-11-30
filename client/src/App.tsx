import { useEffect, useState } from 'react'
import { getHealth } from './api/health'
import { PoleDivider } from './components/PoleDivider'

type ApiState = 'checking' | 'online' | 'offline'

/** Milestone 1 placeholder: proves client ↔ API wiring. Replaced by the real home page in milestone 4. */
export default function App() {
  const [api, setApi] = useState<ApiState>('checking')

  useEffect(() => {
    const ctrl = new AbortController()
    getHealth(ctrl.signal)
      .then(() => setApi('online'))
      .catch(err => { if (err.name !== 'AbortError') setApi('offline') })
    return () => ctrl.abort()
  }, [])

  return (
    <main style={{ minHeight: '100vh', display: 'grid', alignContent: 'center' }}>
      <PoleDivider />
      <section style={{ padding: '64px 24px', textAlign: 'center' }}>
        <h1 style={{ fontFamily: 'var(--font-display)', fontWeight: 400, color: 'var(--navy)', fontSize: 'clamp(40px, 7vw, 72px)' }}>
          Dot &amp; Dapper
        </h1>
        <p style={{ marginTop: 12, color: 'var(--muted)' }}>Barbershop booking — under construction</p>
        <p role="status" style={{ marginTop: 24, fontFamily: 'var(--font-mono)' }}>
          API: {api}
        </p>
      </section>
      <PoleDivider reverse />
    </main>
  )
}
