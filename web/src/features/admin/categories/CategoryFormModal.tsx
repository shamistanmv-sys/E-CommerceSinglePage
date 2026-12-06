import { useId, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ImageOff, ImagePlus, Trash2 } from 'lucide-react'
import { toast } from 'sonner'
import { z } from 'zod'
import { Button } from '@/components/ui/Button'
import { Checkbox, Select, Textarea } from '@/components/ui/FormControls'
import { Input } from '@/components/ui/Input'
import { Modal } from '@/components/ui/Modal'
import { PageLoader } from '@/components/ui/Spinner'
import { ErrorState } from '@/components/ui/States'
import { getErrorMessage, getFieldErrors } from '@/services/apiClient'
import type { AdminCategory, AdminCategoryTree } from '@/types/api'
import { adminApi, adminKeys, imageRules, invalidateCatalog } from '../api'
import { TranslationSection } from '../TranslationSection'
import { emptyToNull, hasAnyText, translationLanguages } from '../translations'
import { flattenCategories, indentLabel, selfAndDescendantIds } from './categoryTree'

const SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*$/

interface CategoryFormModalProps {
  open: boolean
  /** null = create a new category. */
  categoryId: string | null
  defaultParentId?: string | null
  tree: AdminCategoryTree[]
  onClose: () => void
}

export function CategoryFormModal({ open, categoryId, defaultParentId, tree, onClose }: CategoryFormModalProps) {
  const { t } = useTranslation()
  const formId = useId()
  const isEdit = categoryId !== null

  const query = useQuery({
    queryKey: adminKeys.category(categoryId ?? ''),
    queryFn: () => adminApi.categories.get(categoryId!),
    enabled: open && isEdit,
  })

  const [submitting, setSubmitting] = useState(false)

  return (
    <Modal
      open={open}
      onClose={onClose}
      size="lg"
      title={isEdit ? t('admin.categories.editTitle') : t('admin.categories.createTitle')}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('common.cancel')}
          </Button>
          <Button type="submit" form={formId} loading={submitting} disabled={isEdit && !query.data}>
            {t('common.save')}
          </Button>
        </>
      }
    >
      {!isEdit ? (
        <CategoryForm
          formId={formId}
          tree={tree}
          defaultParentId={defaultParentId ?? null}
          onSubmittingChange={setSubmitting}
          onDone={onClose}
        />
      ) : query.isPending ? (
        <PageLoader />
      ) : query.error ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          <CategoryImage category={query.data} />
          <CategoryForm
            formId={formId}
            tree={tree}
            category={query.data}
            onSubmittingChange={setSubmitting}
            onDone={onClose}
          />
        </>
      )}
    </Modal>
  )
}

function CategoryForm({
  formId,
  tree,
  category,
  defaultParentId = null,
  onSubmittingChange,
  onDone,
}: {
  formId: string
  tree: AdminCategoryTree[]
  category?: AdminCategory
  defaultParentId?: string | null
  onSubmittingChange: (submitting: boolean) => void
  onDone: () => void
}) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()

  const schema = z.object({
    name: z.string().trim().min(1, t('admin.validation.required')).max(150, t('admin.validation.maxLength', { count: 150 })),
    slug: z
      .string()
      .trim()
      .max(180, t('admin.validation.maxLength', { count: 180 }))
      .refine((v) => v === '' || SLUG_PATTERN.test(v), t('admin.validation.slug')),
    parentId: z.string(),
    description: z.string().max(2000, t('admin.validation.maxLength', { count: 2000 })),
    isActive: z.boolean(),
    translations: z.array(
      z
        .object({
          language: z.string(),
          name: z.string().max(150, t('admin.validation.maxLength', { count: 150 })),
          description: z.string().max(2000, t('admin.validation.maxLength', { count: 2000 })),
        })
        // The name is required once any text of the language is filled in.
        .refine((row) => !hasAnyText(row.description) || hasAnyText(row.name), {
          path: ['name'],
          message: t('admin.validation.required'),
        }),
    ),
  })
  type FormValues = z.infer<typeof schema>

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      name: category?.name ?? '',
      slug: category?.slug ?? '',
      parentId: category?.parentId ?? defaultParentId ?? '',
      description: category?.description ?? '',
      isActive: category?.isActive ?? true,
      translations: translationLanguages.map(({ code }) => {
        const saved = category?.translations.find((tr) => tr.language === code)
        return { language: code, name: saved?.name ?? '', description: saved?.description ?? '' }
      }),
    },
  })

  // A category cannot be moved under itself or under one of its own children.
  const blocked = category ? selfAndDescendantIds(tree, category.id) : new Set<string>()
  const parentOptions = flattenCategories(tree).filter((c) => !blocked.has(c.id))

  const onSubmit = async (values: FormValues) => {
    onSubmittingChange(true)
    const request = {
      name: values.name,
      slug: values.slug || null,
      description: values.description.trim() || null,
      parentId: values.parentId || null,
      // null: the API keeps the current position, or appends to the end of a new parent.
      sortOrder: null,
      isActive: values.isActive,
      // A language with no text is left out (= no translation, the default-language text is shown).
      translations: values.translations
        .filter((tr) => hasAnyText(tr.name, tr.description))
        .map((tr) => ({ language: tr.language, name: tr.name.trim(), description: emptyToNull(tr.description) })),
    }
    try {
      if (category) await adminApi.categories.update(category.id, request)
      else await adminApi.categories.create(request)
      await invalidateCatalog(queryClient)
      toast.success(category ? t('admin.categories.updated') : t('admin.categories.created'))
      onDone()
    } catch (error) {
      const fieldErrors = getFieldErrors(error)
      const known = (['name', 'slug', 'parentId', 'description'] as const).filter((f) => fieldErrors[f])
      known.forEach((field) => setError(field, { message: fieldErrors[field] }))
      if (known.length === 0) toast.error(getErrorMessage(error))
    } finally {
      onSubmittingChange(false)
    }
  }

  return (
    <form id={formId} onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
      <Input label={t('admin.categories.name')} autoFocus error={errors.name?.message} {...register('name')} />
      <Input
        label={t('admin.fields.slug')}
        hint={t('admin.fields.slugHint')}
        error={errors.slug?.message}
        {...register('slug')}
      />
      <Select label={t('admin.categories.parent')} error={errors.parentId?.message} {...register('parentId')}>
        <option value="">{t('admin.categories.noParent')}</option>
        {parentOptions.map((option) => (
          <option key={option.id} value={option.id}>
            {indentLabel(option)}
            {option.isActive ? '' : ` (${t('common.inactive').toLowerCase()})`}
          </option>
        ))}
      </Select>
      <Textarea
        label={t('admin.fields.description')}
        rows={3}
        error={errors.description?.message}
        {...register('description')}
      />
      <Checkbox
        label={t('admin.categories.isActive')}
        description={t('admin.categories.isActiveHint')}
        {...register('isActive')}
      />
      {translationLanguages.map((language, index) => (
        <TranslationSection key={language.code} language={language}>
          <Input
            label={t('admin.categories.name')}
            error={errors.translations?.[index]?.name?.message}
            {...register(`translations.${index}.name`)}
          />
          <Textarea
            label={t('admin.fields.description')}
            rows={2}
            error={errors.translations?.[index]?.description?.message}
            {...register(`translations.${index}.description`)}
          />
        </TranslationSection>
      ))}
    </form>
  )
}

