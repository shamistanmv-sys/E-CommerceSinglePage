import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'
import { toast } from 'sonner'
import { z } from 'zod'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { Button, buttonClasses } from '@/components/ui/Button'
import { Card, CardHeader } from '@/components/ui/Card'
import { Checkbox, Select, Textarea } from '@/components/ui/FormControls'
import { Input } from '@/components/ui/Input'
import { PageLoader } from '@/components/ui/Spinner'
import { ErrorState } from '@/components/ui/States'
import { getErrorMessage, getErrorStatus, getFieldErrors } from '@/services/apiClient'
import type { AdminCategoryTree, AdminProduct, UpsertProductRequest } from '@/types/api'
import NotFoundPage from '@/pages/NotFoundPage'
import { adminApi, adminKeys, invalidateCatalog } from '../api'
import { flattenCategories, indentLabel } from '../categories/categoryTree'
import { TranslationSection } from '../TranslationSection'
import { emptyToNull, hasAnyText, translationLanguages } from '../translations'
import { ProductImagesManager } from './ProductImagesManager'

const SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*$/
/** Up to 2 decimals, "," or "." as the separator (users type "12,50"). */
const MONEY_PATTERN = /^\d+([.,]\d{1,2})?$/
const toNumber = (value: string) => Number(value.replace(',', '.'))

export default function ProductFormPage() {
  const { t } = useTranslation()
  const { id } = useParams()
  const isEdit = id !== undefined && id !== 'new'

  const product = useQuery({
    queryKey: adminKeys.product(id ?? ''),
    queryFn: () => adminApi.products.get(id!),
    enabled: isEdit,
  })
  const categories = useQuery({ queryKey: adminKeys.categoryTree, queryFn: adminApi.categories.tree })

  const title = isEdit ? t('admin.products.editTitle') : t('admin.products.createTitle')
  const loading = categories.isPending || (isEdit && product.isPending)
  const error = categories.error ?? (isEdit ? product.error : null)

  if (isEdit && getErrorStatus(product.error) === 404) return <NotFoundPage />

  return (
    <>
      <Link
        to="/admin/products"
        className="mb-3 inline-flex items-center gap-1 text-sm font-medium text-ink-500 hover:text-ink-900"
      >
        <ArrowLeft className="size-4" />
        {t('admin.products.backToList')}
      </Link>
      <AdminPageHeader title={isEdit && product.data ? product.data.name : title} subtitle={isEdit ? title : undefined} />

      {loading ? (
        <PageLoader />
      ) : error ? (
        <Card>
          <ErrorState
            error={error}
            onRetry={() => {
              void categories.refetch()
              if (isEdit) void product.refetch()
            }}
          />
        </Card>
      ) : (
        // key: remount the form with fresh defaults when switching between products.
        <ProductForm key={product.data?.id ?? 'new'} product={isEdit ? product.data : undefined} tree={categories.data!} />
      )}
    </>
  )
}

