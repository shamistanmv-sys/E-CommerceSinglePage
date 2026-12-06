import { useEffect, useState } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { site } from '@/config/site'
import { Link, useSearchParams } from 'react-router'
import { ImageOff, Package, Pencil, Plus, Search, Star, Trash2, X } from 'lucide-react'
import { toast } from 'sonner'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { ViewCount } from '@/components/catalog/ViewCount'
import { Badge } from '@/components/ui/Badge'
import { Button, buttonClasses } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { Select } from '@/components/ui/FormControls'
import { Input } from '@/components/ui/Input'
import { Pagination } from '@/components/ui/Pagination'
import { PageLoader } from '@/components/ui/Spinner'
import { EmptyState, ErrorState } from '@/components/ui/States'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { getErrorMessage } from '@/services/apiClient'
import type { AdminProductListItem, AdminProductQuery, ProductSort } from '@/types/api'
import { cn } from '@/utils/cn'
import { formatDate, formatPrice } from '@/utils/format'
import { adminApi, adminKeys, invalidateCatalog } from '../api'
import { flattenCategories, indentLabel } from '../categories/categoryTree'

const PAGE_SIZE = 20
const SORTS: ProductSort[] = ['newest', 'name_asc', 'name_desc', 'price_asc', 'price_desc']
const LOW_STOCK = site.lowStockThreshold

const toBool = (value: string | null) => (value === 'true' ? true : value === 'false' ? false : undefined)

