import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiDelete, apiGet, apiPost } from './client'
import type {
  Barber, Booking, CreateBookingRequest, CreateBookingResponse, DayAvailability, DaysResponse, Service, Shop,
} from './types'
import type { Lang } from '../i18n'

export const useShop = () =>
  useQuery({
    queryKey: ['shop'],
    queryFn: ({ signal }) => apiGet<Shop>('/api/shop', undefined, signal),
    staleTime: 60 * 60 * 1000,
  })

export const useServices = (lang: Lang) =>
  useQuery({
    queryKey: ['services', lang],
    queryFn: ({ signal }) => apiGet<Service[]>('/api/services', { lang }, signal),
    staleTime: 10 * 60 * 1000,
  })

export const useBarbers = (lang: Lang, serviceId?: string) =>
  useQuery({
    queryKey: ['barbers', lang, serviceId ?? 'all'],
    queryFn: ({ signal }) => apiGet<Barber[]>('/api/barbers', { lang, serviceId }, signal),
    staleTime: 60 * 1000, // "next free" changes as people book
  })

/** Free-time count per day for the next 30 days (greys out closed/full days). */
export const useAvailableDays = (serviceId?: string, barberId?: string) =>
  useQuery({
    queryKey: ['availability-days', serviceId, barberId],
    queryFn: ({ signal }) => apiGet<DaysResponse>('/api/availability/days', { serviceId, barberId }, signal),
    enabled: !!serviceId && !!barberId,
    staleTime: 30 * 1000,
  })

/** Free start times for one day. */
export const useAvailableTimes = (serviceId?: string, barberId?: string, date?: string) =>
  useQuery({
    queryKey: ['availability', serviceId, barberId, date],
    queryFn: ({ signal }) => apiGet<DayAvailability>('/api/availability', { serviceId, barberId, date }, signal),
    enabled: !!serviceId && !!barberId && !!date,
    staleTime: 30 * 1000,
  })

export const useBooking = (code: string, token: string | null, lang: Lang) =>
  useQuery({
    queryKey: ['booking', code, lang],
    queryFn: ({ signal }) => apiGet<Booking>(`/api/bookings/${encodeURIComponent(code)}`, { token: token ?? undefined, lang }, signal),
    enabled: !!token,
    retry: false,
  })

export function useCreateBooking() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (req: CreateBookingRequest) => apiPost<CreateBookingResponse>('/api/bookings', req),
    // Taken or not, availability has changed: refetch it next time it's shown.
    onSettled: () => {
      void client.invalidateQueries({ queryKey: ['availability'] })
      void client.invalidateQueries({ queryKey: ['availability-days'] })
      void client.invalidateQueries({ queryKey: ['barbers'] })
    },
  })
}

export function useCancelBooking(code: string, token: string | null) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: () => apiDelete<Booking>(`/api/bookings/${encodeURIComponent(code)}`, { token: token ?? undefined }),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: ['booking', code] })
      void client.invalidateQueries({ queryKey: ['availability'] })
      void client.invalidateQueries({ queryKey: ['availability-days'] })
    },
  })
}
