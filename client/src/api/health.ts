export type Health = { status: string; service: string; time: string }

export async function getHealth(signal?: AbortSignal): Promise<Health> {
  const res = await fetch('/api/health', { signal })
  if (!res.ok) throw new Error(`API responded ${res.status}`)
  return res.json() as Promise<Health>
}