function CategoryImage({ category }: { category: AdminCategory }) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const inputRef = useRef<HTMLInputElement>(null)

  const onSuccess = async (updated: AdminCategory) => {
    queryClient.setQueryData(adminKeys.category(updated.id), updated)
    await invalidateCatalog(queryClient)
  }

  const upload = useMutation({
    mutationFn: (file: File) => adminApi.categories.uploadImage(category.id, file),
    onSuccess: async (updated) => {
      await onSuccess(updated)
      toast.success(t('admin.images.uploaded'))
    },
    onError: (error) => toast.error(getErrorMessage(error)),
  })

  const remove = useMutation({
    mutationFn: () => adminApi.categories.removeImage(category.id),
    onSuccess,
    onError: (error) => toast.error(getErrorMessage(error)),
  })

  const onFile = (file: File | undefined) => {
    if (!file) return
    if (!imageRules.types.includes(file.type)) return void toast.error(t('admin.images.invalidType', { name: file.name }))
    if (file.size > imageRules.maxBytes) return void toast.error(t('admin.images.tooLarge', { name: file.name }))
    upload.mutate(file)
  }

  return (
    <div className="mb-5 flex items-center gap-4 rounded-lg border border-ink-100 bg-ink-50 p-3">
      <div className="flex size-20 shrink-0 items-center justify-center overflow-hidden rounded-lg bg-white ring-1 ring-ink-100">
        {category.imageUrl ? (
          <img src={category.imageUrl} alt="" className="size-full object-cover" />
        ) : (
          <ImageOff className="size-6 text-ink-300" />
        )}
      </div>
      <div className="min-w-0 flex-1">
        <p className="text-sm font-medium text-ink-800">{t('admin.categories.image')}</p>
        <p className="text-xs text-ink-500">{t('admin.images.rules')}</p>
        <div className="mt-2 flex flex-wrap gap-2">
          <input
            ref={inputRef}
            type="file"
            accept={imageRules.accept}
            className="hidden"
            onChange={(e) => {
              onFile(e.target.files?.[0])
              e.target.value = ''
            }}
          />
          <Button
            size="sm"
            variant="secondary"
            icon={<ImagePlus className="size-4" />}
            loading={upload.isPending}
            onClick={() => inputRef.current?.click()}
          >
            {category.imageUrl ? t('admin.images.replace') : t('admin.images.upload')}
          </Button>
          {category.imageUrl && (
            <Button
              size="sm"
              variant="ghost"
              icon={<Trash2 className="size-4" />}
              loading={remove.isPending}
              onClick={() => remove.mutate()}
            >
              {t('admin.images.remove')}
            </Button>
          )}
        </div>
      </div>
    </div>
  )
}
