import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ChevronRight } from 'lucide-react'

export interface BreadcrumbItem {
  label: string
  to?: string
}

/** Home › … › current page. The last item is plain text. */
export function Breadcrumbs({ items }: { items: BreadcrumbItem[] }) {
  const { t } = useTranslation()
  const all: BreadcrumbItem[] = [{ label: t('nav.home'), to: '/' }, ...items]

  return (
    <nav aria-label={t('catalog.breadcrumbs')} className="text-sm">
      <ol className="flex flex-wrap items-center gap-1 text-ink-500">
        {all.map((item, index) => {
          const last = index === all.length - 1
          return (
            <li key={`${item.label}-${index}`} className="flex items-center gap-1">
              {index > 0 && <ChevronRight className="size-3.5 text-ink-300" aria-hidden />}
              {item.to && !last ? (
                <Link to={item.to} className="hover:text-brand-600">
                  {item.label}
                </Link>
              ) : (
                <span aria-current={last ? 'page' : undefined} className={last ? 'font-medium text-ink-800' : undefined}>
                  {item.label}
                </span>
              )}
            </li>
          )
        })}
      </ol>
    </nav>
  )
}
