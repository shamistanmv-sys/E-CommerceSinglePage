import { useEffect, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { AlertTriangle, Check, RotateCcw, ShoppingBag, Star } from 'lucide-react'
import { toast } from 'sonner'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { Logo } from '@/components/Logo'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card, CardHeader } from '@/components/ui/Card'
import { PageLoader } from '@/components/ui/Spinner'
import { ErrorState } from '@/components/ui/States'
import { getErrorMessage } from '@/services/apiClient'
import { cn } from '@/utils/cn'
import { formatPrice } from '@/utils/format'
import {
  applyBrandColor,
  BRAND_PRESETS,
  contrastWithWhite,
  DEFAULT_BRAND_COLOR,
  settingsApi,
  settingsKeys,
  useSiteSettings,
} from '@/features/theme/theme'

const HEX = /^#[0-9a-f]{6}$/i

export default function AppearancePage() {
  const { t } = useTranslation()
  const settings = useSiteSettings()

  return (
    <>
      <AdminPageHeader title={t('admin.appearance.title')} subtitle={t('admin.appearance.subtitle')} />
      {settings.isPending ? (
        <PageLoader />
      ) : settings.error ? (
        <Card>
          <ErrorState error={settings.error} onRetry={() => void settings.refetch()} />
        </Card>
      ) : (
        <ColorEditor savedColor={settings.data.brandColor.toUpperCase()} />
      )}
    </>
  )
}

function ColorEditor({ savedColor }: { savedColor: string }) {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const [color, setColor] = useState(savedColor)
  const [hexInput, setHexInput] = useState(savedColor)

  const pick = (value: string) => {
    const upper = value.toUpperCase()
    setColor(upper)
    setHexInput(upper)
  }

  // Live preview on the whole admin while choosing; back to the saved colour when leaving unsaved.
  useEffect(() => {
    applyBrandColor(color, false)
  }, [color])
  useEffect(() => () => applyBrandColor(queryClient.getQueryData<{ brandColor: string }>(settingsKeys.all)?.brandColor ?? savedColor), [queryClient, savedColor])

  const save = useMutation({
    mutationFn: () => settingsApi.update({ brandColor: color }),
    onSuccess: (updated) => {
      queryClient.setQueryData(settingsKeys.all, updated)
      applyBrandColor(updated.brandColor)
      toast.success(t('admin.appearance.saved'))
    },
    onError: (error) => toast.error(getErrorMessage(error)),
  })

  const dirty = color !== savedColor
  const lowContrast = contrastWithWhite(color) < 3

  return (
    <div className="grid gap-6 lg:grid-cols-5">
      <Card className="lg:col-span-2">
        <CardHeader title={t('admin.appearance.brandColor')} />
        <div className="space-y-6 p-5">
          <div>
            <p className="mb-3 text-sm font-medium text-ink-700">{t('admin.appearance.presets')}</p>
            <div className="grid grid-cols-4 gap-3">
              {BRAND_PRESETS.map((preset) => {
                const active = preset.color === color
                return (
                  <button
                    key={preset.color}
                    type="button"
                    onClick={() => pick(preset.color)}
                    aria-pressed={active}
                    title={t(`admin.appearance.colors.${preset.name}`)}
                    className={cn(
                      'flex flex-col items-center gap-1.5 rounded-lg p-2 text-xs text-ink-600 transition-colors hover:bg-ink-50',
                      active && 'bg-ink-50 font-medium text-ink-900',
                    )}
                  >
                    <span
                      className={cn('flex size-10 items-center justify-center rounded-full ring-offset-2', active && 'ring-2 ring-ink-900')}
                      style={{ backgroundColor: preset.color }}
                    >
                      {active && <Check className="size-5 text-white" />}
                    </span>
                    {t(`admin.appearance.colors.${preset.name}`)}
                  </button>
                )
              })}
            </div>
          </div>

          <div>
            <p className="mb-2 text-sm font-medium text-ink-700">{t('admin.appearance.custom')}</p>
            <div className="flex items-center gap-3">
              <input
                type="color"
                value={color}
                onChange={(e) => pick(e.target.value)}
                aria-label={t('admin.appearance.custom')}
                className="h-10 w-14 cursor-pointer rounded-lg border border-ink-200 bg-white p-1"
              />
              <input
                value={hexInput}
                onChange={(e) => {
                  const value = e.target.value.trim()
                  setHexInput(value)
                  if (HEX.test(value)) setColor(value.toUpperCase())
                }}
                maxLength={7}
                spellCheck={false}
                aria-label="HEX"
                className={cn(
                  'h-10 w-32 rounded-lg border px-3 font-mono text-sm uppercase focus:ring-2 focus:outline-none',
                  HEX.test(hexInput) ? 'border-ink-200 focus:border-brand-500 focus:ring-brand-100' : 'border-red-400 focus:ring-red-100',
                )}
              />
            </div>
            {!HEX.test(hexInput) && <p className="mt-1.5 text-sm text-red-600">{t('admin.appearance.invalidHex')}</p>}
          </div>

          {lowContrast && (
            <p className="flex gap-2 rounded-lg bg-amber-50 p-3 text-sm text-amber-800">
              <AlertTriangle className="mt-0.5 size-4 shrink-0" />
              {t('admin.appearance.lowContrast')}
            </p>
          )}

          <div className="flex flex-wrap gap-2 border-t border-ink-100 pt-5">
            <Button onClick={() => save.mutate()} loading={save.isPending} disabled={!dirty}>
              {t('common.save')}
            </Button>
            <Button variant="secondary" onClick={() => pick(savedColor)} disabled={!dirty || save.isPending}>
              {t('common.cancel')}
            </Button>
            <Button
              variant="ghost"
              icon={<RotateCcw className="size-4" />}
              onClick={() => pick(DEFAULT_BRAND_COLOR)}
              disabled={color === DEFAULT_BRAND_COLOR}
            >
              {t('admin.appearance.reset')}
            </Button>
          </div>
          <p className="text-xs text-ink-500">{t('admin.appearance.note')}</p>
        </div>
      </Card>

      <Card className="overflow-hidden lg:col-span-3">
        <CardHeader title={t('admin.appearance.preview')} />
        <Preview />
      </Card>
    </div>
  )
}

