import { Suspense, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, NavLink, Outlet, ScrollRestoration, useLocation } from 'react-router'
import { ChevronDown, Clock, LayoutGrid, Mail, MapPin, Menu, Phone } from 'lucide-react'
import { SearchBar } from '@/components/catalog/SearchBar'
import { LanguageSwitcher } from '@/components/LanguageSwitcher'
import { Logo } from '@/components/Logo'
import { Drawer } from '@/components/ui/Drawer'
import { PageLoader } from '@/components/ui/Spinner'
import { publicNav } from '@/config/navigation'
import { site } from '@/config/site'
import { mainCategories, useCategoryTree } from '@/features/catalog/api'
import type { CategoryTree } from '@/types/api'
import { cn } from '@/utils/cn'

const phoneHref = `tel:${site.contact.phone.replace(/\s/g, '')}`

/** Runs `onChange` (a state update) during render when the URL changes — e.g. to close menus after navigating. */
function useOnNavigation(onChange: () => void) {
  const location = useLocation()
  const key = location.pathname + location.search
  const [lastKey, setLastKey] = useState(key)
  if (key !== lastKey) {
    setLastKey(key)
    onChange()
  }
}

function useNavLinks() {
  const { t } = useTranslation()
  return publicNav.map((item) => ({ ...item, label: t(item.labelKey) }))
}

export default function PublicLayout() {
  return (
    <div className="flex min-h-dvh flex-col bg-white">
      <Header />
      <main className="flex-1">
        <Suspense fallback={<PageLoader />}>
          <Outlet />
        </Suspense>
      </main>
      <Footer />
      <ScrollRestoration />
    </div>
  )
}

function Header() {
  const { t } = useTranslation()
  const links = useNavLinks()
  const [menuOpen, setMenuOpen] = useState(false)
  useOnNavigation(() => setMenuOpen(false))

  return (
    <header className="sticky top-0 z-30 border-b border-ink-100 bg-white/95 backdrop-blur">
      {/* Top bar: contact details (desktop only) */}
      <div className="hidden bg-ink-900 text-xs text-ink-300 md:block">
        <div className="mx-auto flex h-8 max-w-7xl items-center justify-between px-6">
          <span className="flex items-center gap-1.5">
            <Clock className="size-3.5" />
            {t('site.workingHours')}
          </span>
          <div className="flex items-center gap-5">
            <LanguageSwitcher />
            <a href={phoneHref} className="flex items-center gap-1.5 hover:text-white">
              <Phone className="size-3.5" />
              {site.contact.phone}
            </a>
            <a href={`mailto:${site.contact.email}`} className="flex items-center gap-1.5 hover:text-white">
              <Mail className="size-3.5" />
              {site.contact.email}
            </a>
          </div>
        </div>
      </div>

      <div className="mx-auto flex h-16 max-w-7xl items-center gap-3 px-4 sm:px-6 lg:gap-8">
        <button
          type="button"
          onClick={() => setMenuOpen(true)}
          className="-ml-1.5 rounded-lg p-1.5 text-ink-700 hover:bg-ink-100 md:hidden"
          aria-label={t('nav.menu')}
        >
          <Menu className="size-6" />
        </button>
        <Link to="/" className="shrink-0" aria-label={site.name}>
          <Logo />
        </Link>
        <SearchBar className="hidden max-w-xl flex-1 md:block" />
        <a
          href={phoneHref}
          className="ml-auto hidden items-center gap-2 text-sm font-semibold text-ink-900 lg:flex"
        >
          <span className="flex size-9 items-center justify-center rounded-full bg-brand-50 text-brand-600">
            <Phone className="size-4" />
          </span>
          {site.contact.phone}
        </a>
        <a href={phoneHref} className="ml-auto rounded-lg p-2 text-ink-700 hover:bg-ink-100 md:hidden" aria-label={t('contact.call')}>
          <Phone className="size-5" />
        </a>
      </div>

      {/* Mobile search */}
      <div className="px-4 pb-3 md:hidden">
        <SearchBar />
      </div>

      {/* Desktop navigation */}
      <nav className="hidden border-t border-ink-100 md:block" aria-label={t('nav.main')}>
        <div className="mx-auto flex h-12 max-w-7xl items-center gap-1 px-6">
          <CategoryMenu />
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className={({ isActive }) =>
                cn(
                  'rounded-lg px-3 py-2 text-sm font-medium transition-colors',
                  isActive ? 'text-brand-600' : 'text-ink-700 hover:bg-ink-50 hover:text-ink-900',
                )
              }
            >
              {link.label}
            </NavLink>
          ))}
        </div>
      </nav>

      <MobileMenu open={menuOpen} onClose={() => setMenuOpen(false)} />
    </header>
  )
}

