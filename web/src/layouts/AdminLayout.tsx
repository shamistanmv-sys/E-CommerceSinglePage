import { Suspense, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, NavLink, Outlet } from 'react-router'
import { ExternalLink, FolderTree, LayoutDashboard, LogOut, Mail, Menu, Package, Palette, UserCog, X } from 'lucide-react'
import { Logo } from '@/components/Logo'
import { PageLoader } from '@/components/ui/Spinner'
import { useAuth } from '@/features/auth/AuthContext'
import { cn } from '@/utils/cn'

const navItems = [
  { to: '/admin', end: true, icon: LayoutDashboard, label: 'admin.nav.dashboard' },
  { to: '/admin/categories', icon: FolderTree, label: 'admin.nav.categories' },
  { to: '/admin/products', icon: Package, label: 'admin.nav.products' },
  { to: '/admin/messages', icon: Mail, label: 'admin.nav.messages' },
  { to: '/admin/appearance', icon: Palette, label: 'admin.nav.appearance' },
  { to: '/admin/account', icon: UserCog, label: 'admin.nav.settings' },
] as const

export default function AdminLayout() {
  const { t } = useTranslation()
  const { user, logout } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)

  const sidebar = (
    <div className="flex h-full flex-col bg-ink-900 text-ink-200">
      <div className="flex h-16 items-center px-5">
        <Link to="/admin">
          <Logo inverted />
        </Link>
      </div>
      <nav className="flex-1 space-y-1 px-3 py-4">
        {navItems.map(({ to, icon: Icon, label, ...rest }) => (
          <NavLink
            key={to}
            to={to}
            end={'end' in rest}
            onClick={() => setMobileOpen(false)}
            className={({ isActive }) =>
              cn(
                'flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors',
                isActive ? 'bg-white/10 text-white' : 'text-ink-300 hover:bg-white/5 hover:text-white',
              )
            }
          >
            {({ isActive }) => (
              <>
                <Icon className={cn('size-4.5', isActive && 'text-brand-400')} />
                {t(label)}
              </>
            )}
          </NavLink>
        ))}
      </nav>
      <div className="border-t border-white/10 p-3">
        <a
          href="/"
          target="_blank"
          rel="noreferrer"
          className="flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm text-ink-300 hover:bg-white/5 hover:text-white"
        >
          <ExternalLink className="size-4.5" />
          {t('admin.viewSite')}
        </a>
      </div>
    </div>
  )

  return (
    <div className="min-h-dvh bg-ink-50">
      <meta name="robots" content="noindex" />

      {/* Desktop sidebar */}
      <aside className="fixed inset-y-0 left-0 hidden w-64 lg:block">{sidebar}</aside>

      {/* Mobile drawer */}
      {mobileOpen && (
        <div className="fixed inset-0 z-40 lg:hidden" role="dialog" aria-modal="true">
          <div className="absolute inset-0 bg-ink-950/60" onClick={() => setMobileOpen(false)} />
          <aside className="absolute inset-y-0 left-0 w-72 max-w-[85%] shadow-xl">
            {sidebar}
            <button
              type="button"
              onClick={() => setMobileOpen(false)}
              className="absolute top-4 right-3 rounded-lg p-1.5 text-ink-300 hover:bg-white/10 hover:text-white"
              aria-label={t('common.close')}
            >
              <X className="size-5" />
            </button>
          </aside>
        </div>
      )}

      <div className="lg:pl-64">
        <header className="sticky top-0 z-30 flex h-16 items-center gap-3 border-b border-ink-100 bg-white/90 px-4 backdrop-blur sm:px-6">
          <button
            type="button"
            onClick={() => setMobileOpen(true)}
            className="-ml-1 rounded-lg p-2 text-ink-600 hover:bg-ink-100 lg:hidden"
            aria-label={t('nav.menu')}
          >
            <Menu className="size-5" />
          </button>
          <div className="flex-1" />
          <div className="hidden text-right sm:block">
            <p className="text-sm font-medium text-ink-900">{user?.fullName}</p>
            <p className="text-xs text-ink-500">{user?.email}</p>
          </div>
          <div className="flex size-9 items-center justify-center rounded-full bg-brand-100 text-sm font-semibold text-brand-800">
            {user?.fullName?.charAt(0).toUpperCase() ?? 'A'}
          </div>
          <button
            type="button"
            onClick={logout}
            className="flex items-center gap-2 rounded-lg px-3 py-2 text-sm text-ink-600 hover:bg-ink-100"
          >
            <LogOut className="size-4" />
            <span className="hidden sm:inline">{t('auth.logout')}</span>
          </button>
        </header>

        <main className="mx-auto max-w-7xl px-4 py-6 sm:px-6 lg:py-8">
          <Suspense fallback={<PageLoader />}>
            <Outlet />
          </Suspense>
        </main>
      </div>
    </div>
  )
}
