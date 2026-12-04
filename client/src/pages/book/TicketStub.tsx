import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import styles from './Book.module.css'

type Props = {
  kicker: string
  title: string
  service?: string
  barber?: string
  when?: string
  total?: string
  children?: ReactNode
}

/** The torn-off ticket stub from the mockup: a running summary of the booking. */
export function TicketStub({ kicker, title, service, barber, when, total, children }: Props) {
  const { t } = useTranslation()
  const pending = <span className={styles.pending}>{t('flow.stub.pending')}</span>
  return (
    <aside className={styles.stub} aria-label={kicker}>
      <p className={`script ${styles.stubKicker}`}>{kicker}</p>
      <p className={`slab ${styles.stubTitle}`}>{title}</p>
      <dl>
        <div><dt>{t('flow.stub.service')}</dt><dd>{service ?? pending}</dd></div>
        <div><dt>{t('flow.stub.barber')}</dt><dd>{barber ?? pending}</dd></div>
        <div><dt>{t('flow.stub.when')}</dt><dd>{when ?? pending}</dd></div>
      </dl>
      {total && (
        <div className={styles.total}>
          <span className="mono">{t('flow.stub.total')}</span>
          <b>{total}</b>
        </div>
      )}
      {children}
    </aside>
  )
}
