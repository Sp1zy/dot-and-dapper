import { useState } from 'react'
import { Link, useLocation, useParams, useSearchParams } from 'react-router'
import { useTranslation } from 'react-i18next'
import { ApiError } from '../api/client'
import { useBooking, useCancelBooking } from '../api/queries'
import { LoadError } from '../components/LoadError'
import { PoleDivider } from '../components/PoleDivider'
import { currentLang } from '../i18n'
import { formatPrice, formatWhen } from '../lib/booking'
import { TicketStub } from './book/TicketStub'
import book from './book/Book.module.css'
import msg from './MessagePage.module.css'
import { usePageTitle } from '../lib/usePageTitle'
import styles from './ManageBookingPage.module.css'

/**
 * /booking/:code?token=… — the confirmation ticket right after booking, and the private
 * "view or cancel" page later. The token in the link is the only key; there are no accounts.
 */
export function ManageBookingPage() {
  const { t } = useTranslation()
  const lang = currentLang()
  const { code = '' } = useParams()
  const [searchParams] = useSearchParams()
  const token = searchParams.get('token')
  const justBooked = !!(useLocation().state as { justBooked?: boolean } | null)?.justBooked

  const booking = useBooking(code, token, lang)
  const cancel = useCancelBooking(code, token)
  const [confirming, setConfirming] = useState(false)
  usePageTitle(code, t('pageTitle.manage'))

  const notFound = !token || (booking.error instanceof ApiError && booking.error.status === 404)
  if (notFound) {
    return (
      <>
        <section className={msg.page} aria-labelledby="nf-title">
          <div className={msg.card}>
            <h1 id="nf-title" className={`slab ${msg.title}`}>{t('manage.notFoundTitle')}</h1>
            <p className={msg.text}>{t('manage.notFoundText')}</p>
            <Link to="/book" className="btn btn-red">{t('manage.bookAgain')}</Link>
          </div>
        </section>
        <PoleDivider />
      </>
    )
  }

  const b = booking.data
  const cancelled = b?.status === 'cancelled'
  const tooLate = cancel.error instanceof ApiError && cancel.error.status === 409

  return (
    <>
      <section className={`stripes-soft ${book.page}`} aria-labelledby="manage-title">
        <div className="wrap">
          {booking.isError ? (
            <LoadError message={t('manage.error')} onRetry={() => void booking.refetch()} />
          ) : !b ? (
            <div className={book.loading} aria-busy="true">{t('common.loading')}</div>
          ) : (
            <div className={`${book.ticket} ${styles.ticket}`}>
              <div className={book.main}>
                <p className={`script ${styles.kicker}`}>{justBooked ? t('manage.bookedKicker') : t('manage.kicker')}</p>
                <h1 id="manage-title" className={`slab ${styles.title}`}>
                  {justBooked ? t('manage.bookedTitle') : t('manage.title', { code: b.code })}
                </h1>

                <dl className={styles.facts}>
                  <div className={styles.code}><dt>{t('manage.code')}</dt><dd className="mono">{b.code}</dd></div>
                  <div><dt>{t('manage.name')}</dt><dd>{b.customerName}</dd></div>
                  <div><dt>{t('manage.phone')}</dt><dd>{b.phone}</dd></div>
                </dl>

                {cancelled ? (
                  <p className={styles.cancelled} role="status">{t('manage.cancelledText')}</p>
                ) : (
                  <p className={styles.keep}>{t('manage.keepLink')}</p>
                )}

                <div className={styles.actions}>
                  {!cancelled && b.canCancel && !tooLate && (
                    confirming ? (
                      <div className={styles.confirm} role="group" aria-labelledby="cancel-q">
                        <p id="cancel-q"><b>{t('manage.cancelConfirm')}</b></p>
                        <button type="button" className="btn btn-red" disabled={cancel.isPending} onClick={() => cancel.mutate()}>
                          {cancel.isPending ? t('manage.cancelling') : t('manage.cancelYes')}
                        </button>
                        <button type="button" className="btn" onClick={() => setConfirming(false)}>{t('manage.cancelNo')}</button>
                      </div>
                    ) : (
                      <button type="button" className="btn" onClick={() => setConfirming(true)}>{t('manage.cancel')}</button>
                    )
                  )}
                  {!cancelled && (!b.canCancel || tooLate) && (
                    <p className={styles.note}>{t('manage.tooLate', { when: formatWhen(b.cancelDeadline, lang) })}</p>
                  )}
                  {cancel.isError && !tooLate && <p className={styles.note} role="alert">{t('manage.cancelFailed')}</p>}
                  {(cancelled || justBooked) && <Link to="/book" className="btn btn-red">{t('manage.bookAgain')}</Link>}
                </div>
              </div>

              <TicketStub
                kicker={t('flow.stub.kicker')}
                title={b.code}
                service={`${b.service.name} · ${t('menu.minutes', { count: b.service.durationMinutes })}`}
                barber={b.barber.name}
                when={formatWhen(b.start, lang)}
                total={formatPrice(b.priceSek, lang)}
              >
                {cancelled && <span className={`slab ${styles.stamp}`}>{t('manage.cancelledStamp')}</span>}
                {!cancelled && b.canCancel && <p className={book.fine}>{t('flow.stub.fine')}</p>}
              </TicketStub>
            </div>
          )}
        </div>
      </section>
      <PoleDivider />
    </>
  )
}
