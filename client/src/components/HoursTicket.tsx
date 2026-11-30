import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useShop } from '../api/queries'
import { getOpenStatus, groupHours, shortTime } from '../lib/time'
import styles from './HoursTicket.module.css'

/** Re-render every minute so "Open now" flips at closing time without a reload. */
function useNow(intervalMs = 60_000) {
  const [now, setNow] = useState(() => new Date())
  useEffect(() => {
    const id = setInterval(() => setNow(new Date()), intervalMs)
    return () => clearInterval(id)
  }, [intervalMs])
  return now
}

export function HoursTicket() {
  const { t } = useTranslation()
  const { data: shop, isPending, isError } = useShop()
  const now = useNow()

  if (isError) return null // the rest of the page is still useful without hours

  const status = shop ? getOpenStatus(shop.openingHours, now) : null
  const capitalize = (s: string) => s.charAt(0).toUpperCase() + s.slice(1) // Swedish day names are lowercase
  const dayLabel = (from: string, to: string) =>
    from === to ? capitalize(t(`days.${from}`)) : `${t(`daysShort.${from}`)} – ${t(`daysShort.${to}`)}`

  return (
    <aside className={styles.ticket} aria-labelledby="hours-title">
      <h2 id="hours-title" className={`slab ${styles.title}`}>{t('hours.title')}</h2>
      {isPending ? (
        <div aria-busy="true" aria-label={t('common.loading')}>
          {[0, 1, 2].map(i => <div key={i} className={styles.skeleton} />)}
        </div>
      ) : (
        <ul className={styles.list}>
          {groupHours(shop.openingHours).map(g => (
            <li key={g.from}>
              <span>{dayLabel(g.from, g.to)}</span>
              <b>{g.open && g.close ? `${shortTime(g.open)} – ${shortTime(g.close)}` : t('hours.closed')}</b>
            </li>
          ))}
        </ul>
      )}
      {status && (
        <span className={`${styles.pill} ${status.open ? styles.open : styles.closed}`} role="status">
          <i aria-hidden="true" />
          {status.open
            ? t('hours.openUntil', { time: status.until })
            : t('hours.closedOpens', {
                day: status.opensIn === 0 ? t('hours.today') : status.opensIn === 1 ? t('hours.tomorrow') : t(`days.${status.day}`),
                time: status.at,
              })}
        </span>
      )}
    </aside>
  )
}
