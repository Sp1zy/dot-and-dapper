import { BarberCards } from '../components/BarberCards'
import { BookingCta } from '../components/BookingCta'
import { Hero } from '../components/Hero'
import { MenuBoard } from '../components/MenuBoard'
import { PoleDivider } from '../components/PoleDivider'

export function HomePage() {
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
