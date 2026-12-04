import { useTranslation } from 'react-i18next'
import type { Barber } from '../../api/types'
import { currentLang } from '../../i18n'
import { describeNextFree } from '../../lib/time'
import styles from './Book.module.css'

type Props = { barbers: Barber[]; selected?: string; onPick: (id: string) => void }

export function BarberStep({ barbers, selected, onPick }: Props) {
  const { t } = useTranslation()
  const lang = currentLang()

  const nextFree = (iso: string | null) => {
    if (!iso) return t('barbers.noneSoon')
    const label = describeNextFree(iso, new Date(), lang)
    const day = label.kind === 'date' ? label.date : t(`barbers.${label.kind}`)
    return `${t('barbers.nextFree')} ${day} ${label.time}`
  }

  return (
    <ul className={`${styles.choices} ${styles.barbers}`}>
      <li>
        <button type="button" className={styles.barber} aria-pressed={selected === 'any'} onClick={() => onPick('any')}>
          <span className={`slab ${styles.avatar} ${styles.avatarAny}`} aria-hidden="true"><span>?</span></span>
          <span className={`slab ${styles.choiceName}`}>{t('flow.barber.any')}</span>
          <span className={styles.choiceText}>{t('flow.barber.anyText')}</span>
        </button>
      </li>
      {barbers.map(b => (
        <li key={b.id}>
          <button type="button" className={styles.barber} aria-pressed={selected === b.id} onClick={() => onPick(b.id)}>
            <span className={`slab ${styles.avatar}`} style={{ background: b.color }} aria-hidden="true"><span>{b.initial}</span></span>
            <span className={`slab ${styles.choiceName}`}>{b.name}</span>
            <span className={`script ${styles.tagline}`}>{b.tagline}</span>
            <span className={styles.choiceMeta}>{nextFree(b.nextFree)}</span>
          </button>
        </li>
      ))}
    </ul>
  )
}
