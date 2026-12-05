import type { ReactNode } from 'react'
import { AlertTriangle, PackageOpen } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { getErrorMessage } from '@/services/apiClient'
import { Button } from './Button'

export function EmptyState({ title, text, action, icon }: { title: string; text?: string; action?: ReactNode; icon?: ReactNode }) {
  return (
    <div className="flex flex-col items-center justify-center px-6 py-14 text-center">
      <div className="mb-4 flex size-12 items-center justify-center rounded-full bg-ink-100 text-ink-500">
        {icon ?? <PackageOpen className="size-6" />}
      </div>
      <p className="font-medium text-ink-900">{title}</p>
      {text && <p className="mt-1 max-w-sm text-sm text-ink-500">{text}</p>}
      {action && <div className="mt-5">{action}</div>}
    </div>
  )
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const { t } = useTranslation()
  return (
    <div role="alert" className="flex flex-col items-center justify-center px-6 py-14 text-center">
      <div className="mb-4 flex size-12 items-center justify-center rounded-full bg-red-50 text-red-600">
        <AlertTriangle className="size-6" />
      </div>
      <p className="font-medium text-ink-900">{t('common.errorTitle')}</p>
      <p className="mt-1 max-w-sm text-sm text-ink-500">{getErrorMessage(error)}</p>
      {onRetry && (
        <Button variant="secondary" className="mt-5" onClick={onRetry}>
          {t('common.retry')}
        </Button>
      )}
    </div>
  )
}
