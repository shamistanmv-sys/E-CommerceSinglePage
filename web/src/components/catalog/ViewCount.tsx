import { useTranslation } from 'react-i18next'
import { Eye } from 'lucide-react'
import { cn } from '@/utils/cn'
import { formatCompact } from '@/utils/format'

/** Eye icon + short view count (1,2K). The full number is in the tooltip / screen-reader label. */
export function ViewCount({ count, className }: { count: number; className?: string }) {
  const { t } = useTranslation()
  const label = t('product.views', { count })

  return (
    <span title={label} aria-label={label} className={cn('inline-flex items-center gap-1 tabular-nums', className)}>
      <Eye className="size-3.5 shrink-0" aria-hidden />
      <span aria-hidden>{formatCompact(count)}</span>
    </span>
  )
}
