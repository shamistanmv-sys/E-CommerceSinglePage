import { useTranslation } from 'react-i18next'
import { ChevronLeft, ChevronRight } from 'lucide-react'
import { cn } from '@/utils/cn'

/** Page numbers to show: always first/last, current ±1, gaps as null. */
function pageItems(page: number, totalPages: number): Array<number | null> {
  const pages = new Set([1, totalPages, page - 1, page, page + 1].filter((p) => p >= 1 && p <= totalPages))
  const sorted = [...pages].sort((a, b) => a - b)
  const items: Array<number | null> = []
  sorted.forEach((p, i) => {
    if (i > 0 && p - sorted[i - 1] > 1) items.push(null)
    items.push(p)
  })
  return items
}

export function Pagination({
  page,
  totalPages,
  onChange,
  className,
}: {
  page: number
  totalPages: number
  onChange: (page: number) => void
  className?: string
}) {
  const { t } = useTranslation()
  if (totalPages <= 1) return null

  const itemClass = 'flex h-9 min-w-9 items-center justify-center rounded-lg px-2 text-sm font-medium transition-colors'

  return (
    <nav aria-label={t('pagination.label')} className={cn('flex items-center justify-center gap-1', className)}>
      <button
        type="button"
        onClick={() => onChange(page - 1)}
        disabled={page <= 1}
        className={cn(itemClass, 'text-ink-600 hover:bg-ink-100 disabled:opacity-40 disabled:hover:bg-transparent')}
        aria-label={t('pagination.previous')}
      >
        <ChevronLeft className="size-4" />
      </button>
      {pageItems(page, totalPages).map((p, i) =>
        p === null ? (
          <span key={`gap-${i}`} className="px-1 text-ink-400">
            …
          </span>
        ) : (
          <button
            key={p}
            type="button"
            onClick={() => onChange(p)}
            aria-current={p === page ? 'page' : undefined}
            className={cn(itemClass, p === page ? 'bg-ink-900 text-white' : 'text-ink-700 hover:bg-ink-100')}
          >
            {p}
          </button>
        ),
      )}
      <button
        type="button"
        onClick={() => onChange(page + 1)}
        disabled={page >= totalPages}
        className={cn(itemClass, 'text-ink-600 hover:bg-ink-100 disabled:opacity-40 disabled:hover:bg-transparent')}
        aria-label={t('pagination.next')}
      >
        <ChevronRight className="size-4" />
      </button>
    </nav>
  )
}
