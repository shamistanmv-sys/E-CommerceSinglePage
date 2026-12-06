import { FolderTree, LayoutDashboard, Mail, Package, Palette, UserCog, type LucideIcon } from 'lucide-react'

/**
 * Menus are data: each item has a route and a translation KEY (never a text).
 * The visible label comes from i18n/locales/<lang>.json, so a new language needs no change here.
 */
export interface NavItem {
  to: string
  labelKey: string
  /** Match the route exactly (for index routes like "/" or "/admin"). */
  end?: boolean
  icon?: LucideIcon
}

export const publicNav: NavItem[] = [
  { to: '/', labelKey: 'nav.home', end: true },
  { to: '/products', labelKey: 'nav.catalog' },
  { to: '/about', labelKey: 'nav.about' },
  { to: '/contact', labelKey: 'nav.contact' },
]

export const adminNav: NavItem[] = [
  { to: '/admin', labelKey: 'admin.nav.dashboard', end: true, icon: LayoutDashboard },
  { to: '/admin/categories', labelKey: 'admin.nav.categories', icon: FolderTree },
  { to: '/admin/products', labelKey: 'admin.nav.products', icon: Package },
  { to: '/admin/messages', labelKey: 'admin.nav.messages', icon: Mail },
  { to: '/admin/appearance', labelKey: 'admin.nav.appearance', icon: Palette },
  { to: '/admin/account', labelKey: 'admin.nav.settings', icon: UserCog },
]