/** A miniature of the public site built from the same brand-* classes, so it follows the chosen colour. */
function Preview() {
  const { t } = useTranslation()
  return (
    <div className="bg-white">
      <div className="flex items-center justify-between border-b border-ink-100 px-5 py-3">
        <Logo />
        <span className="rounded-lg bg-brand-500 px-3 py-1.5 text-xs font-semibold text-white">{t('nav.allCategories')}</span>
      </div>
      <div className="bg-ink-900 px-5 py-8">
        <p className="inline-flex rounded-full bg-white/10 px-3 py-1 text-xs font-medium text-brand-300">{t('home.heroBadge')}</p>
        <p className="mt-3 text-2xl font-bold text-white">Usta Market</p>
        <div className="mt-4 flex gap-2">
          <span className="rounded-lg bg-brand-500 px-4 py-2 text-sm font-medium text-white">{t('home.heroCta')}</span>
          <span className="rounded-lg px-4 py-2 text-sm font-medium text-white ring-1 ring-white/20">{t('home.heroContact')}</span>
        </div>
      </div>
      <div className="grid gap-4 p-5 sm:grid-cols-2">
        <div className="rounded-xl border border-ink-100 p-4">
          <div className="flex aspect-[4/3] items-center justify-center rounded-lg bg-brand-50">
            <ShoppingBag className="size-10 text-brand-500" />
          </div>
          <p className="mt-3 text-xs font-medium text-ink-500 uppercase">{t('admin.appearance.sampleCategory')}</p>
          <p className="font-semibold text-ink-900 hover:text-brand-600">{t('admin.appearance.sampleProduct')}</p>
          <p className="mt-1 font-bold text-ink-900">{formatPrice(159)}</p>
        </div>
        <div className="space-y-3">
          <div className="flex flex-wrap gap-2">
            <Badge tone="brand">{t('admin.messages.new')}</Badge>
            <Badge tone="brand">
              <Star className="mr-1 size-3" /> {t('admin.products.featured')}
            </Badge>
          </div>
          <p className="text-sm font-semibold text-brand-600">{t('catalog.viewAllProducts')} →</p>
          <div className="h-1 w-10 rounded-full bg-brand-500" />
          <div className="rounded-xl bg-brand-500 p-4 text-white">
            <p className="font-semibold">{t('home.ctaTitle')}</p>
            <p className="mt-1 text-sm text-brand-50">{t('home.ctaText')}</p>
          </div>
          <div className="flex gap-1">
            {[50, 100, 200, 300, 400, 500, 600, 700, 800, 900].map((shade) => (
              <span
                key={shade}
                title={`brand-${shade}`}
                className="h-6 flex-1 rounded"
                style={{ backgroundColor: `var(--color-brand-${shade})` }}
              />
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}