/** "All categories" dropdown with the category tree (desktop). */
function CategoryMenu() {
  const { t } = useTranslation()
  const { data: tree } = useCategoryTree()
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  useOnNavigation(() => setOpen(false))

  useEffect(() => {
    if (!open) return
    const onPointerDown = (e: PointerEvent) => {
      if (!ref.current?.contains(e.target as Node)) setOpen(false)
    }
    const onKeyDown = (e: KeyboardEvent) => e.key === 'Escape' && setOpen(false)
    document.addEventListener('pointerdown', onPointerDown)
    document.addEventListener('keydown', onKeyDown)
    return () => {
      document.removeEventListener('pointerdown', onPointerDown)
      document.removeEventListener('keydown', onKeyDown)
    }
  }, [open])

  const categories = tree ? mainCategories(tree) : []

  return (
    <div ref={ref} className="relative mr-3">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        className="flex h-9 items-center gap-2 rounded-lg bg-brand-500 px-4 text-sm font-semibold text-white hover:bg-brand-600"
      >
        <LayoutGrid className="size-4" />
        {t('nav.allCategories')}
        <ChevronDown className={cn('size-4 transition-transform', open && 'rotate-180')} />
      </button>
      {open && (
        <div className="absolute top-full left-0 z-40 mt-2 w-[min(44rem,calc(100vw-3rem))] rounded-xl border border-ink-100 bg-white p-5 shadow-xl">
          {categories.length === 0 ? (
            <p className="text-sm text-ink-500">{t('catalog.noCategories')}</p>
          ) : (
            <div className="grid gap-x-8 gap-y-5 sm:grid-cols-2">
              {categories.map((category) => (
                <div key={category.id}>
                  <Link to={`/categories/${category.slug}`} className="font-semibold text-ink-900 hover:text-brand-600">
                    {category.name}
                  </Link>
                  {category.children.length > 0 && (
                    <ul className="mt-1.5 space-y-1">
                      {category.children.map((child) => (
                        <li key={child.id}>
                          <Link to={`/categories/${child.slug}`} className="text-sm text-ink-600 hover:text-brand-600">
                            {child.name}
                          </Link>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
              ))}
            </div>
          )}
          <Link
            to="/products"
            className="mt-5 inline-block border-t border-ink-100 pt-4 text-sm font-medium text-brand-600 hover:text-brand-700"
          >
            {t('catalog.viewAllProducts')} →
          </Link>
        </div>
      )}
    </div>
  )
}

function MobileMenu({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation()
  const links = useNavLinks()
  const { data: tree } = useCategoryTree()

  return (
    <Drawer open={open} onClose={onClose} title={t('nav.menu')}>
      <nav className="space-y-1" aria-label={t('nav.main')}>
        {links.map((link) => (
          <NavLink
            key={link.to}
            to={link.to}
            end={link.end}
            className={({ isActive }) =>
              cn('block rounded-lg px-3 py-2.5 font-medium', isActive ? 'bg-brand-50 text-brand-700' : 'text-ink-800 hover:bg-ink-50')
            }
          >
            {link.label}
          </NavLink>
        ))}
      </nav>
      {tree && tree.length > 0 && (
        <div className="mt-6">
          <p className="px-3 text-xs font-semibold tracking-wide text-ink-500 uppercase">{t('nav.categories')}</p>
          <MobileCategoryList nodes={tree} depth={0} />
        </div>
      )}
      <div className="mt-6 space-y-2 border-t border-ink-100 px-3 pt-5 text-sm text-ink-600">
        <a href={phoneHref} className="flex items-center gap-2">
          <Phone className="size-4" /> {site.contact.phone}
        </a>
        <a href={`mailto:${site.contact.email}`} className="flex items-center gap-2">
          <Mail className="size-4" /> {site.contact.email}
        </a>
        <LanguageSwitcher className="pt-1" />
      </div>
    </Drawer>
  )
}

function MobileCategoryList({ nodes, depth }: { nodes: CategoryTree[]; depth: number }) {
  return (
    <ul className="mt-1">
      {nodes.map((node) => (
        <li key={node.id}>
          <Link
            to={`/categories/${node.slug}`}
            className={cn('block rounded-lg py-2 pr-3 text-sm hover:bg-ink-50', depth === 0 ? 'font-medium text-ink-900' : 'text-ink-600')}
            style={{ paddingLeft: `${0.75 + depth * 1}rem` }}
          >
            {node.name}
          </Link>
          {node.children.length > 0 && <MobileCategoryList nodes={node.children} depth={depth + 1} />}
        </li>
      ))}
    </ul>
  )
}

function Footer() {
  const { t } = useTranslation()
  const links = useNavLinks()
  const { data: tree } = useCategoryTree()
  const categories = tree ? mainCategories(tree).slice(0, 6) : []

  return (
    <footer className="mt-16 bg-ink-900 text-sm text-ink-400">
      <div className="mx-auto grid max-w-7xl gap-10 px-4 py-12 sm:grid-cols-2 sm:px-6 lg:grid-cols-4">
        <div>
          <Logo inverted />
          <p className="mt-4 max-w-xs leading-relaxed">{t('footer.about')}</p>
        </div>
        <div>
          <h2 className="font-semibold text-white">{t('nav.categories')}</h2>
          <ul className="mt-4 space-y-2">
            {categories.map((category) => (
              <li key={category.id}>
                <Link to={`/categories/${category.slug}`} className="hover:text-white">
                  {category.name}
                </Link>
              </li>
            ))}
          </ul>
        </div>
        <div>
          <h2 className="font-semibold text-white">{t('footer.pages')}</h2>
          <ul className="mt-4 space-y-2">
            {links.map((link) => (
              <li key={link.to}>
                <Link to={link.to} className="hover:text-white">
                  {link.label}
                </Link>
              </li>
            ))}
          </ul>
        </div>
        <div>
          <h2 className="font-semibold text-white">{t('nav.contact')}</h2>
          <ul className="mt-4 space-y-3">
            <li className="flex gap-2">
              <Phone className="mt-0.5 size-4 shrink-0" />
              <a href={phoneHref} className="hover:text-white">
                {site.contact.phone}
              </a>
            </li>
            <li className="flex gap-2">
              <Mail className="mt-0.5 size-4 shrink-0" />
              <a href={`mailto:${site.contact.email}`} className="hover:text-white">
                {site.contact.email}
              </a>
            </li>
            <li className="flex gap-2">
              <MapPin className="mt-0.5 size-4 shrink-0" />
              {t('site.address')}
            </li>
            <li className="flex gap-2">
              <Clock className="mt-0.5 size-4 shrink-0" />
              {t('site.workingHours')}
            </li>
          </ul>
        </div>
      </div>
      <div className="border-t border-white/10">
        <div className="mx-auto max-w-7xl px-4 py-5 text-xs sm:px-6">
          © {new Date().getFullYear()} {site.name}. {t('footer.rights')}
        </div>
      </div>
    </footer>
  )
}
