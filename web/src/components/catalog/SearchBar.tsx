import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useLocation, useNavigate, useSearchParams } from 'react-router'
import { Search } from 'lucide-react'
import { cn } from '@/utils/cn'

/** Search box that opens the catalog with ?q=… (search, filters and paging live on one page). */
export function SearchBar({ className, onSubmitted }: { className?: string; onSubmitted?: () => void }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const location = useLocation()
  const [params] = useSearchParams()
  // Keep the box in sync when the query changes elsewhere (filters cleared, back button, other page).
  const urlValue = location.pathname === '/products' ? (params.get('q') ?? '') : ''
  const [value, setValue] = useState(urlValue)
  const [lastUrlValue, setLastUrlValue] = useState(urlValue)
  if (urlValue !== lastUrlValue) {
    setLastUrlValue(urlValue)
    setValue(urlValue)
  }

  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    const q = value.trim()
    navigate(q ? `/products?q=${encodeURIComponent(q)}` : '/products')
    onSubmitted?.()
  }

  return (
    <form role="search" onSubmit={onSubmit} className={cn('relative', className)}>
      <input
        type="search"
        value={value}
        onChange={(e) => setValue(e.target.value)}
        placeholder={t('catalog.searchPlaceholder')}
        aria-label={t('common.search')}
        maxLength={100}
        className="h-10 w-full rounded-lg border border-ink-200 bg-ink-50 pr-11 pl-3.5 text-sm placeholder:text-ink-400 focus:border-brand-500 focus:bg-white focus:ring-2 focus:ring-brand-100 focus:outline-none"
      />
      <button
        type="submit"
        className="absolute inset-y-1 right-1 flex w-9 items-center justify-center rounded-md bg-brand-500 text-white hover:bg-brand-600"
        aria-label={t('common.search')}
      >
        <Search className="size-4" />
      </button>
    </form>
  )
}
