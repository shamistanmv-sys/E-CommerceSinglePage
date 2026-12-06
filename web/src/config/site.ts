/**
 * Language-independent shop settings — change them here, nowhere else.
 * Everything that is TEXT (tagline, address, working hours, menus...) lives in i18n/locales/*.json,
 * so translating the site never requires touching code.
 */
export const site = {
  name: 'Usta Market',
  currency: 'AZN',
  /** A product with this many items or fewer is shown as "low stock" (same value as Catalog:LowStockThreshold in the API). */
  lowStockThreshold: 5,
  contact: {
    phone: '+994 50 000 00 00',
    email: 'info@ustamarket.az',
  },
} as const
