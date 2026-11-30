export type OpeningHours = { day: Weekday; open: string | null; close: string | null }
export type Shop = { name: string; timeZone: string; openingHours: OpeningHours[] }

export type Service = { id: string; name: string; description: string; durationMinutes: number; priceSek: number }

export type Barber = {
  id: string
  name: string
  initial: string
  color: string
  tagline: string
  services: string[]
  nextFree: string | null
}

export type Weekday = 'monday' | 'tuesday' | 'wednesday' | 'thursday' | 'friday' | 'saturday' | 'sunday'
