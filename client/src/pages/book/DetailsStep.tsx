import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import styles from './Book.module.css'

export type DetailsValues = { customerName: string; phone: string; email: string }
export type FieldErrors = Partial<Record<keyof DetailsValues, string>>

type Props = {
  formId: string
  serverErrors?: FieldErrors
  failed?: boolean
  onSubmit: (values: DetailsValues) => void
}

/** Name, phone, optional email. Simple checks here; the API does the real validation. */
export function DetailsStep({ formId, serverErrors, failed, onSubmit }: Props) {
  const { t } = useTranslation()
  const [values, setValues] = useState<DetailsValues>({ customerName: '', phone: '', email: '' })
  const [errors, setErrors] = useState<FieldErrors>({})
  const shown: FieldErrors = { ...serverErrors, ...errors }
  const hasErrors = Object.values(shown).some(Boolean)

  const set = (k: keyof DetailsValues) => (e: React.ChangeEvent<HTMLInputElement>) => {
    setValues(v => ({ ...v, [k]: e.target.value }))
    setErrors(er => ({ ...er, [k]: undefined }))
  }

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const next: FieldErrors = {}
    if (values.customerName.trim().length < 2) next.customerName = t('flow.details.nameRequired')
    if (!values.phone.trim()) next.phone = t('flow.details.phoneRequired')
    setErrors(next)
    if (Object.keys(next).length > 0) {
      document.getElementById(`f-${Object.keys(next)[0]}`)?.focus()
      return
    }
    onSubmit(values)
  }

  const field = (k: keyof DetailsValues, label: string, type: string, autoComplete: string, extra?: { hint?: string; optional?: boolean }) => {
    const err = shown[k]
    const describedBy = [err && `f-${k}-err`, extra?.hint && `f-${k}-hint`].filter(Boolean).join(' ') || undefined
    return (
      <div className={styles.field}>
        <label htmlFor={`f-${k}`}>
          {label} {extra?.optional && <span className={styles.optional}>{t('flow.details.optional')}</span>}
        </label>
        <input
          id={`f-${k}`}
          name={k}
          type={type}
          autoComplete={autoComplete}
          value={values[k]}
          onChange={set(k)}
          required={!extra?.optional}
          aria-invalid={err ? true : undefined}
          aria-describedby={describedBy}
        />
        {extra?.hint && <small id={`f-${k}-hint`} className={styles.hint}>{extra.hint}</small>}
        {err && <small id={`f-${k}-err`} className={styles.error}>{err}</small>}
      </div>
    )
  }

  return (
    <form id={formId} className={styles.form} onSubmit={submit} noValidate>
      {failed && <p className={styles.notice} role="alert">{t('flow.details.failed')}</p>}
      {hasErrors && !failed && <p className="sr-only" role="alert">{t('flow.details.fixErrors')}</p>}
      {field('customerName', t('flow.details.name'), 'text', 'name')}
      {field('phone', t('flow.details.phone'), 'tel', 'tel', { hint: t('flow.details.phoneHint') })}
      {field('email', t('flow.details.email'), 'email', 'email', { optional: true })}
    </form>
  )
}
