import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'

/**
 * Languages are discovered automatically from ./locales/*.json (+ an optional flag in ./flags/<code>.svg).
 * Adding a language = add one file (e.g. de.json) with the same keys; no code change.
 * Each file describes itself in its "meta" block: { name, locale, enabled }.
 * "enabled": false keeps a prepared language hidden (switcher, admin translation fields) until it is switched on.
 */
type Translation = { meta: { name: string; locale: string; enabled?: boolean } } & Record<string, unknown>

const modules = import.meta.glob<Translation>('./locales/*.json', { eager: true, import: 'default' })
const flags = import.meta.glob<string>('./flags/*.svg', { eager: true, import: 'default', query: '?url' })

const codeOf = (path: string) => path.match(/([\w-]+)\.\w+$/)![1]

export const DEFAULT_LANGUAGE = 'az'
const STORAGE_KEY = 'language'

export interface Language {
  code: string
  name: string
  locale: string
  /** URL of the flag image, if ./flags/<code>.svg exists. */
  flag?: string
}

const flagUrls = Object.fromEntries(Object.entries(flags).map(([path, url]) => [codeOf(path), url]))

const enabledModules = Object.entries(modules)
  .map(([path, translation]) => [codeOf(path), translation] as const)
  .filter(([code, translation]) => code === DEFAULT_LANGUAGE || translation.meta.enabled !== false)

const resources = Object.fromEntries(enabledModules.map(([code, translation]) => [code, { translation }]))

/** Enabled languages, the default one first. */
export const languages: Language[] = enabledModules
  .map(([code, { meta }]) => ({ code, name: meta.name, locale: meta.locale, flag: flagUrls[code] }))
  .sort((a, b) => (a.code === DEFAULT_LANGUAGE ? -1 : b.code === DEFAULT_LANGUAGE ? 1 : a.name.localeCompare(b.name)))

function readStoredLanguage(): string | null {
  try {
    return localStorage.getItem(STORAGE_KEY)
  } catch {
    return null
  }
}

function initialLanguage(): string {
  const stored = readStoredLanguage()
  return stored && stored in resources ? stored : DEFAULT_LANGUAGE
}

/** BCP 47 locale for Intl formatting (e.g. "az-AZ"), taken from the active language file. */
export function currentLocale(): string {
  return languages.find((l) => l.code === i18n.resolvedLanguage)?.locale ?? i18n.resolvedLanguage ?? DEFAULT_LANGUAGE
}

i18n.on('languageChanged', (lng) => {
  document.documentElement.lang = lng
  try {
    localStorage.setItem(STORAGE_KEY, lng)
  } catch {
    // Private mode / blocked storage: the choice simply is not remembered.
  }
})

void i18n.use(initReactI18next).init({
  resources,
  lng: initialLanguage(),
  fallbackLng: DEFAULT_LANGUAGE,
  supportedLngs: Object.keys(resources),
  interpolation: { escapeValue: false }, // React already escapes
})

document.documentElement.lang = i18n.language

export default i18n
