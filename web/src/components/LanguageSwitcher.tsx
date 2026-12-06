import { useTranslation } from 'react-i18next'
import { languages } from '@/i18n'
import { cn } from '@/utils/cn'

/**
 * Language picker shown as flags (the language name is only the tooltip / screen-reader label).
 * Built from the enabled locale files; hidden while the site has a single language.
 */
export function LanguageSwitcher({ className }: { className?: string }) {
  const { t, i18n } = useTranslation()
  if (languages.length < 2) return null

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
              'flex h-4 w-6 cursor-pointer overflow-hidden rounded-sm ring-1 ring-black/15 transition',
              active ? 'opacity-100 ring-2 ring-brand-500' : 'opacity-50 hover:opacity-100',
            )}
          >
            {language.flag ? (
              <img src={language.flag} alt="" className="size-full object-cover" />
            ) : (
              <span className="m-auto text-[10px] font-semibold uppercase">{language.code}</span>
            )}
          </button>
        )
      })}
    </div>
  )
}
