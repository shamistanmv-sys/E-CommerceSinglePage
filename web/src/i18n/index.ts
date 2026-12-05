import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import az from './az.json'

// One language for now. A new language = a new JSON file + an entry in `resources`.
void i18n.use(initReactI18next).init({
  resources: { az: { translation: az } },
  lng: 'az',
  fallbackLng: 'az',
  interpolation: { escapeValue: false }, // React already escapes
})

export default i18n
