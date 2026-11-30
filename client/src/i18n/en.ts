const en = {
  tagline: 'Barbers · Malmö',
  nav: { services: 'Services', barbers: 'Barbers', book: 'Book', language: 'Language' },
  cta: { book: 'Book a chair', bookArrow: 'Book a chair →', menu: 'See the menu', start: 'Start booking →' },
  hero: {
    burstTop: 'Walk-ins',
    burstBig: 'OK!',
    kicker: 'Est. on Davidshall',
    titleTop: 'Sharp cuts,',
    titleBottom: 'good times.',
    text: 'Classic cuts, skin fades and hot-towel shaves. Book your chair online in under a minute.',
  },
  hours: {
    title: 'Opening hours',
    closed: 'Closed',
    openUntil: 'Open now · until {{time}}',
    closedOpens: 'Closed · opens {{day}} {{time}}',
    today: 'today',
    tomorrow: 'tomorrow',
  },
  days: {
    monday: 'Monday', tuesday: 'Tuesday', wednesday: 'Wednesday', thursday: 'Thursday',
    friday: 'Friday', saturday: 'Saturday', sunday: 'Sunday',
  },
  daysShort: {
    monday: 'Mon', tuesday: 'Tue', wednesday: 'Wed', thursday: 'Thu',
    friday: 'Fri', saturday: 'Sat', sunday: 'Sun',
  },
  menu: { kicker: "What'll it be?", title: 'The Menu', minutes: '{{count}} min', error: "Couldn't load the menu." },
  barbers: {
    kicker: 'Pick your pro',
    title: 'The Barbers',
    nextFree: 'Next free:',
    noneSoon: 'Fully booked for now',
    today: 'Today',
    tomorrow: 'Tomorrow',
    error: "Couldn't load the barbers.",
  },
  book: {
    kicker: 'Grab a seat',
    title: 'Book your chair',
    step1: 'Pick a service',
    step2: 'Choose a barber & time',
    step3: 'Get your ticket',
    text: 'Pick any barber or your favourite, see real free times, and pay in the shop.',
    soonKicker: 'Hold your horses!',
    soonTitle: 'Online booking opens soon',
    soonText: "We're putting the finishing touches on the booking flow. Until then, swing by the shop — walk-ins are always welcome.",
    back: '← Back to the shop',
  },
  footer: { address: 'Davidshallsgatan 00 · 211 45 Malmö', note: 'Portfolio project · fictional shop' },
  common: { retry: 'Try again', loading: 'Loading…' },
  notFound: { title: 'Wrong chair!', text: "This page doesn't exist." },
}

export default en
export type Messages = typeof en
