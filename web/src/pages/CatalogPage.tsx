import { useState, type FormEvent } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Link, useParams, useSearchParams } from 'react-router'
import { PackageSearch, SlidersHorizontal, X } from 'lucide-react'
import { Breadcrumbs, type BreadcrumbItem } from '@/components/catalog/Breadcrumbs'
import { ProductCard, ProductCardSkeleton, ProductGrid } from '@/components/catalog/ProductCard'
import { Button } from '@/components/ui/Button'
import { Drawer } from '@/components/ui/Drawer'
import { Checkbox, Select } from '@/components/ui/FormControls'
import { Pagination } from '@/components/ui/Pagination'
import { EmptyState, ErrorState } from '@/components/ui/States'
import { site } from '@/config/site'
import { catalogApi, catalogKeys, useCategoryTree } from '@/features/catalog/api'
import { getErrorStatus } from '@/services/apiClient'
import type { CategoryTree, ProductQuery, ProductSort } from '@/types/api'
import { cn } from '@/utils/cn'
import { formatTotal } from '@/utils/format'
import NotFoundPage from './NotFoundPage'

const PAGE_SIZE = 12
const SORTS: ProductSort[] = ['newest', 'price_asc', 'price_desc', 'name_asc', 'name_desc']
const FILTER_KEYS = ['q', 'minPrice', 'maxPrice', 'inStock', 'onSale'] as const

const toNumber = (value: string | null) => {
  if (!value) return undefined
  const n = Number(value.replace(',', '.'))
  return Number.isFinite(n) && n >= 0 ? n : undefined
}

