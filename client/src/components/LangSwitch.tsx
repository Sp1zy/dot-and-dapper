import { useTranslation } from 'react-i18next'
import { LANGS } from '../i18n'
import styles from './LangSwitch.module.css'

export function LangSwitch() {
  const { t, i18n } = useTranslation()
  return (
    <div className={styles.switch} role="group" aria-label={t('nav.language')}>
      {LANGS.map(lng => (
        <button
          key={lng}
          type="button"
          lang={lng}
          aria-pressed={i18n.language === lng}
          onClick={() => void i18n.changeLanguage(lng)}
        >
          {lng.toUpperCase()}
        </button>
      ))}
    </div>
  )
}
