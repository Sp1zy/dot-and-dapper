import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { useAvailableDays, useAvailableTimes } from '../../api/queries'
import { LoadError } from '../../components/LoadError'
import { currentLang } from '../../i18n'
import { dayParts, longDate } from '../../lib/booking'
import styles from './Book.module.css'

type Props = {
  service: string
  barber: string
  date?: string
  time?: string
  notice?: string
  onPickDate: (date: string, replace?: boolean) => void
  onPickTime: (time: string) => void
}

export function TimeStep({ service, barber, date, time, notice, onPickDate, onPickTime }: Props) {
  const { t } = useTranslation()
  const lang = currentLang()
  const days = useAvailableDays(service, barber)
  const times = useAvailableTimes(service, barber, date)

  const freeDays = days.data?.days.filter(d => d.freeTimes > 0) ?? []

  // No day chosen yet (or a day that isn't offered): jump to the first day with free times.
  useEffect(() => {
    if (!days.data) return
    const known = days.data.days.some(d => d.date === date)
    if ((!date || !known) && freeDays.length > 0) onPickDate(freeDays[0].date, true)
  }, [days.data, date]) // eslint-disable-line react-hooks/exhaustive-deps

  if (days.isError) return <LoadError message={t('flow.time.error')} onRetry={() => void days.refetch()} />

  const nextFreeDay = date ? freeDays.find(d => d.date > date) : undefined

  return (
    <>
      {notice && <p className={styles.notice} role="alert">{notice}</p>}

      <h3 className={styles.label} id="days-label">{t('flow.time.days')}</h3>
      {days.isPending ? (
        <div className={styles.days} aria-busy="true">
          {Array.from({ length: 7 }, (_, i) => <span key={i} className={`${styles.day} ${styles.skeleton}`} />)}
        </div>
      ) : freeDays.length === 0 ? (
        <p className={styles.empty}>{t('flow.time.noneAtAll')}</p>
      ) : (
        <ul className={styles.days} aria-labelledby="days-label">
          {days.data.days.map(d => {
            const p = dayParts(d.date, lang)
            const off = d.freeTimes === 0
            return (
              <li key={d.date}>
                <button
                  type="button"
                  className={`${styles.day} ${off ? styles.dayOff : ''}`}
                  aria-pressed={d.date === date}
                  disabled={off}
                  aria-label={`${longDate(d.date, lang)}, ${off ? t('flow.time.closed') : t('flow.time.freeCount', { count: d.freeTimes })}`}
                  onClick={() => onPickDate(d.date)}
                >
                  <small>{p.weekday}</small>
                  <b>{p.day}</b>
                  <small>{p.month}</small>
                </button>
              </li>
            )
          })}
        </ul>
      )}

      {date && freeDays.length > 0 && (
        <>
          <h3 className={styles.label} id="times-label">{t('flow.time.times', { date: longDate(date, lang) })}</h3>
          {times.isError ? (
            <LoadError message={t('flow.time.error')} onRetry={() => void times.refetch()} />
          ) : times.isPending ? (
            <div className={styles.slots} aria-busy="true">
              {Array.from({ length: 12 }, (_, i) => <span key={i} className={`${styles.slot} ${styles.skeleton}`} />)}
            </div>
          ) : times.data.times.length === 0 ? (
            <p className={styles.empty}>
              {t('flow.time.none')}{' '}
              {nextFreeDay && (
                <button type="button" className={styles.linkBtn} onClick={() => onPickDate(nextFreeDay.date)}>
                  {t('flow.time.tryNext', { date: longDate(nextFreeDay.date, lang) })}
                </button>
              )}
            </p>
          ) : (
            <ul className={styles.slots} aria-labelledby="times-label">
              {times.data.times.map(s => (
                <li key={s.start}>
                  <button type="button" className={styles.slot} aria-pressed={s.time === time} onClick={() => onPickTime(s.time)}>
                    {s.time}
                  </button>
                </li>
              ))}
            </ul>
          )}
        </>
      )}
    </>
  )
}