/** /products (all products, ?q= search) and /categories/:slug (one category incl. subcategories). */
export default function CatalogPage() {
  const { t } = useTranslation()
  const { slug } = useParams()
  const [params, setParams] = useSearchParams()
  const [filtersOpen, setFiltersOpen] = useState(false)

  const query: ProductQuery = {
    category: slug,
    q: params.get('q')?.trim() || undefined,
    minPrice: toNumber(params.get('minPrice')),
    maxPrice: toNumber(params.get('maxPrice')),
    inStock: params.get('inStock') === 'true' || undefined,
    onSale: params.get('onSale') === 'true' || undefined,
    sort: SORTS.includes(params.get('sort') as ProductSort) ? (params.get('sort') as ProductSort) : undefined,
    page: Number(params.get('page')) || 1,
    pageSize: PAGE_SIZE,
  }

  const category = useQuery({
    queryKey: catalogKeys.category(slug ?? ''),
    queryFn: () => catalogApi.category(slug!),
    enabled: !!slug,
  })
  const products = useQuery({
    queryKey: catalogKeys.productList(query),
    queryFn: () => catalogApi.products(query),
    placeholderData: keepPreviousData,
  })

  const update = (changes: Record<string, string | undefined>, resetPage = true) =>
    setParams((prev) => {
      const next = new URLSearchParams(prev)
      Object.entries(changes).forEach(([key, value]) => (value ? next.set(key, value) : next.delete(key)))
      if (resetPage) next.delete('page')
      return next
    })

  if (slug && getErrorStatus(category.error) === 404) return <NotFoundPage />

  const activeFilters = FILTER_KEYS.filter((key) => params.get(key))
  const clearFilters = () =>
    setParams((prev) => {
      const next = new URLSearchParams()
      const sort = prev.get('sort')
      if (sort) next.set('sort', sort)
      return next
    })

  const title = slug
    ? (category.data?.name ?? '')
    : query.q
      ? t('catalog.searchTitle', { q: query.q })
      : query.onSale
        ? t('catalog.saleTitle')
        : t('catalog.title')

  const breadcrumbs: BreadcrumbItem[] = slug
    ? [
        { label: t('nav.catalog'), to: '/products' },
        ...(category.data?.breadcrumbs ?? []).map((b) => ({ label: b.name, to: `/categories/${b.slug}` })),
      ]
    : [{ label: t('nav.catalog') }]

  const filters = (
    <CatalogFilters
      key={`${params.get('minPrice')}-${params.get('maxPrice')}`}
      currentSlug={slug}
      params={params}
      onChange={update}
    />
  )

  return (
    <div className="mx-auto max-w-7xl px-4 py-6 sm:px-6 sm:py-8">
      {title && <title>{`${title} | ${site.name}`}</title>}
      {category.data?.description && <meta name="description" content={category.data.description} />}
      {query.q && <meta name="robots" content="noindex" />}

      <Breadcrumbs items={breadcrumbs} />

      <div className="mt-4 mb-6">
        {slug && category.isPending ? (
          <div className="h-9 w-64 animate-pulse rounded bg-ink-100" />
        ) : (
          <h1 className="text-2xl font-bold tracking-tight text-ink-900 sm:text-3xl">{title}</h1>
        )}
        {category.data?.description && <p className="mt-2 max-w-3xl text-ink-500">{category.data.description}</p>}
        {category.data && category.data.children.length > 0 && (
          <div className="mt-4 flex flex-wrap gap-2">
            {category.data.children.map((child) => (
              <Link
                key={child.id}
                to={`/categories/${child.slug}`}
                className="rounded-full border border-ink-200 px-3.5 py-1.5 text-sm font-medium text-ink-700 hover:border-brand-500 hover:text-brand-600"
              >
                {child.name} <span className="text-ink-400">({child.productCount})</span>
              </Link>
            ))}
          </div>
        )}
      </div>

      <div className="grid gap-8 lg:grid-cols-4">
        <aside className="hidden lg:block" aria-label={t('catalog.filters')}>
          <div className="sticky top-40">{filters}</div>
        </aside>

        <div className="lg:col-span-3">
          <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-3">
              <Button
                variant="secondary"
                size="sm"
                className="lg:hidden"
                icon={<SlidersHorizontal className="size-4" />}
                onClick={() => setFiltersOpen(true)}
              >
                {t('catalog.filters')}
                {activeFilters.length > 0 && (
                  <span className="ml-0.5 rounded-full bg-brand-500 px-1.5 text-xs text-white">{activeFilters.length}</span>
                )}
              </Button>
              <p className="text-sm text-ink-500" aria-live="polite">
                {products.data && t('catalog.resultCount', { count: products.data.totalCount, total: formatTotal(products.data) })}
              </p>
            </div>
            <Select
              aria-label={t('catalog.sort')}
              value={query.sort ?? 'newest'}
              onChange={(e) => update({ sort: e.target.value === 'newest' ? undefined : e.target.value })}
              className="h-9 w-auto"
            >
              {SORTS.map((sort) => (
                <option key={sort} value={sort}>
                  {t(`catalog.sorts.${sort}`)}
                </option>
              ))}
            </Select>
          </div>

          {activeFilters.length > 0 && (
            <div className="mb-4 flex flex-wrap items-center gap-2">
              {activeFilters.map((key) => (
                <button
                  key={key}
                  type="button"
                  onClick={() => update({ [key]: undefined })}
                  className="inline-flex items-center gap-1 rounded-full bg-ink-100 px-3 py-1 text-sm text-ink-700 hover:bg-ink-200"
                >
                  {t(`catalog.chips.${key}`, { value: params.get(key) })}
                  <X className="size-3.5" aria-label={t('catalog.removeFilter')} />
                </button>
              ))}
              <button type="button" onClick={clearFilters} className="text-sm font-medium text-brand-600 hover:text-brand-700">
                {t('catalog.clearFilters')}
              </button>
            </div>
          )}

          {products.isPending ? (
            <ProductGrid className="md:grid-cols-3 xl:grid-cols-3">
              {Array.from({ length: 6 }, (_, i) => (
                <ProductCardSkeleton key={i} />
              ))}
            </ProductGrid>
          ) : products.error ? (
            <ErrorState error={products.error} onRetry={() => void products.refetch()} />
          ) : products.data.items.length === 0 ? (
            <EmptyState
              icon={<PackageSearch className="size-6" />}
              title={t('catalog.emptyTitle')}
              text={t('catalog.emptyText')}
              action={
                activeFilters.length > 0 ? (
                  <Button variant="secondary" onClick={clearFilters}>
                    {t('catalog.clearFilters')}
                  </Button>
                ) : undefined
              }
            />
          ) : (
            <>
              <ProductGrid className={cn('md:grid-cols-3 xl:grid-cols-3', products.isPlaceholderData && 'opacity-60')}>
                {products.data.items.map((product) => (
                  <ProductCard key={product.id} product={product} />
                ))}
              </ProductGrid>
              <Pagination
                className="mt-8"
                page={products.data.page}
                totalPages={products.data.totalPages}
                onChange={(page) => {
                  update({ page: page > 1 ? String(page) : undefined }, false)
                  window.scrollTo({ top: 0, behavior: 'smooth' })
                }}
              />
            </>
          )}
        </div>
      </div>

      <Drawer
        open={filtersOpen}
        onClose={() => setFiltersOpen(false)}
        title={t('catalog.filters')}
        footer={
          <Button className="w-full" onClick={() => setFiltersOpen(false)}>
            {products.data ? t('catalog.showResults', { count: products.data.totalCount, total: formatTotal(products.data) }) : t('common.close')}
          </Button>
        }
      >
        {filters}
      </Drawer>
    </div>
  )
}

