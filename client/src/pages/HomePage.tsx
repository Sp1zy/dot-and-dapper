import { BarberCards } from '../components/BarberCards'
import { BookingCta } from '../components/BookingCta'
import { Hero } from '../components/Hero'
import { MenuBoard } from '../components/MenuBoard'
import { PoleDivider } from '../components/PoleDivider'
import { useTranslation } from 'react-i18next'
import { usePageTitle } from '../lib/usePageTitle'

export function HomePage() {
  const { t } = useTranslation()
  usePageTitle(t('pageTitle.home'))
  return (
    <>
      <Hero />
      <PoleDivider />
      <MenuBoard />
      <PoleDivider reverse />
      <BarberCards />
      <PoleDivider />
      <BookingCta />
      <PoleDivider reverse />
    </>
  )
}
