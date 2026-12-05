import { useRef, useState, type DragEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ArrowLeft, ArrowRight, ImagePlus, Star, Trash2, UploadCloud } from 'lucide-react'
import { toast } from 'sonner'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { Spinner } from '@/components/ui/Spinner'
import { getErrorMessage } from '@/services/apiClient'
import type { AdminProduct, ProductImage, SortOrderItem } from '@/types/api'
import { cn } from '@/utils/cn'
import { adminApi, adminKeys, imageRules, invalidateCatalog } from '../api'

interface ProductImagesManagerProps {
  productId: string
  images: ProductImage[]
}

export function ProductImagesManager({ productId, images }: ProductImagesManagerProps) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const inputRef = useRef<HTMLInputElement>(null)
  const [dragging, setDragging] = useState(false)
  const [progress, setProgress] = useState<number | null>(null)
  const [toDelete, setToDelete] = useState<ProductImage | null>(null)

  const sorted = [...images].sort((a, b) => a.sortOrder - b.sortOrder)
  const remaining = imageRules.maxPerProduct - images.length

  /** Every image endpoint returns the full new list: write it into the cached product. */
  const applyImages = async (next: ProductImage[]) => {
    queryClient.setQueryData<AdminProduct>(adminKeys.product(productId), (old) => (old ? { ...old, images: next } : old))
    await invalidateCatalog(queryClient)
  }

  const onError = (error: unknown) => toast.error(getErrorMessage(error))

  const upload = useMutation({
    mutationFn: (files: File[]) => adminApi.productImages.upload(productId, files, setProgress),
    onSuccess: async (next, files) => {
      await applyImages(next)
      toast.success(t('admin.images.uploadedCount', { count: files.length }))
    },
    onError,
    onSettled: () => setProgress(null),
  })
  const setMain = useMutation({
    mutationFn: (imageId: string) => adminApi.productImages.setMain(productId, imageId),
    onSuccess: applyImages,
    onError,
  })
  const reorder = useMutation({
    mutationFn: (items: SortOrderItem[]) => adminApi.productImages.reorder(productId, items),
    onSuccess: applyImages,
    onError,
  })
  const remove = useMutation({
    mutationFn: (imageId: string) => adminApi.productImages.remove(productId, imageId),
    onSuccess: async (next) => {
      await applyImages(next)
      toast.success(t('admin.images.deleted'))
      setToDelete(null)
    },
    onError: (error) => {
      onError(error)
      setToDelete(null)
    },
  })

  const busy = upload.isPending || setMain.isPending || reorder.isPending || remove.isPending

  /** Client-side checks give instant feedback; the API validates the same rules again. */
  const addFiles = (list: FileList | null) => {
    if (!list || list.length === 0) return
    const files = [...list]
    const invalidType = files.find((f) => !imageRules.types.includes(f.type))
    if (invalidType) return void toast.error(t('admin.images.invalidType', { name: invalidType.name }))
    const tooLarge = files.find((f) => f.size > imageRules.maxBytes)
    if (tooLarge) return void toast.error(t('admin.images.tooLarge', { name: tooLarge.name }))
    if (files.length > remaining) return void toast.error(t('admin.images.tooMany', { max: imageRules.maxPerProduct, count: remaining }))
    upload.mutate(files)
  }

  const move = (index: number, direction: -1 | 1) => {
    const target = index + direction
    if (target < 0 || target >= sorted.length) return
    const ordered = [...sorted]
    ;[ordered[index], ordered[target]] = [ordered[target], ordered[index]]
    reorder.mutate(ordered.map((image, i) => ({ id: image.id, sortOrder: i })))
  }

  const onDrop = (e: DragEvent) => {
    e.preventDefault()
    setDragging(false)
    if (!busy && remaining > 0) addFiles(e.dataTransfer.files)
  }

  const iconButton =
    'rounded-md bg-white/90 p-1 text-ink-700 shadow-sm hover:bg-white hover:text-ink-950 disabled:pointer-events-none disabled:opacity-40'

  return (
    <div className="space-y-4">
      {remaining > 0 && (
        <div
          role="button"
          tabIndex={0}
          onClick={() => !busy && inputRef.current?.click()}
          onKeyDown={(e) => (e.key === 'Enter' || e.key === ' ') && !busy && inputRef.current?.click()}
          onDragOver={(e) => {
            e.preventDefault()
            setDragging(true)
          }}
          onDragLeave={() => setDragging(false)}
          onDrop={onDrop}
          className={cn(
            'flex cursor-pointer flex-col items-center justify-center rounded-lg border-2 border-dashed px-4 py-6 text-center transition-colors',
            dragging ? 'border-brand-500 bg-brand-50' : 'border-ink-200 hover:border-brand-400 hover:bg-ink-50',
            busy && 'pointer-events-none opacity-60',
          )}
        >
          {upload.isPending ? (
            <>
              <Spinner className="size-6 text-brand-500" />
              <p className="mt-2 text-sm font-medium text-ink-700">
                {t('admin.images.uploading')} {progress !== null && `${progress}%`}
              </p>
            </>
          ) : (
            <>
              <UploadCloud className="size-7 text-ink-400" />
              <p className="mt-2 text-sm font-medium text-ink-700">{t('admin.images.dropHere')}</p>
              <p className="mt-1 text-xs text-ink-500">{t('admin.images.rules')}</p>
              <p className="text-xs text-ink-500">{t('admin.images.remaining', { count: remaining })}</p>
            </>
          )}
          <input
            ref={inputRef}
            type="file"
            multiple
            accept={imageRules.accept}
            className="hidden"
            onChange={(e) => {
              addFiles(e.target.files)
              e.target.value = ''
            }}
          />
        </div>
      )}

      {sorted.length === 0 ? (
        <p className="flex items-center gap-2 text-sm text-ink-500">
          <ImagePlus className="size-4" />
          {t('admin.images.none')}
        </p>
      ) : (
        <ul className="grid grid-cols-2 gap-3">
          {sorted.map((image, index) => (
            <li
              key={image.id}
              className={cn(
                'group relative aspect-square overflow-hidden rounded-lg bg-ink-100 ring-2',
                image.isMain ? 'ring-brand-500' : 'ring-transparent',
              )}
            >
              <img src={image.url} alt={image.altText ?? ''} className="size-full object-cover" loading="lazy" />
              {image.isMain && (
                <span className="absolute top-1.5 left-1.5 rounded-md bg-brand-500 px-1.5 py-0.5 text-xs font-medium text-white">
                  {t('admin.images.main')}
                </span>
              )}
              <div className="absolute inset-x-0 bottom-0 flex justify-between gap-1 bg-gradient-to-t from-ink-950/60 to-transparent p-1.5">
                <div className="flex gap-1">
                  <button
                    type="button"
                    className={iconButton}
                    disabled={busy || index === 0}
                    onClick={() => move(index, -1)}
                    aria-label={t('admin.images.moveLeft')}
                    title={t('admin.images.moveLeft')}
                  >
                    <ArrowLeft className="size-4" />
                  </button>
                  <button
                    type="button"
                    className={iconButton}
                    disabled={busy || index === sorted.length - 1}
                    onClick={() => move(index, 1)}
                    aria-label={t('admin.images.moveRight')}
                    title={t('admin.images.moveRight')}
                  >
                    <ArrowRight className="size-4" />
                  </button>
                </div>
                <div className="flex gap-1">
                  {!image.isMain && (
                    <button
                      type="button"
                      className={iconButton}
                      disabled={busy}
                      onClick={() => setMain.mutate(image.id)}
                      aria-label={t('admin.images.setMain')}
                      title={t('admin.images.setMain')}
                    >
                      <Star className="size-4" />
                    </button>
                  )}
                  <button
                    type="button"
                    className={cn(iconButton, 'hover:text-red-600')}
                    disabled={busy}
                    onClick={() => setToDelete(image)}
                    aria-label={t('common.delete')}
                    title={t('common.delete')}
                  >
                    <Trash2 className="size-4" />
                  </button>
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}

      <ConfirmDialog
        open={toDelete !== null}
        title={t('admin.images.deleteTitle')}
        text={toDelete?.isMain ? t('admin.images.deleteMainText') : t('admin.images.deleteText')}
        loading={remove.isPending}
        onConfirm={() => toDelete && remove.mutate(toDelete.id)}
        onClose={() => setToDelete(null)}
      />
    </div>
  )
}
