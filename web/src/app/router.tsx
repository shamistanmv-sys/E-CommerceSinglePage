import { lazy, Suspense, type ReactNode } from 'react'
import { createBrowserRouter } from 'react-router'
import { PageLoader } from '@/components/ui/Spinner'
import { RequireAdmin } from '@/features/auth/ProtectedRoute'
import PublicLayout from '@/layouts/PublicLayout'
import HomePage from '@/pages/HomePage'
import NotFoundPage from '@/pages/NotFoundPage'

// The home page is in the main bundle (first paint); other public pages load on demand.
const CatalogPage = lazy(() => import('@/pages/CatalogPage'))
const ProductDetailsPage = lazy(() => import('@/pages/ProductDetailsPage'))
const AboutPage = lazy(() => import('@/pages/AboutPage'))
const ContactPage = lazy(() => import('@/pages/ContactPage'))

// Admin code is split into separate chunks: public visitors never download it.
const AdminLayout = lazy(() => import('@/layouts/AdminLayout'))
const LoginPage = lazy(() => import('@/features/auth/LoginPage'))
const DashboardPage = lazy(() => import('@/features/admin/dashboard/DashboardPage'))
const CategoriesPage = lazy(() => import('@/features/admin/categories/CategoriesPage'))
const ProductsPage = lazy(() => import('@/features/admin/products/ProductsPage'))
const ProductFormPage = lazy(() => import('@/features/admin/products/ProductFormPage'))
const MessagesPage = lazy(() => import('@/features/admin/messages/MessagesPage'))
const AccountPage = lazy(() => import('@/features/admin/account/AccountPage'))
const AppearancePage = lazy(() => import('@/features/admin/appearance/AppearancePage'))

const withSuspense = (node: ReactNode) => <Suspense fallback={<PageLoader />}>{node}</Suspense>

export const router = createBrowserRouter([
  {
    element: <PublicLayout />,
    children: [
      { index: true, element: <HomePage /> },
      { path: 'products', element: <CatalogPage /> },
      { path: 'products/:slug', element: <ProductDetailsPage /> },
      { path: 'categories/:slug', element: <CatalogPage /> },
      { path: 'about', element: <AboutPage /> },
      { path: 'contact', element: <ContactPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
  { path: '/admin/login', element: withSuspense(<LoginPage />) },
  {
    path: '/admin',
    element: withSuspense(
      <RequireAdmin>
        <AdminLayout />
      </RequireAdmin>,
    ),
    children: [
      { index: true, element: <DashboardPage /> },
      { path: 'categories', element: <CategoriesPage /> },
      { path: 'products', element: <ProductsPage /> },
      { path: 'products/new', element: <ProductFormPage /> },
      { path: 'products/:id', element: <ProductFormPage /> },
      { path: 'messages', element: <MessagesPage /> },
      { path: 'appearance', element: <AppearancePage /> },
      { path: 'account', element: <AccountPage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
