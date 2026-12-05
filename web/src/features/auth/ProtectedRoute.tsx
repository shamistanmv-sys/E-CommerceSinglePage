import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router'
import { PageLoader } from '@/components/ui/Spinner'
import { useAuth } from './AuthContext'

/**
 * UX-only guard for admin pages. Real protection is on the server (every /api/admin endpoint requires the Admin role).
 */
export function RequireAdmin({ children }: { children: ReactNode }) {
  const { status, isAdmin } = useAuth()
  const location = useLocation()

  if (status === 'loading') return <PageLoader />

  if (status === 'anonymous' || !isAdmin) {
    return <Navigate to="/admin/login" replace state={{ from: location.pathname + location.search }} />
  }

  return children
}
