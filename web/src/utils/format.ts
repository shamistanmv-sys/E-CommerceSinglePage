import { site } from '@/config/site'

const priceFormatter = new Intl.NumberFormat(site.locale, {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})

/** "159,00 ₼" style price. Intl output for az-AZ differs between browsers, so the symbol is appended here. */
export function formatPrice(value: number, currency: string = site.currency): string {
  const symbol = currency === 'AZN' ? '₼' : currency
  return `${priceFormatter.format(value)} ${symbol}`
}

const dateFormatter = new Intl.DateTimeFormat(site.locale, { day: '2-digit', month: '2-digit', year: 'numeric' })
const dateTimeFormatter = new Intl.DateTimeFormat(site.locale, {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

export const formatDate = (iso: string) => dateFormatter.format(new Date(iso))
export const formatDateTime = (iso: string) => dateTimeFormatter.format(new Date(iso))

export function discountPercent(price: number, discountPrice: number | null): number | null {
  if (discountPrice == null || discountPrice >= price) return null
  return Math.round((1 - discountPrice / price) * 100)
}