function ProductForm({ product, tree }: { product?: AdminProduct; tree: AdminCategoryTree[] }) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const navigate = useNavigate()

  const required = t('admin.validation.required')
  const max = (count: number) => t('admin.validation.maxLength', { count })

  const schema = z
    .object({
      name: z.string().trim().min(1, required).max(200, max(200)),
      slug: z
        .string()
        .trim()
        .max(220, max(220))
        .refine((v) => v === '' || SLUG_PATTERN.test(v), t('admin.validation.slug')),
      sku: z.string().trim().min(1, required).max(64, max(64)),
      categoryId: z.string().min(1, t('admin.validation.categoryRequired')),
      shortDescription: z.string().max(500, max(500)),
      description: z.string().max(10000, max(10000)),
      price: z
        .string()
        .trim()
        .min(1, required)
        .refine((v) => MONEY_PATTERN.test(v), t('admin.validation.price'))
        .refine((v) => toNumber(v) > 0, t('admin.validation.pricePositive')),
      discountPrice: z
        .string()
        .trim()
        .refine((v) => v === '' || MONEY_PATTERN.test(v), t('admin.validation.price'))
        .refine((v) => v === '' || toNumber(v) > 0, t('admin.validation.pricePositive')),
      stockQuantity: z
        .string()
        .trim()
        .min(1, required)
        .refine((v) => /^\d+$/.test(v), t('admin.validation.stock')),
      isActive: z.boolean(),
      isFeatured: z.boolean(),
      translations: z.array(
        z
          .object({
            language: z.string(),
            name: z.string().max(200, max(200)),
            shortDescription: z.string().max(500, max(500)),
            description: z.string().max(10000, max(10000)),
          })
          // The name is required once any text of the language is filled in.
          .refine((row) => !hasAnyText(row.shortDescription, row.description) || hasAnyText(row.name), {
            path: ['name'],
            message: required,
          }),
      ),
    })
    .refine((v) => v.discountPrice === '' || toNumber(v.discountPrice) < toNumber(v.price), {
      path: ['discountPrice'],
      message: t('admin.validation.discountLessThanPrice'),
    })
  type FormValues = z.infer<typeof schema>

  const {
    register,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting, isDirty },
  } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      name: product?.name ?? '',
      slug: product?.slug ?? '',
      sku: product?.sku ?? '',
      categoryId: product?.categoryId ?? '',
      shortDescription: product?.shortDescription ?? '',
      description: product?.description ?? '',
      price: product ? String(product.price) : '',
      discountPrice: product?.discountPrice != null ? String(product.discountPrice) : '',
      stockQuantity: product ? String(product.stockQuantity) : '0',
      isActive: product?.isActive ?? true,
      isFeatured: product?.isFeatured ?? false,
      translations: translationLanguages.map(({ code }) => {
        const saved = product?.translations.find((tr) => tr.language === code)
        return {
          language: code,
          name: saved?.name ?? '',
          shortDescription: saved?.shortDescription ?? '',
          description: saved?.description ?? '',
        }
      }),
    },
  })

  const onSubmit = async (values: FormValues) => {
    const request: UpsertProductRequest = {
      name: values.name,
      slug: values.slug || null,
      sku: values.sku,
      categoryId: values.categoryId,
      shortDescription: values.shortDescription.trim() || null,
      description: values.description.trim() || null,
      price: toNumber(values.price),
      discountPrice: values.discountPrice ? toNumber(values.discountPrice) : null,
      stockQuantity: Number(values.stockQuantity),
      isActive: values.isActive,
      isFeatured: values.isFeatured,
      // A language with no text is left out (= no translation, the default-language text is shown).
      translations: values.translations
        .filter((tr) => hasAnyText(tr.name, tr.shortDescription, tr.description))
        .map((tr) => ({
          language: tr.language,
          name: tr.name.trim(),
          shortDescription: emptyToNull(tr.shortDescription),
          description: emptyToNull(tr.description),
        })),
    }
    try {
      if (product) {
        const saved = await adminApi.products.update(product.id, request)
        queryClient.setQueryData(adminKeys.product(saved.id), saved)
        await invalidateCatalog(queryClient)
        reset({ ...values, slug: saved.slug })
        toast.success(t('admin.products.updated'))
      } else {
        const created = await adminApi.products.create(request)
        await invalidateCatalog(queryClient)
        toast.success(t('admin.products.created'))
        // Images can only be attached to an existing product: continue on the edit page.
        navigate(`/admin/products/${created.id}`, { replace: true })
      }
    } catch (error) {
      const fieldErrors = getFieldErrors(error)
      const fields = Object.keys(schema.shape) as (keyof FormValues)[]
      const known = fields.filter((f) => fieldErrors[f])
      known.forEach((field) => setError(field, { message: fieldErrors[field] }))
      if (known.length === 0) toast.error(getErrorMessage(error))
    }
  }

  const categoryOptions = flattenCategories(tree)

  return (
    <div className="grid gap-6 lg:grid-cols-3">
      <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-6 lg:col-span-2">
        <Card>
          <CardHeader title={t('admin.products.sectionMain')} />
          <div className="space-y-4 p-5">
            <Input label={t('admin.products.name')} error={errors.name?.message} {...register('name')} />
            <div className="grid gap-4 sm:grid-cols-2">
              <Input label={t('admin.products.sku')} error={errors.sku?.message} {...register('sku')} />
              <Input
                label={t('admin.fields.slug')}
                hint={t('admin.fields.slugHint')}
                error={errors.slug?.message}
                {...register('slug')}
              />
            </div>
            <Select label={t('admin.products.category')} error={errors.categoryId?.message} {...register('categoryId')}>
              <option value="">{t('admin.products.selectCategory')}</option>
              {categoryOptions.map((c) => (
                <option key={c.id} value={c.id}>
                  {indentLabel(c)}
                  {c.isActive ? '' : ` (${t('common.inactive').toLowerCase()})`}
                </option>
              ))}
            </Select>
            <Textarea
              label={t('admin.products.shortDescription')}
              rows={2}
              error={errors.shortDescription?.message}
              {...register('shortDescription')}
            />
            <Textarea
              label={t('admin.fields.description')}
              rows={8}
              error={errors.description?.message}
              {...register('description')}
            />
          </div>
        </Card>

        {translationLanguages.length > 0 && (
          <Card>
            <CardHeader title={t('admin.translations.title')} />
            <div className="space-y-4 p-5">
              {translationLanguages.map((language, index) => (
                <TranslationSection key={language.code} language={language}>
                  <Input
                    label={t('admin.products.name')}
                    error={errors.translations?.[index]?.name?.message}
                    {...register(`translations.${index}.name`)}
                  />
                  <Textarea
                    label={t('admin.products.shortDescription')}
                    rows={2}
                    error={errors.translations?.[index]?.shortDescription?.message}
                    {...register(`translations.${index}.shortDescription`)}
                  />
                  <Textarea
                    label={t('admin.fields.description')}
                    rows={6}
                    error={errors.translations?.[index]?.description?.message}
                    {...register(`translations.${index}.description`)}
                  />
                </TranslationSection>
              ))}
            </div>
          </Card>
        )}

        <Card>
          <CardHeader title={t('admin.products.sectionPricing')} />
          <div className="grid gap-4 p-5 sm:grid-cols-3">
            <Input
              label={t('admin.products.priceAzn')}
              inputMode="decimal"
              error={errors.price?.message}
              {...register('price')}
            />
            <Input
              label={t('admin.products.discountPrice')}
              hint={t('admin.products.discountHint')}
              inputMode="decimal"
              error={errors.discountPrice?.message}
              {...register('discountPrice')}
            />
            <Input
              label={t('admin.products.stock')}
              inputMode="numeric"
              error={errors.stockQuantity?.message}
              {...register('stockQuantity')}
            />
          </div>
        </Card>

        <Card>
          <CardHeader title={t('admin.products.sectionVisibility')} />
          <div className="space-y-4 p-5">
            <Checkbox
              label={t('admin.products.isActive')}
              description={t('admin.products.isActiveHint')}
              {...register('isActive')}
            />
            <Checkbox
              label={t('admin.products.isFeatured')}
              description={t('admin.products.isFeaturedHint')}
              {...register('isFeatured')}
            />
          </div>
        </Card>

        <div className="sticky bottom-0 -mx-4 flex justify-end gap-2 border-t border-ink-100 bg-white/90 px-4 py-3 backdrop-blur sm:mx-0 sm:rounded-xl sm:border">
          <Link to="/admin/products" className={buttonClasses('secondary')}>
            {t('common.cancel')}
          </Link>
          <Button type="submit" loading={isSubmitting} disabled={!!product && !isDirty}>
            {product ? t('common.save') : t('admin.products.createAndContinue')}
          </Button>
        </div>
      </form>

      <div className="lg:col-span-1">
        <Card className="lg:sticky lg:top-6">
          <CardHeader title={t('admin.images.title')} />
          <div className="p-5">
            {product ? (
              <ProductImagesManager productId={product.id} images={product.images} />
            ) : (
              <p className="text-sm text-ink-500">{t('admin.images.saveFirst')}</p>
            )}
          </div>
        </Card>
      </div>
    </div>
  )
}
