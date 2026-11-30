import type { Messages } from './en'

const sv: Messages = {
  tagline: 'Barberare · Malmö',
  nav: { services: 'Tjänster', barbers: 'Barberare', book: 'Boka', language: 'Språk' },
  cta: { book: 'Boka en stol', bookArrow: 'Boka en stol →', menu: 'Se menyn', start: 'Börja boka →' },
  hero: {
    burstTop: 'Drop-in',
    burstBig: 'OK!',
    kicker: 'Grundad på Davidshall',
    titleTop: 'Skarpa klipp,',
    titleBottom: 'goda tider.',
    text: 'Klassiska klipp, skin fades och rakning med varm handduk. Boka din stol online på under en minut.',
  },
  hours: {
    title: 'Öppettider',
    closed: 'Stängt',
    openUntil: 'Öppet nu · till {{time}}',
    closedOpens: 'Stängt · öppnar {{day}} {{time}}',
    today: 'idag',
    tomorrow: 'imorgon',
  },
  days: {
    monday: 'måndag', tuesday: 'tisdag', wednesday: 'onsdag', thursday: 'torsdag',
    friday: 'fredag', saturday: 'lördag', sunday: 'söndag',
  },
  daysShort: {
    monday: 'Mån', tuesday: 'Tis', wednesday: 'Ons', thursday: 'Tor',
    friday: 'Fre', saturday: 'Lör', sunday: 'Sön',
  },
  menu: { kicker: 'Vad blir det idag?', title: 'Menyn', minutes: '{{count}} min', error: 'Kunde inte ladda menyn.' },
  barbers: {
    kicker: 'Välj din barberare',
    title: 'Barberarna',
    nextFree: 'Nästa lediga:',
    noneSoon: 'Fullbokad just nu',
    today: 'Idag',
    tomorrow: 'Imorgon',
    error: 'Kunde inte ladda barberarna.',
  },
  book: {
    kicker: 'Slå dig ner',
    title: 'Boka din stol',
    step1: 'Välj tjänst',
    step2: 'Välj barberare & tid',
    step3: 'Få din biljett',
    text: 'Välj valfri barberare eller din favorit, se riktiga lediga tider och betala i butiken.',
    soonKicker: 'Lugn i stormen!',
    soonTitle: 'Onlinebokningen öppnar snart',
    soonText: 'Vi lägger sista handen vid bokningen. Tills dess är du välkommen förbi — drop-in går alltid bra.',
    back: '← Tillbaka till butiken',
  },
  footer: { address: 'Davidshallsgatan 00 · 211 45 Malmö', note: 'Portfolioprojekt · fiktiv butik' },
  common: { retry: 'Försök igen', loading: 'Laddar…' },
  notFound: { title: 'Fel stol!', text: 'Den här sidan finns inte.' },
}

export default sv
