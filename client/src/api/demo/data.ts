/** Same shop data as api/src/DotDapper.Api/Data/SeedData.cs, for the browser-only demo. */

export const SHOP = {
  name: 'Dot & Dapper',
  timeZone: 'Europe/Stockholm',
  hours: {
    monday: ['09:00', '19:00'], tuesday: ['09:00', '19:00'], wednesday: ['09:00', '19:00'], thursday: ['09:00', '19:00'],
    friday: ['09:00', '19:00'], saturday: ['10:00', '16:00'], sunday: null,
  } as Record<string, [string, string] | null>,
}

export const RULES = { slotMinutes: 15, minLeadMinutes: 120, maxDaysAhead: 30, cancelHours: 24 }

export type DemoService = { id: string; en: string; sv: string; descEn: string; descSv: string; minutes: number; price: number }
export const SERVICES: DemoService[] = [
  { id: 'classic-cut', en: 'Classic Cut', sv: 'Klassisk klippning', descEn: 'Scissor & clipper cut, wash and style.', descSv: 'Sax- och maskinklippning, tvätt och styling.', minutes: 45, price: 395 },
  { id: 'skin-fade', en: 'Skin Fade', sv: 'Skin Fade', descEn: 'Zero fade blended to perfection.', descSv: 'Fade från noll med perfekt övergång.', minutes: 50, price: 450 },
  { id: 'beard-trim', en: 'Beard Trim', sv: 'Skäggtrimning', descEn: 'Shape, line-up and beard oil.', descSv: 'Formning, konturer och skäggolja.', minutes: 25, price: 250 },
  { id: 'cut-and-beard', en: 'Cut + Beard', sv: 'Klipp + skägg', descEn: 'The full works — our most booked.', descSv: 'Hela paketet — vår mest bokade.', minutes: 70, price: 595 },
  { id: 'hot-towel-shave', en: 'Hot Towel Shave', sv: 'Rakning med varm handduk', descEn: 'Straight razor, hot towels, old-school.', descSv: 'Rakkniv, varma handdukar, old school.', minutes: 40, price: 395 },
  { id: 'kids-cut', en: 'Kids Cut', sv: 'Barnklippning', descEn: 'Under 12s. Lollipop included.', descSv: 'Under 12 år. Klubba ingår.', minutes: 30, price: 295 },
]

type Range = [string, string]
const weekdays = (days: string[], ranges: Range[]) => Object.fromEntries(days.map(d => [d, ranges]))
const MON_FRI = ['monday', 'tuesday', 'wednesday', 'thursday', 'friday']

export type DemoBarber = {
  id: string; name: string; initial: string; color: string; taglineEn: string; taglineSv: string
  services: string[]; hours: Record<string, Range[]>
}
export const BARBERS: DemoBarber[] = [
  {
    id: 'vinnie', name: 'Vinnie', initial: 'V', color: '#c8102e', taglineEn: 'The fade king', taglineSv: 'Fadekungen',
    services: ['classic-cut', 'skin-fade', 'beard-trim', 'cut-and-beard', 'kids-cut'],
    hours: weekdays(MON_FRI, [['09:00', '12:00'], ['13:00', '17:00']]),
  },
  {
    id: 'sofia', name: 'Sofia', initial: 'S', color: '#1d2a44', taglineEn: 'Scissor wizard', taglineSv: 'Saxkonstnären',
    services: ['classic-cut', 'skin-fade', 'cut-and-beard', 'kids-cut'],
    hours: { ...weekdays(['tuesday', 'wednesday', 'thursday', 'friday'], [['11:00', '19:00']]), saturday: [['10:00', '16:00']] },
  },
  {
    id: 'ali', name: 'Ali', initial: 'A', color: '#2c8a74', taglineEn: 'Razor sharp', taglineSv: 'Rakbladsvass',
    services: ['classic-cut', 'beard-trim', 'cut-and-beard', 'hot-towel-shave'],
    hours: { ...weekdays(['monday', 'wednesday', 'thursday'], [['12:00', '19:00']]), saturday: [['10:00', '16:00']] },
  },
]
