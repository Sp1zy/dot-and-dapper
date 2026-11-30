import styles from './SectionHead.module.css'

type Props = { id: string; kicker: string; title: string; variant?: 'plain' | 'boxed' | 'dark' }

export function SectionHead({ id, kicker, title, variant = 'plain' }: Props) {
  const cls = [styles.head, variant === 'boxed' && styles.boxed, variant === 'dark' && styles.dark].filter(Boolean).join(' ')
  return (
    <div className={cls}>
      <p className={`script ${styles.kicker}`}>{kicker}</p>
      <h2 id={id} className={`slab ${styles.title}`}>{title}</h2>
    </div>
  )
}
