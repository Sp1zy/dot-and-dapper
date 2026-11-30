import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import { SectionHead } from './SectionHead'
import styles from './BookingCta.module.css'

export function BookingCta() {
  const { t } = useTranslation()
  return (
    <section id="book" className={`stripes-soft ${styles.section}`} aria-labelledby="book-title">
      <div className="wrap">
        <SectionHead id="book-title" kicker={t('book.kicker')} title={t('book.title')} variant="boxed" />
        <div className={styles.ticket}>
          <div className={styles.main}>
            <ol className={styles.steps}>
              <li>{t('book.step1')}</li>
              <li>{t('book.step2')}</li>
              <li>{t('book.step3')}</li>
            </ol>
            <p className={styles.text}>{t('book.text')}</p>
          </div>
          <div className={styles.stub}>
            <p className={`script ${styles.stubKicker}`}>Dot &amp; Dapper</p>
            <Link to="/book" className="btn btn-navy">{t('cta.start')}</Link>
          </div>
        </div>
      </div>
    </section>
  )
}