export default function ProductsPage() {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()

  const query: AdminProductQuery = {
    q: params.get('q') || undefined,
    categoryId: params.get('categoryId') || undefined,
    isActive: toBool(params.get('isActive')),
    isFeatured: toBool(params.get('isFeatured')),
    lowStock: params.get('lowStock') === 'true' || undefined,
    sort: (params.get('sort') as ProductSort | null) ?? undefined,
    page: Number(params.get('page')) || 1,
    pageSize: PAGE_SIZE,
  }

  /** Update URL params; any filter change goes back to page 1. */
  const update = (changes: Record<string, string | undefined>, resetPage = true) => {
    setParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        Object.entries(changes).forEach(([key, value]) => (value ? next.set(key, value) : next.delete(key)))
        if (resetPage) next.delete('page')
        return next
      },
      { replace: true },
    )
  }

  // The search box is debounced before it reaches the URL (and the API).
  const [search, setSearch] = useState(query.q ?? '')
  const debouncedSearch = useDebouncedValue(search.trim())
  useEffect(() => {
    if (debouncedSearch !== (params.get('q') ?? '')) update({ q: debouncedSearch || undefined })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [debouncedSearch])

  const categories = useQuery({ queryKey: adminKeys.categoryTree, queryFn: adminApi.categories.tree })
  const list = useQuery({
    queryKey: adminKeys.productList(query),
    queryFn: () => adminApi.products.list(query),
    placeholderData: keepPreviousData,
  })

  const [toDelete, setToDelete] = useState<AdminProductListItem | null>(null)
  const remove = useMutation({
    mutationFn: (id: string) => adminApi.products.remove(id),
    onSuccess: async () => {
      await invalidateCatalog(queryClient)
      toast.success(t('admin.products.deleted'))
      setToDelete(null)
    },
    onError: (e) => {
      toast.error(getErrorMessage(e))
      setToDelete(null)
    },
  })

  const hasFilters = [...params.keys()].some((k) => k !== 'page' && k !== 'sort')

  return (
    <>
      <AdminPageHeader
        title={t('admin.products.title')}
        subtitle={list.data ? t('admin.products.subtitle', { count: list.data.totalCount }) : undefined}
        actions={
          <Link to="/admin/products/new" className={buttonClasses('primary')}>
            <Plus className="size-4" />
            {t('admin.products.add')}
          </Link>
        }
      />

      <Card className="mb-4 p-4">
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-6">
          <div className="relative sm:col-span-2">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-ink-400" />
            <Input
              type="search"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder={t('admin.products.searchPlaceholder')}
              aria-label={t('common.search')}
              className="pl-9"
            />
          </div>
          <Select
            aria-label={t('admin.products.category')}
            value={query.categoryId ?? ''}
            onChange={(e) => update({ categoryId: e.target.value || undefined })}
          >
            <option value="">{t('admin.products.allCategories')}</option>
            {flattenCategories(categories.data ?? []).map((c) => (
              <option key={c.id} value={c.id}>
                {indentLabel(c)}
              </option>
            ))}
          </Select>
          <Select
            aria-label={t('admin.products.status')}
            value={params.get('isActive') ?? ''}
            onChange={(e) => update({ isActive: e.target.value || undefined })}
          >
            <option value="">{t('admin.products.allStatuses')}</option>
            <option value="true">{t('common.active')}</option>
            <option value="false">{t('common.inactive')}</option>
          </Select>
          <Select
            aria-label={t('admin.products.filter')}
            value={params.get('isFeatured') === 'true' ? 'featured' : query.lowStock ? 'lowStock' : ''}
            onChange={(e) =>
              update({
                isFeatured: e.target.value === 'featured' ? 'true' : undefined,
                lowStock: e.target.value === 'lowStock' ? 'true' : undefined,
              })
            }
          >
            <option value="">{t('admin.products.allProducts')}</option>
            <option value="featured">{t('admin.products.featuredOnly')}</option>
            <option value="lowStock">{t('admin.products.lowStockOnly', { count: LOW_STOCK })}</option>
          </Select>
          <Select
            aria-label={t('admin.products.sort')}
            value={query.sort ?? 'newest'}
            onChange={(e) => update({ sort: e.target.value === 'newest' ? undefined : e.target.value })}
          >
            {SORTS.map((sort) => (
              <option key={sort} value={sort}>
                {t(`admin.products.sorts.${sort}`)}
              </option>
            ))}
          </Select>
        </div>
        {hasFilters && (
          <button
            type="button"
            onClick={() => {
              setSearch('')
              setParams({}, { replace: true })
            }}
            className="mt-3 inline-flex items-center gap-1 text-sm font-medium text-brand-600 hover:text-brand-700"
          >
            <X className="size-4" />
            {t('admin.products.clearFilters')}
          </button>
        )}
      </Card>

      <Card className={cn('overflow-hidden', list.isFetching && list.isPlaceholderData && 'opacity-60')}>
        {list.isPending ? (
          <PageLoader />
        ) : list.error ? (
          <ErrorState error={list.error} onRetry={() => void list.refetch()} />
        ) : list.data.items.length === 0 ? (
          <EmptyState
            icon={<Package className="size-6" />}
            title={hasFilters ? t('admin.products.noResults') : t('admin.products.empty')}
            action={
              !hasFilters && (
                <Link to="/admin/products/new" className={buttonClasses('primary')}>
                  <Plus className="size-4" />
                  {t('admin.products.add')}
                </Link>
              )
            }
          />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-ink-100 bg-ink-50 text-xs font-medium tracking-wide text-ink-500 uppercase">
                <tr>
                  <th className="px-5 py-3">{t('admin.products.product')}</th>
                  <th className="hidden px-3 py-3 md:table-cell">{t('admin.products.category')}</th>
                  <th className="px-3 py-3 text-right">{t('admin.products.price')}</th>
                  <th className="hidden px-3 py-3 text-right sm:table-cell">{t('admin.products.stock')}</th>
                  <th className="hidden px-3 py-3 text-right lg:table-cell">{t('admin.products.views')}</th>
                  <th className="hidden px-3 py-3 lg:table-cell">{t('admin.products.status')}</th>
                  <th className="px-5 py-3">
                    <span className="sr-only">{t('admin.products.actions')}</span>
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-ink-100">
                {list.data.items.map((product) => (
                  <ProductRow key={product.id} product={product} onDelete={setToDelete} />
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>

      {list.data && (
        <Pagination
          className="mt-6"
          page={list.data.page}
          totalPages={list.data.totalPages}
          onChange={(page) => update({ page: page > 1 ? String(page) : undefined }, false)}
        />
      )}

      <ConfirmDialog
        open={toDelete !== null}
        title={t('admin.products.deleteTitle')}
        text={toDelete ? t('admin.products.deleteText', { name: toDelete.name }) : undefined}
        loading={remove.isPending}
        onConfirm={() => toDelete && remove.mutate(toDelete.id)}
        onClose={() => setToDelete(null)}
      />
    </>
  )
}

function ProductRow({ product, onDelete }: { product: AdminProductListItem; onDelete: (p: AdminProductListItem) => void }) {
  const { t } = useTranslation()
  const editUrl = `/admin/products/${product.id}`

  return (
    <tr className="hover:bg-ink-50">
      <td className="px-5 py-3">
        <Link to={editUrl} className="flex items-center gap-3">
          <div className="flex size-11 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-ink-100">
            {product.mainImageUrl ? (
              <img src={product.mainImageUrl} alt="" className="size-full object-cover" loading="lazy" />
            ) : (
              <ImageOff className="size-4 text-ink-400" />
            )}
          </div>
          <div className="min-w-0">
            <p className="flex items-center gap-1.5 font-medium text-ink-900 hover:text-brand-600">
              <span className="line-clamp-1">{product.name}</span>
              {product.isFeatured && (
                <Star className="size-3.5 shrink-0 fill-brand-400 text-brand-500" aria-label={t('admin.products.featured')} />
              )}
            </p>
            <p className="text-xs text-ink-500">
              {product.sku} · {formatDate(product.updatedAt)}
            </p>
          </div>
        </Link>
      </td>
      <td className="hidden px-3 py-3 text-ink-600 md:table-cell">{product.category.name}</td>
      <td className="px-3 py-3 text-right whitespace-nowrap">
        {product.discountPrice != null ? (
          <>
            <span className="font-semibold text-red-600">{formatPrice(product.discountPrice)}</span>
            <span className="block text-xs text-ink-400 line-through">{formatPrice(product.price)}</span>
          </>
        ) : (
          <span className="font-semibold text-ink-900">{formatPrice(product.price)}</span>
        )}
      </td>
      <td className="hidden px-3 py-3 text-right sm:table-cell">
        <span
          className={cn(
            'font-medium',
            product.stockQuantity === 0 ? 'text-red-600' : product.stockQuantity <= LOW_STOCK ? 'text-amber-600' : 'text-ink-700',
          )}
        >
          {product.stockQuantity}
        </span>
      </td>
      <td className="hidden px-3 py-3 text-right text-ink-500 lg:table-cell">
        <ViewCount count={product.viewCount} />
      </td>
      <td className="hidden px-3 py-3 lg:table-cell">
        <Badge tone={product.isActive ? 'success' : 'neutral'}>
          {product.isActive ? t('common.active') : t('common.inactive')}
        </Badge>
      </td>
      <td className="px-5 py-3">
        <div className="flex justify-end gap-0.5">
          <Link
            to={editUrl}
            className="rounded-lg p-1.5 text-ink-500 hover:bg-ink-100 hover:text-ink-900"
            aria-label={t('common.edit')}
            title={t('common.edit')}
          >
            <Pencil className="size-4" />
          </Link>
          <Button
            variant="ghost"
            size="sm"
            className="px-1.5 text-ink-500 hover:bg-red-50 hover:text-red-600"
            onClick={() => onDelete(product)}
            aria-label={t('common.delete')}
            title={t('common.delete')}
          >
            <Trash2 className="size-4" />
          </Button>
        </div>
      </td>
    </tr>
  )
}
