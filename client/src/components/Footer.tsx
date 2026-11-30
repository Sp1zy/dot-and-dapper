import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import styles from './Footer.module.css'

export function Footer() {
  const { t } = useTranslation()
  return (
    <footer className={`stripes-navy ${styles.footer}`}>
      <div className={`wrap ${styles.inner}`}>
        <div>
          <p className={`script ${styles.brand}`}>Dot &amp; Dapper</p>
          <p className={`mono ${styles.small}`}>{t('footer.address')}</p>
          <p className={`mono ${styles.small}`}>{t('footer.note')}</p>
        </div>
        <Link to="/book" className="btn btn-red">{t('cta.bookArrow')}</Link>
      </div>
    </footer>
  )
}
