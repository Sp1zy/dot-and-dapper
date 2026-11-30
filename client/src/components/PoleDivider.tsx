import styles from './PoleDivider.module.css'

type Props = { reverse?: boolean }

/** Spinning barber-pole strip used between page sections. Decorative only. */
export function PoleDivider({ reverse = false }: Props) {
  return (
    <div
      className={`${styles.divider} ${reverse ? styles.reverse : ''}`}
      aria-hidden="true"
      data-testid="pole-divider"
    />
  )
}
