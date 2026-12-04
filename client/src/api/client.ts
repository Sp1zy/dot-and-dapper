/** RFC 7807 problem details as returned by the API (validation errors live in `errors`). */
export type Problem = { title?: string; detail?: string; status?: number; errors?: Record<string, string[]> }

export class ApiError extends Error {
  readonly status: number
  readonly problem: Problem | undefined

  constructor(status: number, message: string, problem?: Problem) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

/** API base URL. Empty in dev (Vite proxies /api); set VITE_API_URL in production. */
const BASE = import.meta.env.VITE_API_URL ?? ''

function url(path: string, params?: Record<string, string | undefined>) {
  const query = new URLSearchParams()
  for (const [k, v] of Object.entries(params ?? {})) if (v !== undefined) query.set(k, v)
  const qs = query.toString()
  return `${BASE}${path}${qs ? `?${qs}` : ''}`
}

async function readProblem(res: Response): Promise<Problem | undefined> {
  try {
    return (await res.json()) as Problem
  } catch {
    return undefined
  }
}

/** Public demo build: no server, requests are answered in the browser (see api/demo/demoApi.ts). */
const DEMO = import.meta.env.VITE_DEMO === 'true'

async function send<T>(method: string, path: string, params?: Record<string, string | undefined>, body?: unknown, signal?: AbortSignal): Promise<T> {
  if (DEMO) {
    const { handle } = await import('./demo/demoApi')
    await new Promise(r => setTimeout(r, 250)) // feel like a network call
    signal?.throwIfAborted()
    const res = handle(method, path, params ?? {}, body)
    if (res.status >= 400) throw new ApiError(res.status, `${method} ${path} → ${res.status}`, res.body as Problem)
    return structuredClone(res.body) as T
  }
  const res = await fetch(url(path, params), {
    method,
    signal,
    headers: { Accept: 'application/json', ...(body === undefined ? {} : { 'Content-Type': 'application/json' }) },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  if (!res.ok) throw new ApiError(res.status, `${method} ${path} → ${res.status}`, await readProblem(res))
  return (await res.json()) as T
}

export const apiGet = <T>(path: string, params?: Record<string, string | undefined>, signal?: AbortSignal) =>
  send<T>('GET', path, params, undefined, signal)

export const apiPost = <T>(path: string, body: unknown) => send<T>('POST', path, undefined, body)

export const apiDelete = <T>(path: string, params?: Record<string, string | undefined>) => send<T>('DELETE', path, params)
