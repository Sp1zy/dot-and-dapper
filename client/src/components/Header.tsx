import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import { LangSwitch } from './LangSwitch'
import styles from './Header.module.css'

export function Header() {
  const { t } = useTranslation()
  return (
    <header className={styles.nav}>
      <div className={`wrap ${styles.inner}`}>
        <Link to="/" className={styles.logo} aria-label="Dot & Dapper — home">
          <span className={`slab ${styles.badge}`} aria-hidden="true">D&amp;D</span>
          <span className={styles.logoText}>
            <b className="slab">Dot &amp; Dapper</b>
            <small>{t('tagline')}</small>
          </span>
        </Link>
        <nav className={styles.links} aria-label="Main">
          <a href="/#menu">{t('nav.services')}</a>
          <a href="/#barbers">{t('nav.barbers')}</a>
          <a href="/#book">{t('nav.book')}</a>
        </nav>
        <div className={styles.right}>
          <LangSwitch />
          <Link to="/book" className={`btn ${styles.bookBtn}`}>{t('cta.book')}</Link>
        </div>
      </div>
    </header>
  )
}
