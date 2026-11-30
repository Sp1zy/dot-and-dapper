import { useQuery } from '@tanstack/react-query'
import { apiGet } from './client'
import type { Barber, Service, Shop } from './types'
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