function CatalogFilters({
  currentSlug,
  params,
  onChange,
}: {
  currentSlug?: string
  params: URLSearchParams
  onChange: (changes: Record<string, string | undefined>) => void
}) {
  const { t } = useTranslation()
  const { data: tree } = useCategoryTree()
  const [minPrice, setMinPrice] = useState(params.get('minPrice') ?? '')
  const [maxPrice, setMaxPrice] = useState(params.get('maxPrice') ?? '')
  const [priceError, setPriceError] = useState<string | null>(null)

  // Category links keep the other filters (search, price...) but start from page 1.
  const withFilters = (path: string) => {
    const next = new URLSearchParams(params)
    next.delete('page')
    const qs = next.toString()
    return qs ? `${path}?${qs}` : path
  }

  const applyPrice = (e: FormEvent) => {
    e.preventDefault()
    const min = minPrice.trim()
    const max = maxPrice.trim()
    const isValid = (v: string) => v === '' || toNumber(v) !== undefined
    if (!isValid(min) || !isValid(max)) return setPriceError(t('catalog.priceInvalid'))
    if (min && max && toNumber(min)! > toNumber(max)!) return setPriceError(t('catalog.priceRange'))
    onChange({ minPrice: min || undefined, maxPrice: max || undefined })
  }

  return (
    <div className="space-y-6">
      <div>
        <h2 className="mb-2 text-sm font-semibold text-ink-900">{t('nav.categories')}</h2>
        <Link
          to={withFilters('/products')}
          className={cn(
            'block rounded-lg px-2.5 py-1.5 text-sm',
            !currentSlug ? 'bg-brand-50 font-medium text-brand-700' : 'text-ink-700 hover:bg-ink-50',
          )}
        >
          {t('catalog.allProducts')}
        </Link>
        {tree && <FilterCategoryList nodes={tree} depth={0} currentSlug={currentSlug} linkTo={withFilters} />}
      </div>

      <form onSubmit={applyPrice} noValidate>
        <h2 className="mb-2 text-sm font-semibold text-ink-900">{t('catalog.price')}</h2>
        <div className="flex items-center gap-2">
          <input
            inputMode="decimal"
            value={minPrice}
            onChange={(e) => {
              setMinPrice(e.target.value)
              setPriceError(null)
            }}
            placeholder={t('catalog.min')}
            aria-label={t('catalog.minPrice')}
            className="h-9 w-full rounded-lg border border-ink-200 px-2.5 text-sm focus:border-brand-500 focus:ring-2 focus:ring-brand-100 focus:outline-none"
          />
          <span className="text-ink-400">–</span>
          <input
            inputMode="decimal"
            value={maxPrice}
            onChange={(e) => {
              setMaxPrice(e.target.value)
              setPriceError(null)
            }}
            placeholder={t('catalog.max')}
            aria-label={t('catalog.maxPrice')}
            className="h-9 w-full rounded-lg border border-ink-200 px-2.5 text-sm focus:border-brand-500 focus:ring-2 focus:ring-brand-100 focus:outline-none"
          />
        </div>
        {priceError && <p className="mt-1.5 text-sm text-red-600">{priceError}</p>}
        <Button type="submit" variant="dark" size="sm" className="mt-2 w-full">
          {t('catalog.apply')}
        </Button>
      </form>

      <div className="space-y-3">
        <h2 className="text-sm font-semibold text-ink-900">{t('catalog.availability')}</h2>
        <Checkbox
          label={t('catalog.inStockOnly')}
          checked={params.get('inStock') === 'true'}
          onChange={(e) => onChange({ inStock: e.target.checked ? 'true' : undefined })}
        />
        <Checkbox
          label={t('catalog.onSaleOnly')}
          checked={params.get('onSale') === 'true'}
          onChange={(e) => onChange({ onSale: e.target.checked ? 'true' : undefined })}
        />
      </div>
    </div>
  )
}

function FilterCategoryList({
  nodes,
  depth,
  currentSlug,
  linkTo,
}: {
  nodes: CategoryTree[]
  depth: number
  currentSlug?: string
  linkTo: (path: string) => string
}) {
  return (
    <ul>
      {nodes.map((node) => (
        <li key={node.id}>
          <Link
            to={linkTo(`/categories/${node.slug}`)}
            aria-current={node.slug === currentSlug ? 'page' : undefined}
            className={cn(
              'flex items-center justify-between gap-2 rounded-lg py-1.5 pr-2.5 text-sm',
              node.slug === currentSlug ? 'bg-brand-50 font-medium text-brand-700' : 'text-ink-700 hover:bg-ink-50',
            )}
            style={{ paddingLeft: `${0.625 + depth * 0.875}rem` }}
          >
            <span className="truncate">{node.name}</span>
            <span className="text-xs text-ink-400">{node.productCount}</span>
          </Link>
          {node.children.length > 0 && (
            <FilterCategoryList nodes={node.children} depth={depth + 1} currentSlug={currentSlug} linkTo={linkTo} />
          )}
        </li>
      ))}
    </ul>
  )
}
