import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ArrowDown, ArrowUp, FolderTree, ImageOff, Pencil, Plus, Trash2 } from 'lucide-react'
import { toast } from 'sonner'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { PageLoader } from '@/components/ui/Spinner'
import { EmptyState, ErrorState } from '@/components/ui/States'
import { getErrorMessage } from '@/services/apiClient'
import type { AdminCategoryTree } from '@/types/api'
import { cn } from '@/utils/cn'
import { adminApi, adminKeys, invalidateCatalog } from '../api'
import { CategoryFormModal } from './CategoryFormModal'

type FormState = { open: false } | { open: true; categoryId: string | null; parentId: string | null }

export default function CategoriesPage() {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const { data: tree, isPending, error, refetch } = useQuery({
    queryKey: adminKeys.categoryTree,
    queryFn: adminApi.categories.tree,
  })

  const [form, setForm] = useState<FormState>({ open: false })
  const [toDelete, setToDelete] = useState<AdminCategoryTree | null>(null)

  const reorder = useMutation({
    mutationFn: adminApi.categories.reorder,
    onSuccess: () => invalidateCatalog(queryClient),
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const remove = useMutation({
    mutationFn: (id: string) => adminApi.categories.remove(id),
    onSuccess: async () => {
      await invalidateCatalog(queryClient)
      toast.success(t('admin.categories.deleted'))
      setToDelete(null)
    },
    // 409: the category still has children or products — the API explains what to do.
    onError: (e) => {
      toast.error(getErrorMessage(e))
      setToDelete(null)
    },
  })

  /** Swap a category with its neighbour and renumber the whole sibling list 0..n. */
  const move = (siblings: AdminCategoryTree[], index: number, direction: -1 | 1) => {
    const target = index + direction
    if (target < 0 || target >= siblings.length) return
    const ordered = [...siblings]
    ;[ordered[index], ordered[target]] = [ordered[target], ordered[index]]
    reorder.mutate(ordered.map((c, i) => ({ id: c.id, sortOrder: i })))
  }

  return (
    <>
      <AdminPageHeader
        title={t('admin.categories.title')}
        subtitle={t('admin.categories.subtitle')}
        actions={
          <Button icon={<Plus className="size-4" />} onClick={() => setForm({ open: true, categoryId: null, parentId: null })}>
            {t('admin.categories.add')}
          </Button>
        }
      />

      <Card>
        {isPending ? (
          <PageLoader />
        ) : error ? (
          <ErrorState error={error} onRetry={() => void refetch()} />
        ) : tree.length === 0 ? (
          <EmptyState icon={<FolderTree className="size-6" />} title={t('admin.categories.empty')} />
        ) : (
          <CategoryList
            nodes={tree}
            depth={0}
            busy={reorder.isPending}
            onMove={move}
            onAddChild={(parent) => setForm({ open: true, categoryId: null, parentId: parent.id })}
            onEdit={(category) => setForm({ open: true, categoryId: category.id, parentId: null })}
            onDelete={setToDelete}
          />
        )}
      </Card>

      <CategoryFormModal
        open={form.open}
        categoryId={form.open ? form.categoryId : null}
        defaultParentId={form.open ? form.parentId : null}
        tree={tree ?? []}
        onClose={() => setForm({ open: false })}
      />

      <ConfirmDialog
        open={toDelete !== null}
        title={t('admin.categories.deleteTitle')}
        text={toDelete ? t('admin.categories.deleteText', { name: toDelete.name }) : undefined}
        loading={remove.isPending}
        onConfirm={() => toDelete && remove.mutate(toDelete.id)}
        onClose={() => setToDelete(null)}
      />
    </>
  )
}

interface CategoryListProps {
  nodes: AdminCategoryTree[]
  depth: number
  busy: boolean
  onMove: (siblings: AdminCategoryTree[], index: number, direction: -1 | 1) => void
  onAddChild: (parent: AdminCategoryTree) => void
  onEdit: (category: AdminCategoryTree) => void
  onDelete: (category: AdminCategoryTree) => void
}

function CategoryList({ nodes, depth, ...actions }: CategoryListProps) {
  return (
    <ul className={cn(depth === 0 ? 'divide-y divide-ink-100' : 'border-t border-ink-100')}>
      {nodes.map((node, index) => (
        <li key={node.id}>
          <CategoryRow node={node} index={index} siblings={nodes} depth={depth} {...actions} />
          {node.children.length > 0 && <CategoryList nodes={node.children} depth={depth + 1} {...actions} />}
        </li>
      ))}
    </ul>
  )
}

function CategoryRow({
  node,
  index,
  siblings,
  depth,
  busy,
  onMove,
  onAddChild,
  onEdit,
  onDelete,
}: Omit<CategoryListProps, 'nodes'> & { node: AdminCategoryTree; index: number; siblings: AdminCategoryTree[] }) {
  const { t } = useTranslation()
  const iconButton =
    'rounded-lg p-1.5 text-ink-500 transition-colors hover:bg-ink-100 hover:text-ink-900 disabled:pointer-events-none disabled:opacity-30'

  return (
    <div
      className="flex items-center gap-3 py-3 pr-3 hover:bg-ink-50 sm:pr-5"
      style={{ paddingLeft: `${1.25 + depth * 1.75}rem` }}
    >
      <div className="flex size-10 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-ink-100">
        {node.imageUrl ? (
          <img src={node.imageUrl} alt="" className="size-full object-cover" loading="lazy" />
        ) : (
          <ImageOff className="size-4 text-ink-400" />
        )}
      </div>

      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => onEdit(node)}
            className="truncate text-left text-sm font-medium text-ink-900 hover:text-brand-600"
          >
            {node.name}
          </button>
          {!node.isActive && <Badge>{t('common.inactive')}</Badge>}
        </div>
        <p className="truncate text-xs text-ink-500">
          /{node.slug} · {t('admin.categories.productCount', { count: node.productCount })}
        </p>
      </div>

      <div className="flex shrink-0 items-center gap-0.5">
        <button
          type="button"
          className={iconButton}
          disabled={busy || index === 0}
          onClick={() => onMove(siblings, index, -1)}
          aria-label={t('admin.categories.moveUp')}
          title={t('admin.categories.moveUp')}
        >
          <ArrowUp className="size-4" />
        </button>
        <button
          type="button"
          className={iconButton}
          disabled={busy || index === siblings.length - 1}
          onClick={() => onMove(siblings, index, 1)}
          aria-label={t('admin.categories.moveDown')}
          title={t('admin.categories.moveDown')}
        >
          <ArrowDown className="size-4" />
        </button>
        <button
          type="button"
          className={iconButton}
          onClick={() => onAddChild(node)}
          aria-label={t('admin.categories.addChild')}
          title={t('admin.categories.addChild')}
        >
          <Plus className="size-4" />
        </button>
        <button
          type="button"
          className={iconButton}
          onClick={() => onEdit(node)}
          aria-label={t('common.edit')}
          title={t('common.edit')}
        >
          <Pencil className="size-4" />
        </button>
        <button
          type="button"
          className={cn(iconButton, 'hover:bg-red-50 hover:text-red-600')}
          onClick={() => onDelete(node)}
          aria-label={t('common.delete')}
          title={t('common.delete')}
        >
          <Trash2 className="size-4" />
        </button>
      </div>
    </div>
  )
}
