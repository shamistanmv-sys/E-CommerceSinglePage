import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Languages } from 'lucide-react'
import type { Language } from '@/i18n'

/** Frame for the texts of one additional language in the admin forms. */
export function TranslationSection({ language, children }: { language: Language; children: ReactNode }) {
  const { t } = useTranslation()
  return (
    <fieldset className="space-y-4 rounded-lg border border-ink-100 p-4">
      <legend className="flex items-center gap-1.5 px-1 text-sm font-medium text-ink-700">
        <Languages className="size-4 text-ink-400" />
        {language.name} ({language.code})
      </legend>
      <p className="text-xs text-ink-500">{t('admin.translations.hint')}</p>
      {children}
    </fieldset>
  )
}
