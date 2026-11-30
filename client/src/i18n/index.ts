import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import en from './en'
import sv from './sv'

export type Lang = 'en' | 'sv'
export const LANGS: Lang[] = ['en', 'sv']
const STORAGE_KEY = 'dd-lang'

function initialLanguage(): Lang {
  const saved = typeof localStorage !== 'undefined' ? localStorage.getItem(STORAGE_KEY) : null
  if (saved === 'en' || saved === 'sv') return saved
  return typeof navigator !== 'undefined' && navigator.language?.toLowerCase().startsWith('sv') ? 'sv' : 'en'
}

void i18n.use(initReactI18next).init({
  resources: { en: { translation: en }, sv: { translation: sv } },
  lng: initialLanguage(),
  fallbackLng: 'en',
  interpolation: { escapeValue: false }, // React already escapes
})

const syncHtml = (lng: string) => {
  document.documentElement.lang = lng
  localStorage.setItem(STORAGE_KEY, lng)
}
syncHtml(i18n.language)
i18n.on('languageChanged', syncHtml)

export const currentLang = (): Lang => (i18n.language === 'sv' ? 'sv' : 'en')

export default i18n
