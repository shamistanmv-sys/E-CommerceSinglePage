import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { Check, ChevronLeft, ChevronRight, ImageOff, Mail, Phone, X } from 'lucide-react'
import { Breadcrumbs } from '@/components/catalog/Breadcrumbs'
import { Price } from '@/components/catalog/Price'
import { ProductCard, ProductGrid } from '@/components/catalog/ProductCard'
import { ViewCount } from '@/components/catalog/ViewCount'
import { buttonClasses } from '@/components/ui/Button'
import { PageLoader } from '@/components/ui/Spinner'
import { ErrorState } from '@/components/ui/States'
import { site } from '@/config/site'
import { catalogApi, catalogKeys, registerProductView } from '@/features/catalog/api'
import { getErrorStatus } from '@/services/apiClient'
import type { ProductDetails, ProductImage } from '@/types/api'
import { cn } from '@/utils/cn'
import { discountPercent } from '@/utils/format'
import NotFoundPage from './NotFoundPage'

const LOW_STOCK = site.lowStockThreshold

export default function ProductDetailsPage() {
  const { slug = '' } = useParams()
  const { data: product, isPending, error, refetch } = useQuery({
    queryKey: catalogKeys.product(slug),
    queryFn: () => catalogApi.product(slug),
  })

  if (getErrorStatus(error) === 404) return <NotFoundPage />
  if (isPending) return <PageLoader />
  if (error) {
    return (
      <div className="mx-auto max-w-7xl px-4 py-10 sm:px-6">
        <ErrorState error={error} onRetry={() => void refetch()} />
      </div>
    )
  }

  // key: reset the gallery when moving to another product.
  return <ProductView key={product.id} product={product} />
}

function ProductView({ product }: { product: ProductDetails }) {
  const { t } = useTranslation()

  // Count the view once the product is shown (deduplicated per IP on the server).
  useEffect(() => registerProductView(product.id), [product.id])
  const percent = discountPercent(product.price, product.discountPrice)
  const mainImage = product.images.find((i) => i.isMain) ?? product.images[0]
  const metaDescription = product.shortDescription ?? product.description?.slice(0, 160) ?? product.name
  const orderSubject = encodeURIComponent(`${t('product.orderSubject')}: ${product.name} (${product.sku})`)

  return (
    <div className="mx-auto max-w-7xl px-4 py-6 sm:px-6 sm:py-8">
      <title>{`${product.name} | ${site.name}`}</title>
      <meta name="description" content={metaDescription} />
      <meta property="og:title" content={product.name} />
      <meta property="og:description" content={metaDescription} />
      <meta property="og:type" content="product" />
      {mainImage && <meta property="og:image" content={new URL(mainImage.url, window.location.origin).href} />}

      <Breadcrumbs
        items={[
          { label: t('nav.catalog'), to: '/products' },
          ...product.breadcrumbs.map((b) => ({ label: b.name, to: `/categories/${b.slug}` })),
          { label: product.name },
        ]}
      />

      <div className="mt-6 grid gap-8 lg:grid-cols-2 lg:gap-12">
        <Gallery images={product.images} name={product.name} badge={percent !== null ? `−${percent}%` : undefined} />

        <div>
          <Link
            to={`/categories/${product.category.slug}`}
            className="text-sm font-medium tracking-wide text-brand-600 uppercase hover:text-brand-700"
          >
            {product.category.name}
          </Link>
          <h1 className="mt-2 text-2xl leading-tight font-bold tracking-tight text-ink-900 sm:text-3xl">{product.name}</h1>
          <div className="mt-2 flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-ink-500">
            <p>
              {t('product.sku')}: <span className="font-medium text-ink-700">{product.sku}</span>
            </p>
            <ViewCount count={product.viewCount} />
          </div>

          <div className="mt-6 rounded-xl bg-ink-50 p-5">
            <Price size="lg" price={product.price} discountPrice={product.discountPrice} currency={product.currency} />
            {percent !== null && product.discountPrice != null && (
              <p className="mt-1 text-sm font-medium text-red-600">
                {t('product.youSave', { percent })}
              </p>
            )}
            <StockStatus quantity={product.stockQuantity} inStock={product.inStock} />
          </div>

          {product.shortDescription && <p className="mt-6 leading-relaxed text-ink-700">{product.shortDescription}</p>}

          <div className="mt-6 rounded-xl border border-ink-100 p-5">
            <p className="font-semibold text-ink-900">{t('product.howToOrder')}</p>
            <p className="mt-1 text-sm text-ink-500">{t('product.howToOrderText')}</p>
            <div className="mt-4 flex flex-wrap gap-3">
              <a href={`tel:${site.contact.phone.replace(/\s/g, '')}`} className={buttonClasses('primary', 'lg')}>
                <Phone className="size-5" />
                {site.contact.phone}
              </a>
              <a
                href={`mailto:${site.contact.email}?subject=${orderSubject}`}
                className={buttonClasses('secondary', 'lg')}
              >
                <Mail className="size-5" />
                {t('product.writeUs')}
              </a>
            </div>
          </div>
        </div>
      </div>

      {product.description && (
        <section className="mt-12 max-w-4xl">
          <h2 className="border-b border-ink-100 pb-3 text-xl font-bold text-ink-900">{t('product.description')}</h2>
          <div className="mt-4 leading-relaxed whitespace-pre-line text-ink-700">{product.description}</div>
        </section>
      )}

      <RelatedProducts categorySlug={product.category.slug} excludeId={product.id} />
    </div>
  )
}

