import { useEffect, useRef } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router'
import { useTranslation } from 'react-i18next'
import { ApiError } from '../api/client'
import { useAvailableTimes, useBarbers, useCreateBooking, useServices } from '../api/queries'
import { LoadError } from '../components/LoadError'
import { PoleDivider } from '../components/PoleDivider'
import { SectionHead } from '../components/SectionHead'
import { currentLang } from '../i18n'
import { currentStep, formatPrice, longDate, readParams, toSearch, withChoice, type BookingParams } from '../lib/booking'
import { BarberStep } from './book/BarberStep'
import { DetailsStep, type DetailsValues, type FieldErrors } from './book/DetailsStep'
import { ServiceStep } from './book/ServiceStep'
import { StepList } from './book/StepList'
import { TicketStub } from './book/TicketStub'
import { TimeStep } from './book/TimeStep'
import { usePageTitle } from '../lib/usePageTitle'
import styles from './book/Book.module.css'

const FORM_ID = 'booking-details'
type Notice = 'taken' | 'notBookable'

/**
 * The booking flow: service → barber → day & time → details → confirmed ticket.
 * Every choice is stored in the URL, so refresh, the back button and shared links all work.
 */
export function BookPage() {
  const { t } = useTranslation()
  const lang = currentLang()
  const navigate = useNavigate()
  const location = useLocation()
  const [searchParams] = useSearchParams()
  const params = readParams(searchParams)
  const notice = (location.state as { notice?: Notice } | null)?.notice

  const services = useServices(lang)
  const barbers = useBarbers(lang, params.service)
  const times = useAvailableTimes(params.service, params.barber, params.date)
  const create = useCreateBooking()

  const service = services.data?.find(s => s.id === params.service)
  const barber = barbers.data?.find(b => b.id === params.barber)
  const step = currentStep(params, {
    service: services.data ? !!service : undefined,
    barber: params.barber === 'any' ? true : barbers.data ? !!barber : undefined,
  })
  const slot = times.data?.times.find(s => s.time === params.time)

  const choose = (key: keyof BookingParams, value: string, replace = false) =>
    navigate({ search: toSearch(withChoice(params, key, value)) }, { replace })

  const backToTimes = (why: Notice) =>
    navigate({ search: toSearch(withChoice(params, 'date', params.date)) }, { state: { notice: why } })

  // A time from an old link or another tab that is no longer free: send them back to pick again.
  useEffect(() => {
    if (step === 4 && times.data && !slot && create.isIdle) backToTimes('taken')
  }, [step, times.data, slot]) // eslint-disable-line react-hooks/exhaustive-deps

  // Move focus to the new step's heading so keyboard and screen-reader users follow along.
  const heading = useRef<HTMLHeadingElement>(null)
  const firstRender = useRef(true)
  useEffect(() => {
    if (firstRender.current) {
      firstRender.current = false
      return
    }
    heading.current?.focus()
  }, [step])

  const submit = (values: DetailsValues) => {
    if (!service || !slot || !params.barber) return
    create.mutate(
      {
        serviceId: service.id,
        barberId: params.barber,
        start: slot.start,
        customerName: values.customerName.trim(),
        phone: values.phone.trim(),
        email: values.email.trim() || undefined,
        language: lang,
      },
      {
        onSuccess: res => navigate(res.managePath, { state: { justBooked: true } }),
        onError: err => {
          if (err instanceof ApiError && err.status === 409) backToTimes('taken')
          else if (err instanceof ApiError && err.status === 422) backToTimes('notBookable')
        },
      },
    )
  }

  const err = create.error instanceof ApiError ? create.error : undefined
  const serverErrors: FieldErrors | undefined =
    err?.status === 400 && err.problem?.errors
      ? {
          customerName: err.problem.errors.customerName?.[0],
          phone: err.problem.errors.phone?.[0],
          email: err.problem.errors.email?.[0],
        }
      : undefined
  const failed = create.isError && !serverErrors && !(err && [409, 422].includes(err.status))

  const titles = { 1: t('flow.service.title'), 2: t('flow.barber.title'), 3: t('flow.time.title'), 4: t('flow.details.title') }
  usePageTitle(titles[step], t('pageTitle.book'))
  const barberName = params.barber === 'any' ? t('flow.barber.any') : barber?.name
  const when = params.date && params.time ? `${longDate(params.date, lang)} · ${params.time}` : undefined

  let body: React.ReactNode
  if (services.isError) body = <LoadError message={t('menu.error')} onRetry={() => void services.refetch()} />
  else if (services.isPending) body = <div className={styles.loading} aria-busy="true">{t('common.loading')}</div>
  else if (step === 1) body = <ServiceStep services={services.data} selected={params.service} onPick={id => choose('service', id)} />
  else if (step === 2) {
    body = barbers.isError ? (
      <LoadError message={t('flow.barber.error')} onRetry={() => void barbers.refetch()} />
    ) : barbers.isPending ? (
      <div className={styles.loading} aria-busy="true">{t('common.loading')}</div>
    ) : (
      <BarberStep barbers={barbers.data} selected={params.barber} onPick={id => choose('barber', id)} />
    )
  } else if (step === 3) {
    body = (
      <TimeStep
        service={params.service!}
        barber={params.barber!}
        date={params.date}
        time={params.time}
        notice={notice ? t(`flow.time.${notice}`) : undefined}
        onPickDate={(d, replace) => choose('date', d, replace)}
        onPickTime={time => choose('time', time)}
      />
    )
  } else body = <DetailsStep formId={FORM_ID} serverErrors={serverErrors} failed={failed} onSubmit={submit} />

  return (
    <>
      <section className={`stripes-soft ${styles.page}`} aria-labelledby="book-title">
        <div className="wrap">
          <SectionHead id="book-title" kicker={t('flow.kicker')} title={t('flow.title')} variant="boxed" level={1} />
          <div className={styles.ticket}>
            <div className={styles.main}>
              <StepList current={step} params={params} />
              <h2 ref={heading} tabIndex={-1} className={`slab ${styles.stepTitle}`}>{titles[step]}</h2>
              {body}
            </div>
            <TicketStub
              kicker={t('flow.stub.kicker')}
              title={t('flow.stub.title')}
              service={service?.name}
              barber={step > 2 ? barberName : undefined}
              when={step === 4 ? when : undefined}
              total={service ? formatPrice(service.priceSek, lang) : undefined}
            >
              {step === 4 && (
                <>
                  <button type="submit" form={FORM_ID} className={`btn btn-navy ${styles.confirm}`} disabled={create.isPending || !slot}>
                    {create.isPending ? t('flow.stub.sending') : t('flow.stub.confirm')}
                  </button>
                  <p className={styles.fine}>{t('flow.stub.fine')}</p>
                </>
              )}
            </TicketStub>
          </div>
        </div>
      </section>
      <PoleDivider />
    </>
  )
}
