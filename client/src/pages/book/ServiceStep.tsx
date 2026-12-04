import { useTranslation } from 'react-i18next'
import type { Service } from '../../api/types'
import { currentLang } from '../../i18n'
import { formatPrice } from '../../lib/booking'
import styles from './Book.module.css'

type Props = { services: Service[]; selected?: string; onPick: (id: string) => void }

export function ServiceStep({ services, selected, onPick }: Props) {
  const { t } = useTranslation()
  const lang = currentLang()
  return (
    <ul className={styles.choices}>
      {services.map(s => (
        <li key={s.id}>
          <button type="button" className={styles.choice} aria-pressed={s.id === selected} onClick={() => onPick(s.id)}>
            <span className={styles.choiceRow}>
              <span className={`slab ${styles.choiceName}`}>{s.name}</span>
              <span className={styles.choicePrice}>{formatPrice(s.priceSek, lang)}</span>
            </span>
            <span className={styles.choiceText}>{s.description}</span>
            <span className={styles.choiceMeta}>{t('menu.minutes', { count: s.durationMinutes })}</span>
          </button>
        </li>
      ))}
    </ul>
  )
}
