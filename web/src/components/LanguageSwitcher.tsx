import { useTranslation } from 'react-i18next'
import { languages } from '@/i18n'
import { cn } from '@/utils/cn'

type Language = (typeof languages)[number]

function Flag({ language }: { language: Language }) {
  return language.flag ? (
    <img src={language.flag} alt="" className="size-full object-cover" />
  ) : (
    <span className="m-auto text-[10px] font-semibold uppercase">{language.code}</span>
  )
}

const flagBox = 'flex h-4 w-6 overflow-hidden rounded-sm ring-1 ring-black/15'

/**
 * Language picker shown as flags (the language name is only the tooltip / screen-reader label).
 * Built from the enabled locale files. With a single language the flag is shown as a plain
 * indicator (nothing to switch to); it becomes a picker as soon as a second language is enabled.
 */
export function LanguageSwitcher({ className }: { className?: string }) {
  const { t, i18n } = useTranslation()
  if (languages.length === 0) return null

  if (languages.length === 1) {
    const only = languages[0]
    return (
      <span title={only.name} aria-label={only.name} role="img" className={cn(flagBox, className)}>
        <Flag language={only} />
      </span>
    )
  }

  return (
    <div role="group" aria-label={t('common.language')} className={cn('flex items-center gap-1.5', className)}>
      {languages.map((language) => {
        const active = language.code === i18n.resolvedLanguage
        return (
          <button
            key={language.code}
            type="button"
            title={language.name}
            aria-label={language.name}
            aria-pressed={active}
            onClick={() => void i18n.changeLanguage(language.code)}
            className={cn(
              flagBox,
              'cursor-pointer transition',
              active ? 'opacity-100 ring-2 ring-brand-500' : 'opacity-50 hover:opacity-100',
            )}
          >
            <Flag language={language} />
          </button>
        )
      })}
    </div>
  )
}
