import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import { PoleDivider } from '../components/PoleDivider'
import styles from './MessagePage.module.css'

/** Placeholder until the booking flow lands in milestone 5. */
export function BookPage() {
  const { t } = useTranslation()
  return (
    <>
      <section className={styles.page} aria-labelledby="soon-title">
        <div className={styles.card}>
          <p className={`script ${styles.kicker}`}>{t('book.soonKicker')}</p>
          <h1 id="soon-title" className={`slab ${styles.title}`}>{t('book.soonTitle')}</h1>
          <p className={styles.text}>{t('book.soonText')}</p>
          <Link to="/" className="btn btn-red">{t('book.back')}</Link>
        </div>
      </section>
      <PoleDivider />
    </>
  )
}
