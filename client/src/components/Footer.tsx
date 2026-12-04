import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import { useMotionPaused } from '../lib/motion'
import styles from './Footer.module.css'

export function Footer() {
  const { t } = useTranslation()
  const [paused, setPaused] = useMotionPaused()
  return (
    <footer className={`stripes-navy ${styles.footer}`}>
      <div className={`wrap ${styles.inner}`}>
        <div>
          <p className={`script ${styles.brand}`}>Dot &amp; Dapper</p>
          <p className={`mono ${styles.small}`}>{t('footer.address')}</p>
          <p className={`mono ${styles.small}`}>{t('footer.note')}</p>
        </div>
        <div className={styles.actions}>
          <button type="button" className={styles.motion} aria-pressed={paused} onClick={() => setPaused(p => !p)}>
            <span aria-hidden="true">{paused ? '▶' : '❚❚'}</span> {paused ? t('motion.play') : t('motion.pause')}
          </button>
          <Link to="/book" className="btn btn-red">{t('cta.bookArrow')}</Link>
        </div>
      </div>
    </footer>
  )
}
