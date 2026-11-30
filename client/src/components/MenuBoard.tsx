import { useTranslation } from 'react-i18next'
import { useServices } from '../api/queries'
import { currentLang } from '../i18n'
import { LoadError } from './LoadError'
import { SectionHead } from './SectionHead'
import styles from './MenuBoard.module.css'

export function MenuBoard() {
  const { t } = useTranslation()
  const { data, isPending, isError, refetch } = useServices(currentLang())

  return (
    <section id="menu" className={styles.section} aria-labelledby="menu-title">
      <div className="wrap">
        <SectionHead id="menu-title" kicker={t('menu.kicker')} title={t('menu.title')} />
        {isError ? (
          <LoadError message={t('menu.error')} onRetry={() => void refetch()} />
        ) : (
          <ul className={styles.board} aria-busy={isPending}>
            {isPending
              ? Array.from({ length: 6 }, (_, i) => <li key={i} className={styles.skeleton} />)
              : data.map(s => (
                  <li key={s.id} className={styles.item}>
                    <div className={styles.row}>
                      <h3 className="slab">{s.name}</h3>
                      <span className={styles.lead} aria-hidden="true" />
                      <span className={styles.price}>{s.priceSek} kr</span>
                    </div>
                    <p className={styles.desc}>{s.description}</p>
                    <small className={styles.meta}>{t('menu.minutes', { count: s.durationMinutes })}</small>
                  </li>
                ))}
          </ul>
        )}
      </div>
    </section>
  )
}
