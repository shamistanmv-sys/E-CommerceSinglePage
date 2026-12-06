import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ImageOff } from 'lucide-react'
import type { ProductListItem } from '@/types/api'
import { cn } from '@/utils/cn'
import { discountPercent } from '@/utils/format'
import { Price } from './Price'
import { ViewCount } from './ViewCount'

export function ProductCard({ product }: { product: ProductListItem }) {
  const { t } = useTranslation()
  const percent = discountPercent(product.price, product.discountPrice)

  return (
    <Link
      to={`/products/${product.slug}`}
      className="group flex flex-col overflow-hidden rounded-xl border border-ink-100 bg-white transition-shadow hover:shadow-lg"
    >
      <div className="relative aspect-square overflow-hidden bg-ink-50">
        {product.mainImageUrl ? (
          <img
            src={product.mainImageUrl}
            alt={product.name}
            loading="lazy"
            className={cn('size-full object-cover transition-transform duration-300 group-hover:scale-105', !product.inStock && 'opacity-60')}
          />
        ) : (
          <div className="flex size-full items-center justify-center">
            <ImageOff className="size-10 text-ink-300" />
          </div>
        )}
        <div className="absolute top-2 left-2 flex flex-col items-start gap-1">
          {percent !== null && (
            <span className="rounded-md bg-red-600 px-2 py-0.5 text-xs font-bold text-white">−{percent}%</span>
          )}
          {!product.inStock && (
            <span className="rounded-md bg-ink-900/80 px-2 py-0.5 text-xs font-medium text-white">
              {t('catalog.outOfStock')}
            </span>
          )}
        </div>
        <ViewCount
          count={product.viewCount}
          className="absolute right-2 bottom-2 rounded-md bg-ink-900/60 px-1.5 py-0.5 text-xs font-medium text-white backdrop-blur-sm"
        />
      </div>
      <div className="flex flex-1 flex-col p-4">
        <p className="text-xs font-medium tracking-wide text-ink-500 uppercase">{product.category.name}</p>
        <h3 className="mt-1 line-clamp-2 text-sm font-semibold text-ink-900 group-hover:text-brand-600">{product.name}</h3>
        <Price className="mt-auto pt-3" price={product.price} discountPrice={product.discountPrice} currency={product.currency} />
      </div>
    </Link>
  )
}

export function ProductCardSkeleton() {
  return (
    <div className="overflow-hidden rounded-xl border border-ink-100 bg-white" aria-hidden>
      <div className="aspect-square animate-pulse bg-ink-100" />
      <div className="space-y-2 p-4">
        <div className="h-3 w-1/3 animate-pulse rounded bg-ink-100" />
        <div className="h-4 w-4/5 animate-pulse rounded bg-ink-100" />
        <div className="h-5 w-1/3 animate-pulse rounded bg-ink-100" />
      </div>
    </div>
  )
}

export function ProductGrid({ children, className }: { children: ReactNode; className?: string }) {
  return <div className={cn('grid grid-cols-2 gap-3 sm:gap-5 md:grid-cols-3 xl:grid-cols-4', className)}>{children}</div>
}
