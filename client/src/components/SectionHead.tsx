import styles from './SectionHead.module.css'

type Props = { id: string; kicker: string; title: string; variant?: 'plain' | 'boxed' | 'dark'; level?: 1 | 2 }

export function SectionHead({ id, kicker, title, variant = 'plain', level = 2 }: Props) {
  const Heading = level === 1 ? 'h1' : 'h2'
  const cls = [styles.head, variant === 'boxed' && styles.boxed, variant === 'dark' && styles.dark].filter(Boolean).join(' ')
  return (
    <div className={cls}>
      <p className={`script ${styles.kicker}`}>{kicker}</p>
      <Heading id={id} className={`slab ${styles.title}`}>{title}</Heading>
    </div>
  )
}