function StockStatus({ quantity, inStock }: { quantity: number; inStock: boolean }) {
  const { t } = useTranslation()
  if (!inStock) {
    return (
      <p className="mt-4 flex items-center gap-2 text-sm font-medium text-red-600">
        <X className="size-4" />
        {t('product.outOfStock')}
      </p>
    )
  }
  return (
    <p className={cn('mt-4 flex items-center gap-2 text-sm font-medium', quantity <= LOW_STOCK ? 'text-amber-600' : 'text-emerald-600')}>
      <Check className="size-4" />
      {quantity <= LOW_STOCK ? t('product.lowStock', { count: quantity }) : t('product.inStock')}
    </p>
  )
}

function Gallery({ images, name, badge }: { images: ProductImage[]; name: string; badge?: string }) {
  const { t } = useTranslation()
  const sorted = [...images].sort((a, b) => Number(b.isMain) - Number(a.isMain) || a.sortOrder - b.sortOrder)
  const [index, setIndex] = useState(0)
  const current = sorted[index]
  const go = (delta: number) => setIndex((i) => (i + delta + sorted.length) % sorted.length)

  return (
    <div>
      <div
        className="relative aspect-square overflow-hidden rounded-2xl border border-ink-100 bg-ink-50"
        onKeyDown={(e) => {
          if (e.key === 'ArrowLeft') go(-1)
          if (e.key === 'ArrowRight') go(1)
        }}
      >
        {current ? (
          <img src={current.url} alt={current.altText ?? name} className="size-full object-contain" />
        ) : (
          <div className="flex size-full items-center justify-center">
            <ImageOff className="size-16 text-ink-300" />
          </div>
        )}
        {badge && (
          <span className="absolute top-4 left-4 rounded-lg bg-red-600 px-2.5 py-1 text-sm font-bold text-white">{badge}</span>
        )}
        {sorted.length > 1 && (
          <>
            <button
              type="button"
              onClick={() => go(-1)}
              className="absolute top-1/2 left-3 -translate-y-1/2 rounded-full bg-white/90 p-2 text-ink-800 shadow-md hover:bg-white"
              aria-label={t('product.previousImage')}
            >
              <ChevronLeft className="size-5" />
            </button>
            <button
              type="button"
              onClick={() => go(1)}
              className="absolute top-1/2 right-3 -translate-y-1/2 rounded-full bg-white/90 p-2 text-ink-800 shadow-md hover:bg-white"
              aria-label={t('product.nextImage')}
            >
              <ChevronRight className="size-5" />
            </button>
            <span className="absolute right-3 bottom-3 rounded-full bg-ink-900/70 px-2.5 py-0.5 text-xs text-white">
              {index + 1} / {sorted.length}
            </span>
          </>
        )}
      </div>
      {sorted.length > 1 && (
        <div className="mt-3 grid grid-cols-5 gap-2 sm:grid-cols-6">
          {sorted.map((image, i) => (
            <button
              key={image.id}
              type="button"
              onClick={() => setIndex(i)}
              aria-label={t('product.showImage', { number: i + 1 })}
              aria-current={i === index}
              className={cn(
                'aspect-square overflow-hidden rounded-lg border-2 bg-ink-50',
                i === index ? 'border-brand-500' : 'border-transparent hover:border-ink-200',
              )}
            >
              <img src={image.url} alt="" loading="lazy" className="size-full object-cover" />
            </button>
          ))}
        </div>
      )}
    </div>
  )
}

function RelatedProducts({ categorySlug, excludeId }: { categorySlug: string; excludeId: string }) {
  const { t } = useTranslation()
  const query = { category: categorySlug, pageSize: 5, inStock: true }
  const { data } = useQuery({ queryKey: catalogKeys.productList(query), queryFn: () => catalogApi.products(query) })
  const related = (data?.items ?? []).filter((p) => p.id !== excludeId).slice(0, 4)
  if (related.length === 0) return null

  return (
    <section className="mt-14">
      <h2 className="mb-5 text-xl font-bold text-ink-900">{t('product.related')}</h2>
      <ProductGrid>
        {related.map((p) => (
          <ProductCard key={p.id} product={p} />
        ))}
      </ProductGrid>
    </section>
  )
}
