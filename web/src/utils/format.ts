import { site } from '@/config/site'
import { currentLocale } from '@/i18n'

/** Formatters are cached per locale, so switching the language re-formats numbers and dates. */
const cache = new Map<string, Intl.NumberFormat | Intl.DateTimeFormat>()

function formatter<T extends Intl.NumberFormat | Intl.DateTimeFormat>(key: string, create: (locale: string) => T): T {
  const locale = currentLocale()
  const cacheKey = `${key}:${locale}`
  let value = cache.get(cacheKey) as T | undefined
  if (!value) {
    value = create(locale)
    cache.set(cacheKey, value)
  }
  return value
}

const CURRENCY_SYMBOLS: Record<string, string> = { AZN: '₼' }

/** "159,00 ₼" style price. Intl output for AZN differs between browsers, so the symbol is appended here. */
export function formatPrice(value: number, currency: string = site.currency): string {
  const number = formatter('price', (l) => new Intl.NumberFormat(l, { minimumFractionDigits: 2, maximumFractionDigits: 2 }))
  return `${number.format(value)} ${CURRENCY_SYMBOLS[currency] ?? currency}`
}

export const formatDate = (iso: string) =>
  formatter('date', (l) => new Intl.DateTimeFormat(l, { day: '2-digit', month: '2-digit', year: 'numeric' })).format(new Date(iso))

export const formatDateTime = (iso: string) =>
  formatter(
    'dateTime',
    (l) => new Intl.DateTimeFormat(l, { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' }),
  ).format(new Date(iso))

/** Short counter for badges: 950, 1,2K, 3,4M (locale aware). */
export const formatCompact = (value: number) =>
  formatter('compact', (l) => new Intl.NumberFormat(l, { notation: 'compact', maximumFractionDigits: 1 })).format(value)

/** Result total for texts: "57", or "1000+" when the server stopped counting at its limit. */
export function formatTotal(page: { totalCount: number; isTotalCapped?: boolean }): string {
  const number = formatter('integer', (l) => new Intl.NumberFormat(l, { maximumFractionDigits: 0 })).format(page.totalCount)
  return page.isTotalCapped ? `${number}+` : number
}

export function discountPercent(price: number, discountPrice: number | null): number | null {
  if (discountPrice == null || discountPrice >= price) return null
  return Math.round((1 - discountPrice / price) * 100)
}
