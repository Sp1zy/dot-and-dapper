import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import { usePageTitle } from '../lib/usePageTitle'
import styles from './MessagePage.module.css'

export function NotFoundPage() {
  const { t } = useTranslation()
  usePageTitle(t('pageTitle.notFound'))
  return (
    <section className={styles.page} aria-labelledby="nf-title">
      <div className={styles.card}>
        <p className={`script ${styles.kicker}`}>404</p>
        <h1 id="nf-title" className={`slab ${styles.title}`}>{t('notFound.title')}</h1>
        <p className={styles.text}>{t('notFound.text')}</p>
        <Link to="/" className="btn btn-red">{t('book.back')}</Link>
      </div>
    </section>
  )
}
