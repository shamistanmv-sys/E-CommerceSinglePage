import { LoaderCircle } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { cn } from '@/utils/cn'

export function Spinner({ className }: { className?: string }) {
  return <LoaderCircle aria-hidden className={cn('size-5 animate-spin', className)} />
}

export function PageLoader() {
  const { t } = useTranslation()
  return (
    <div role="status" className="flex min-h-[40vh] items-center justify-center gap-3 text-ink-500">
      <Spinner className="size-6 text-brand-500" />
      <span className="text-sm">{t('common.loading')}</span>
    </div>
  )
}
