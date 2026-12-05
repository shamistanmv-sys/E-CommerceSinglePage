import { cn } from '@/utils/cn'
import { formatPrice } from '@/utils/format'

/** Current price, with the old price struck through when the product is discounted. */
export function Price({
  price,
  discountPrice,
  currency,
  size = 'md',
  className,
}: {
  price: number
  discountPrice: number | null
  currency?: string
  size?: 'md' | 'lg'
  className?: string
}) {
  const onSale = discountPrice != null && discountPrice < price
  return (
    <div className={cn('flex flex-wrap items-baseline gap-x-2', className)}>
      <span
        className={cn(
          'font-bold tracking-tight',
          size === 'lg' ? 'text-3xl' : 'text-lg',
          onSale ? 'text-red-600' : 'text-ink-900',
        )}
      >
        {formatPrice(onSale ? discountPrice : price, currency)}
      </span>
      {onSale && (
        <span className={cn('text-ink-400 line-through', size === 'lg' ? 'text-lg' : 'text-sm')}>
          {formatPrice(price, currency)}
        </span>
      )}
    </div>
  )
}
