import { useTranslation } from 'react-i18next'
import styles from './LoadError.module.css'

export function LoadError({ message, onRetry }: { message: string; onRetry: () => void }) {
  const { t } = useTranslation()
  return (
    <div className={styles.box} role="alert">
      <p>{message}</p>
      <button type="button" className="btn" onClick={onRetry}>{t('common.retry')}</button>
    </div>
  )
}
