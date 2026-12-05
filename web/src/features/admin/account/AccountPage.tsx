import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { toast } from 'sonner'
import { z } from 'zod'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { Button } from '@/components/ui/Button'
import { Card, CardHeader } from '@/components/ui/Card'
import { PasswordInput } from '@/components/ui/Input'
import { authApi } from '@/features/auth/api'
import { useAuth } from '@/features/auth/AuthContext'
import { getErrorMessage, getFieldErrors } from '@/services/apiClient'

export default function AccountPage() {
  const { t } = useTranslation()
  const { user } = useAuth()

  // Same rules as the API's ChangePasswordRequestValidator.
  const schema = z
    .object({
      currentPassword: z.string().min(1, t('admin.account.validation.currentRequired')),
      newPassword: z
        .string()
        .min(10, t('admin.account.validation.minLength'))
        .regex(/[A-Z]/, t('admin.account.validation.upper'))
        .regex(/[a-z]/, t('admin.account.validation.lower'))
        .regex(/[0-9]/, t('admin.account.validation.digit')),
      confirmPassword: z.string(),
    })
    .refine((v) => v.newPassword === v.confirmPassword, {
      path: ['confirmPassword'],
      message: t('admin.account.validation.mismatch'),
    })
    .refine((v) => v.newPassword !== v.currentPassword, {
      path: ['newPassword'],
      message: t('admin.account.validation.sameAsCurrent'),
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
    defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' },
  })

  const onSubmit = async (values: FormValues) => {
    try {
      await authApi.changePassword({ currentPassword: values.currentPassword, newPassword: values.newPassword })
      reset()
      toast.success(t('admin.account.changed'))
    } catch (error) {
      const fieldErrors = getFieldErrors(error)
      const known = (['currentPassword', 'newPassword'] as const).filter((f) => fieldErrors[f])
      known.forEach((field) => setError(field, { message: fieldErrors[field] }))
      if (known.length === 0) toast.error(getErrorMessage(error))
    }
  }

  return (
    <>
      <AdminPageHeader title={t('admin.account.title')} subtitle={t('admin.account.subtitle')} />

      <div className="grid max-w-2xl gap-6">
        <Card>
          <CardHeader title={t('admin.account.profile')} />
          <dl className="grid gap-3 p-5 text-sm sm:grid-cols-3">
            <dt className="text-ink-500">{t('admin.account.fullName')}</dt>
            <dd className="font-medium text-ink-900 sm:col-span-2">{user?.fullName || '—'}</dd>
            <dt className="text-ink-500">{t('auth.email')}</dt>
            <dd className="font-medium text-ink-900 sm:col-span-2">{user?.email}</dd>
          </dl>
        </Card>

        <Card>
          <CardHeader title={t('admin.account.changePassword')} />
          <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4 p-5">
            <PasswordInput
              label={t('admin.account.currentPassword')}
              autoComplete="current-password"
              error={errors.currentPassword?.message}
              {...register('currentPassword')}
            />
            <PasswordInput
              label={t('admin.account.newPassword')}
              hint={t('admin.account.passwordRules')}
              autoComplete="new-password"
              error={errors.newPassword?.message}
              {...register('newPassword')}
            />
            <PasswordInput
              label={t('admin.account.confirmPassword')}
              autoComplete="new-password"
              error={errors.confirmPassword?.message}
              {...register('confirmPassword')}
            />
            <div className="flex justify-end">
              <Button type="submit" loading={isSubmitting}>
                {t('admin.account.submit')}
              </Button>
            </div>
          </form>
        </Card>
      </div>
    </>
  )
}
