import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import { HoursTicket } from './HoursTicket'
import styles from './Hero.module.css'

export function Hero() {
  const { t } = useTranslation()
  return (
    <section className={styles.hero} aria-labelledby="hero-title">
      <div className={`wrap ${styles.inner}`}>
        <div className={styles.card}>
          <div className={styles.burst} aria-hidden="true">
            <div>{t('hero.burstTop')}<b>{t('hero.burstBig')}</b></div>
          </div>
          <p className={`script ${styles.kicker}`}>{t('hero.kicker')}</p>
          <h1 id="hero-title" className={`slab ${styles.title}`}>
            {t('hero.titleTop')}{' '}<br /><span>{t('hero.titleBottom')}</span>
          </h1>
          <p className={styles.text}>{t('hero.text')}</p>
          <div className={styles.actions}>
            <Link to="/book" className="btn btn-red">{t('cta.bookArrow')}</Link>
            <a href="#menu" className="btn">{t('cta.menu')}</a>
          </div>
        </div>
        <div className={styles.side}>
          <div className={styles.pole} aria-hidden="true">
            <div className={styles.poleCap} />
            <div className={styles.poleGlass}><div className={styles.poleStripes} /></div>
            <div className={styles.poleBase} />
          </div>
          <HoursTicket />
        </div>
      </div>
    </section>
  )
}
