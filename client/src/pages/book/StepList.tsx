import { Link } from 'react-router'
import { useTranslation } from 'react-i18next'
import type { BookingParams, Step } from '../../lib/booking'
import { toSearch, upToStep } from '../../lib/booking'
import styles from './Book.module.css'

const STEPS: { step: Step; key: 'service' | 'barber' | 'time' | 'details' }[] = [
  { step: 1, key: 'service' },
  { step: 2, key: 'barber' },
  { step: 3, key: 'time' },
  { step: 4, key: 'details' },
]

/** The pill row from the mockup. Finished steps are links back to that step. */
export function StepList({ current, params }: { current: Step; params: BookingParams }) {
  const { t } = useTranslation()
  return (
    <ol className={styles.steps} aria-label={t('flow.steps.label')}>
      {STEPS.map(({ step, key }) => {
        const label = t(`flow.steps.${key}`)
        if (step < current) {
          return (
            <li key={key}>
              <Link className={`${styles.step} ${styles.stepDone}`} to={{ search: toSearch(upToStep(params, step)) }}>
                <i aria-hidden="true">✓</i>
                {label}
                <span className="sr-only"> ({t('flow.steps.done')})</span>
              </Link>
            </li>
          )
        }
        return (
          <li key={key}>
            <span className={`${styles.step} ${step === current ? styles.stepNow : ''}`} aria-current={step === current ? 'step' : undefined}>
              <i aria-hidden="true">{step}</i>
              {label}
            </span>
          </li>
        )
      })}
    </ol>
  )
}
