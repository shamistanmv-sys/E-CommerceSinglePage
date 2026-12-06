import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { Link, Navigate, useLocation, useNavigate } from 'react-router'
import { AlertCircle, Info } from 'lucide-react'
import { z } from 'zod'
import { Logo } from '@/components/Logo'
import { Button } from '@/components/ui/Button'
import { Input, PasswordInput } from '@/components/ui/Input'
import { getErrorMessage } from '@/services/apiClient'
import { site } from '@/config/site'
import { ADMIN_ROLE } from './api'
import { useAuth } from './AuthContext'

export default function LoginPage() {
  const { t } = useTranslation()
  const { status, isAdmin, sessionExpired, login, logout } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [formError, setFormError] = useState<string | null>(null)

  const schema = z.object({
    email: z.string().trim().min(1, t('auth.validation.emailRequired')).email(t('auth.validation.emailInvalid')),
    password: z.string().min(1, t('auth.validation.passwordRequired')),
  })
  type FormValues = z.infer<typeof schema>

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<FormValues>({ resolver: zodResolver(schema), defaultValues: { email: '', password: '' } })

  const from = (location.state as { from?: string } | null)?.from ?? '/admin'

  if (status === 'authenticated' && isAdmin) return <Navigate to={from} replace />

  const onSubmit = async (values: FormValues) => {
    setFormError(null)
    try {
      const user = await login(values)
      if (!user.roles.includes(ADMIN_ROLE)) {
        logout()
        setFormError(t('auth.forbidden'))
        return
      }
      navigate(from, { replace: true })
    } catch (error) {
      setFormError(getErrorMessage(error))
    }
  }

  return (
    <div className="flex min-h-dvh bg-ink-50">
      <title>{`${t('auth.loginTitle')} | ${site.name}`}</title>
      <meta name="robots" content="noindex" />

      {/* Brand panel (desktop) */}
      <div className="relative hidden w-[44%] overflow-hidden bg-ink-900 p-12 lg:flex lg:flex-col lg:justify-between">
        <div
          aria-hidden
          className="absolute inset-0 opacity-[0.07] [background-image:repeating-linear-gradient(135deg,#fff_0_2px,transparent_2px_22px)]"
        />
        <Link to="/" className="relative">
          <Logo inverted />
        </Link>
        <div className="relative">
          <div className="mb-6 h-1.5 w-16 rounded-full bg-brand-500" />
          <p className="max-w-sm text-3xl leading-tight font-semibold text-white">{t('site.tagline')}</p>
          <p className="mt-4 text-ink-300">{t('admin.title')}</p>
        </div>
      </div>

      {/* Form */}
      <div className="flex flex-1 items-center justify-center px-4 py-12">
        <div className="w-full max-w-sm">
          <Link to="/" className="mb-10 inline-block lg:hidden">
            <Logo />
          </Link>
          <h1 className="text-2xl font-semibold text-ink-900">{t('auth.loginTitle')}</h1>
          <p className="mt-1.5 text-sm text-ink-500">{t('auth.loginSubtitle')}</p>

          {sessionExpired && !formError && (
            <div className="mt-6 flex gap-2 rounded-lg bg-amber-50 p-3 text-sm text-amber-800 ring-1 ring-amber-200">
              <Info className="mt-0.5 size-4 shrink-0" />
              {t('auth.sessionExpired')}
            </div>
          )}

          {formError && (
            <div role="alert" className="mt-6 flex gap-2 rounded-lg bg-red-50 p-3 text-sm text-red-700 ring-1 ring-red-200">
              <AlertCircle className="mt-0.5 size-4 shrink-0" />
              {formError}
            </div>
          )}

          <form onSubmit={handleSubmit(onSubmit)} noValidate className="mt-6 space-y-4">
            <Input
              label={t('auth.email')}
              type="email"
              autoComplete="username"
              autoFocus
              error={errors.email?.message}
              {...register('email')}
            />
            <PasswordInput
              label={t('auth.password')}
              autoComplete="current-password"
              error={errors.password?.message}
              {...register('password')}
            />
            <Button type="submit" size="lg" className="w-full" loading={isSubmitting}>
              {isSubmitting ? t('auth.submitting') : t('auth.submit')}
            </Button>
          </form>
        </div>
      </div>
    </div>
  )
}
