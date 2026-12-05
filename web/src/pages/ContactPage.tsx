import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { CheckCircle2, Clock, Mail, MapPin, Phone } from 'lucide-react'
import { z } from 'zod'
import { Breadcrumbs } from '@/components/catalog/Breadcrumbs'
import { Button } from '@/components/ui/Button'
import { Textarea } from '@/components/ui/FormControls'
import { Input } from '@/components/ui/Input'
import { site } from '@/config/site'
import { catalogApi } from '@/features/catalog/api'
import { getErrorMessage, getFieldErrors } from '@/services/apiClient'

export default function ContactPage() {
  const { t } = useTranslation()
  const [sent, setSent] = useState(false)

  // Same rules as the API's CreateContactMessageRequestValidator.
  const schema = z.object({
    name: z.string().trim().min(1, t('contact.validation.name')).max(120, t('admin.validation.maxLength', { count: 120 })),
    email: z
      .string()
      .trim()
      .min(1, t('auth.validation.emailRequired'))
      .email(t('auth.validation.emailInvalid'))
      .max(200, t('admin.validation.maxLength', { count: 200 })),
    phone: z
      .string()
      .trim()
      .max(40, t('admin.validation.maxLength', { count: 40 }))
      .regex(/^[0-9+()\-\s]*$/, t('contact.validation.phone')),
    subject: z.string().trim().max(200, t('admin.validation.maxLength', { count: 200 })),
    message: z
      .string()
      .trim()
      .min(10, t('contact.validation.messageMin'))
      .max(4000, t('admin.validation.maxLength', { count: 4000 })),
  })
  type FormValues = z.infer<typeof schema>

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { name: '', email: '', phone: '', subject: '', message: '' },
  })

  const onSubmit = async (values: FormValues) => {
    try {
      await catalogApi.sendContactMessage({
        name: values.name,
        email: values.email,
        phone: values.phone || undefined,
        subject: values.subject || undefined,
        message: values.message,
      })
      reset()
      setSent(true)
    } catch (error) {
      const fieldErrors = getFieldErrors(error)
      const known = (['name', 'email', 'phone', 'subject', 'message'] as const).filter((f) => fieldErrors[f])
      known.forEach((field) => setError(field, { message: fieldErrors[field] }))
      if (known.length === 0) setError('root', { message: getErrorMessage(error) })
    }
  }

  const phoneHref = `tel:${site.contact.phone.replace(/\s/g, '')}`
  const details = [
    { icon: <Phone className="size-5" />, label: t('contact.phone'), value: site.contact.phone, href: phoneHref },
    { icon: <Mail className="size-5" />, label: t('contact.email'), value: site.contact.email, href: `mailto:${site.contact.email}` },
    { icon: <MapPin className="size-5" />, label: t('contact.address'), value: site.contact.address },
    { icon: <Clock className="size-5" />, label: t('contact.hours'), value: site.contact.workingHours },
  ]

  return (
    <div className="mx-auto max-w-7xl px-4 py-6 sm:px-6 sm:py-8">
      <title>{`${t('nav.contact')} | ${site.name}`}</title>
      <meta name="description" content={t('contact.metaDescription', { name: site.name })} />

      <Breadcrumbs items={[{ label: t('nav.contact') }]} />

      <div className="mt-6 mb-8">
        <div className="mb-3 h-1 w-10 rounded-full bg-brand-500" />
        <h1 className="text-3xl font-bold tracking-tight text-ink-900 sm:text-4xl">{t('contact.title')}</h1>
        <p className="mt-3 max-w-2xl text-lg text-ink-500">{t('contact.subtitle')}</p>
      </div>

      <div className="grid gap-8 lg:grid-cols-5">
        <div className="space-y-3 lg:col-span-2">
          {details.map((item) => {
            const content = (
              <>
                <span className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-brand-50 text-brand-600">
                  {item.icon}
                </span>
                <span>
                  <span className="block text-sm text-ink-500">{item.label}</span>
                  <span className="block font-medium text-ink-900">{item.value}</span>
                </span>
              </>
            )
            return item.href ? (
              <a key={item.label} href={item.href} className="flex items-center gap-4 rounded-xl border border-ink-100 p-4 hover:border-brand-300">
                {content}
              </a>
            ) : (
              <div key={item.label} className="flex items-center gap-4 rounded-xl border border-ink-100 p-4">
                {content}
              </div>
            )
          })}
        </div>

        <div className="rounded-2xl border border-ink-100 p-6 shadow-xs sm:p-8 lg:col-span-3">
          {sent ? (
            <div role="status" className="flex flex-col items-center py-10 text-center">
              <CheckCircle2 className="size-14 text-emerald-500" />
              <h2 className="mt-4 text-xl font-semibold text-ink-900">{t('contact.sentTitle')}</h2>
              <p className="mt-2 max-w-sm text-ink-500">{t('contact.sentText')}</p>
              <Button variant="secondary" className="mt-6" onClick={() => setSent(false)}>
                {t('contact.sendAnother')}
              </Button>
            </div>
          ) : (
            <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
              <h2 className="text-lg font-semibold text-ink-900">{t('contact.formTitle')}</h2>
              <div className="grid gap-4 sm:grid-cols-2">
                <Input label={t('contact.name')} autoComplete="name" error={errors.name?.message} {...register('name')} />
                <Input
                  label={t('contact.email')}
                  type="email"
                  autoComplete="email"
                  error={errors.email?.message}
                  {...register('email')}
                />
                <Input
                  label={t('contact.phoneOptional')}
                  type="tel"
                  autoComplete="tel"
                  error={errors.phone?.message}
                  {...register('phone')}
                />
                <Input label={t('contact.subjectOptional')} error={errors.subject?.message} {...register('subject')} />
              </div>
              <Textarea label={t('contact.message')} rows={6} error={errors.message?.message} {...register('message')} />
              {errors.root?.message && (
                <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
                  {errors.root.message}
                </p>
              )}
              <Button type="submit" size="lg" loading={isSubmitting} className="w-full sm:w-auto">
                {t('contact.submit')}
              </Button>
            </form>
          )}
        </div>
      </div>
    </div>
  )
}
