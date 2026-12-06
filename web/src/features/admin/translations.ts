import { DEFAULT_LANGUAGE, languages, type Language } from '@/i18n'

/**
 * Languages whose catalog texts are entered as translations. The default language is stored in the
 * main fields (name, description...); every other *enabled* language (locale file with meta.enabled !== false)
 * gets a translation section automatically. The API must list it in "Localization:SupportedLanguages".
 */
export const translationLanguages: Language[] = languages.filter((l) => l.code !== DEFAULT_LANGUAGE)

/** "" -> null for optional API text fields. */
export const emptyToNull = (value: string) => value.trim() || null

/** True when at least one of the texts is filled in (a row with no text means "no translation"). */
export const hasAnyText = (...values: string[]) => values.some((v) => v.trim() !== '')
