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

/** One free start time. `time` is shop-local "HH:mm"; `barbers` = who is free then. */
export type AvailableTime = { start: string; time: string; barbers: string[] }
export type DayAvailability = { date: string; serviceId: string; barberId: string | null; times: AvailableTime[] }
export type DaySummary = { date: string; freeTimes: number }
export type DaysResponse = { serviceId: string; barberId: string | null; days: DaySummary[] }

export type Booking = {
  code: string
  status: 'confirmed' | 'cancelled' | 'completed' | 'no-show'
  service: { id: string; name: string; durationMinutes: number }
  barber: { id: string; name: string }
  start: string
  end: string
  priceSek: number
  customerName: string
  phone: string
  email: string | null
  language: string
  canCancel: boolean
  cancelDeadline: string
}

export type CreateBookingRequest = {
  serviceId: string
  barberId: string
  start: string
  customerName: string
  phone: string
  email?: string
  language: string
}

export type CreateBookingResponse = { booking: Booking; manageToken: string; managePath: string }
