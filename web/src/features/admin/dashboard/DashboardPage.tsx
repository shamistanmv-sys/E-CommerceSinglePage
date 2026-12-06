import type { ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { AlertTriangle, FolderTree, ImageOff, Mail, Package, Plus, Star } from 'lucide-react'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { Badge } from '@/components/ui/Badge'
import { buttonClasses } from '@/components/ui/Button'
import { Card, CardHeader } from '@/components/ui/Card'
import { PageLoader } from '@/components/ui/Spinner'
import { EmptyState, ErrorState } from '@/components/ui/States'
import { apiClient } from '@/services/apiClient'
import type { Dashboard } from '@/types/api'
import { cn } from '@/utils/cn'
import { formatDate, formatPrice } from '@/utils/format'

const fetchDashboard = () => apiClient.get<Dashboard>('/admin/dashboard').then((r) => r.data)

export default function DashboardPage() {
  const { t } = useTranslation()
  const { data, isPending, error, refetch } = useQuery({ queryKey: ['admin', 'dashboard'], queryFn: fetchDashboard })

  return (
    <>
      <AdminPageHeader
        title={t('admin.dashboard.title')}
        subtitle={t('admin.dashboard.subtitle')}
        actions={
          <Link to="/admin/products/new" className={buttonClasses('primary')}>
            <Plus className="size-4" />
            {t('admin.dashboard.addProduct')}
          </Link>
        }
      />

      {isPending ? (
        <PageLoader />
      ) : error ? (
        <Card>
          <ErrorState error={error} onRetry={() => void refetch()} />
        </Card>
      ) : (
        <div className="space-y-6">
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <StatCard
              icon={<Package className="size-5" />}
              label={t('admin.dashboard.totalProducts')}
              value={data.totalProducts}
              note={t('admin.dashboard.activeProducts', { count: data.activeProducts })}
              to="/admin/products"
            />
            <StatCard
              icon={<AlertTriangle className="size-5" />}
              label={t('admin.dashboard.outOfStock')}
              value={data.outOfStockProducts}
              note={t('admin.dashboard.lowStock', { count: data.lowStockProducts, threshold: data.lowStockThreshold })}
              tone={data.outOfStockProducts > 0 ? 'warning' : 'neutral'}
              to="/admin/products?lowStock=true"
            />
            <StatCard
              icon={<FolderTree className="size-5" />}
              label={t('admin.dashboard.categories')}
              value={data.totalCategories}
              note={t('admin.dashboard.activeCategories', { count: data.activeCategories })}
              to="/admin/categories"
            />
            <StatCard
              icon={<Mail className="size-5" />}
              label={t('admin.dashboard.unreadMessages')}
              value={data.unreadMessages}
              tone={data.unreadMessages > 0 ? 'brand' : 'neutral'}
              to="/admin/messages"
            />
          </div>

          <Card>
            <CardHeader
              title={t('admin.dashboard.recentProducts')}
              action={
                <Link to="/admin/products" className="text-sm font-medium text-brand-600 hover:text-brand-700">
                  {t('admin.dashboard.viewAll')}
                </Link>
              }
            />
            {data.recentProducts.length === 0 ? (
              <EmptyState title={t('admin.dashboard.noProducts')} />
            ) : (
              <ul className="divide-y divide-ink-100">
                {data.recentProducts.map((product) => (
                  <li key={product.id}>
                    <Link
                      to={`/admin/products/${product.id}`}
                      className="flex items-center gap-4 px-5 py-3 transition-colors hover:bg-ink-50"
                    >
                      <div className="flex size-12 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-ink-100">
                        {product.mainImageUrl ? (
                          <img src={product.mainImageUrl} alt="" className="size-full object-cover" loading="lazy" />
                        ) : (
                          <ImageOff className="size-5 text-ink-400" />
                        )}
                      </div>
                      <div className="min-w-0 flex-1">
                        <p className="truncate text-sm font-medium text-ink-900">{product.name}</p>
                        <p className="text-xs text-ink-500">
                          {product.sku} · {formatDate(product.createdAt)}
                        </p>
                      </div>
                      <div className="flex flex-col items-end gap-1">
                        <span className="text-sm font-semibold text-ink-900">{formatPrice(product.price)}</span>
                        <Badge tone={product.isActive ? 'success' : 'neutral'}>
                          {product.isActive ? t('common.active') : t('common.inactive')}
                        </Badge>
                      </div>
                    </Link>
                  </li>
                ))}
              </ul>
            )}
          </Card>

          {data.featuredProducts > 0 && (
            <p className="flex items-center gap-2 text-sm text-ink-500">
              <Star className="size-4 text-brand-500" />
              {t('admin.dashboard.featuredProducts')}: <span className="font-medium text-ink-900">{data.featuredProducts}</span>
            </p>
          )}
        </div>
      )}
    </>
  )
}

function StatCard({
  icon,
  label,
  value,
  note,
  to,
  tone = 'neutral',
}: {
  icon: ReactNode
  label: string
  value: number
  note?: string
  to: string
  tone?: 'neutral' | 'warning' | 'brand'
}) {
  return (
    <Link to={to} className="group">
      <Card className="h-full p-5 transition-shadow group-hover:shadow-md">
        <div className="flex items-start justify-between">
          <p className="text-sm font-medium text-ink-500">{label}</p>
          <span
            className={cn(
              'flex size-9 items-center justify-center rounded-lg',
              tone === 'warning' && 'bg-amber-50 text-amber-600',
              tone === 'brand' && 'bg-brand-50 text-brand-600',
              tone === 'neutral' && 'bg-ink-100 text-ink-600',
            )}
          >
            {icon}
          </span>
        </div>
        <p className="mt-2 text-3xl font-semibold tracking-tight text-ink-900">{value}</p>
        {note && <p className="mt-1 text-sm text-ink-500">{note}</p>}
      </Card>
    </Link>
  )
}
