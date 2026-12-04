import { useTranslation } from 'react-i18next'
import styles from './DemoBanner.module.css'

/** Shown only in the public demo build, so nobody thinks they booked a real haircut. */
export function DemoBanner() {
  const { t } = useTranslation()
  if (import.meta.env.VITE_DEMO !== 'true') return null
  return (
    <p className={styles.banner}>
      <b className="mono">{t('demo.label')}</b> {t('demo.text')}
    </p>
  )
}
