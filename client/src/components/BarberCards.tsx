import { useTranslation } from 'react-i18next'
import { useBarbers, useServices } from '../api/queries'
import { currentLang } from '../i18n'
import { describeNextFree } from '../lib/time'
import { LoadError } from './LoadError'
import { SectionHead } from './SectionHead'
import styles from './BarberCards.module.css'

export function BarberCards() {
  const { t } = useTranslation()
  const lang = currentLang()
  const barbers = useBarbers(lang)
  const services = useServices(lang)
  const serviceName = (id: string) => services.data?.find(s => s.id === id)?.name ?? id

  const nextFree = (iso: string | null) => {
    if (!iso) return t('barbers.noneSoon')
    const label = describeNextFree(iso, new Date(), lang)
    const day = label.kind === 'date' ? label.date : t(`barbers.${label.kind}`)
    return `${day} ${label.time}`
  }

  return (
    <section id="barbers" className={`stripes-navy ${styles.section}`} aria-labelledby="barbers-title">
      <div className="wrap">
        <SectionHead id="barbers-title" kicker={t('barbers.kicker')} title={t('barbers.title')} variant="dark" />
        {barbers.isError ? (
          <div className={styles.error}>
            <LoadError message={t('barbers.error')} onRetry={() => void barbers.refetch()} />
          </div>
        ) : (
          <ul className={styles.grid} aria-busy={barbers.isPending}>
            {barbers.isPending
              ? Array.from({ length: 3 }, (_, i) => <li key={i} className={styles.skeleton} />)
              : barbers.data.map(b => (
                  <li key={b.id}>
                    <article className={styles.card} aria-labelledby={`barber-${b.id}`}>
                      <div className={`slab ${styles.avatar}`} style={{ background: b.color }} aria-hidden="true">
                        <span>{b.initial}</span>
                      </div>
                      <h3 id={`barber-${b.id}`} className={`slab ${styles.name}`}>{b.name}</h3>
                      <p className={`script ${styles.tagline}`}>{b.tagline}</p>
                      <ul className={styles.tags}>
                        {b.services.slice(0, 3).map(s => <li key={s} className={styles.tag}>{serviceName(s)}</li>)}
                      </ul>
                      <p className={styles.next}>
                        {t('barbers.nextFree')} <b>{nextFree(b.nextFree)}</b>
                      </p>
                    </article>
                  </li>
                ))}
          </ul>
        )}
      </div>
    </section>
  )
}
