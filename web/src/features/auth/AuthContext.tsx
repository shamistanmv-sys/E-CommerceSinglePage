import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { UNAUTHORIZED_EVENT } from '@/services/apiClient'
import { tokenStorage } from '@/services/tokenStorage'
import type { CurrentUser, LoginRequest } from '@/types/api'
import { ADMIN_ROLE, authApi } from './api'

type AuthStatus = 'loading' | 'authenticated' | 'anonymous'

interface AuthContextValue {
  status: AuthStatus
  user: CurrentUser | null
  isAdmin: boolean
  /** True when the last sign-out happened because the token expired or was rejected. */
  sessionExpired: boolean
  login: (request: LoginRequest) => Promise<CurrentUser>
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [status, setStatus] = useState<AuthStatus>(() => (tokenStorage.get() ? 'loading' : 'anonymous'))
  const [sessionExpired, setSessionExpired] = useState(false)

  const signOut = useCallback(
    (expired: boolean) => {
      tokenStorage.clear()
      setUser(null)
      setStatus('anonymous')
      setSessionExpired(expired)
      queryClient.clear() // never show cached admin data to the next user
    },
    [queryClient],
  )

  // Restore the session from a stored token.
  useEffect(() => {
    if (!tokenStorage.get()) return
    let cancelled = false
    authApi
      .me()
      .then((me) => {
        if (cancelled) return
        setUser(me)
        setStatus('authenticated')
      })
      .catch(() => {
        if (!cancelled) signOut(true)
      })
    return () => {
      cancelled = true
    }
  }, [signOut])

  // The API rejected the token (expired/revoked) during any request.
  useEffect(() => {
    const onUnauthorized = () => signOut(true)
    window.addEventListener(UNAUTHORIZED_EVENT, onUnauthorized)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, onUnauthorized)
  }, [signOut])

  // Sign out exactly when the token expires, even if no request is made.
  useEffect(() => {
    if (status !== 'authenticated') return
    const expiresAt = tokenStorage.getExpiresAt()
    if (!expiresAt) return
    const timeout = window.setTimeout(() => signOut(true), Math.max(0, expiresAt.getTime() - Date.now()))
    return () => window.clearTimeout(timeout)
  }, [status, signOut])

  const login = useCallback(async (request: LoginRequest) => {
    const response = await authApi.login(request)
    tokenStorage.set(response.accessToken, response.expiresAt)
    setUser(response.user)
    setStatus('authenticated')
    setSessionExpired(false)
    return response.user
  }, [])

  const logout = useCallback(() => signOut(false), [signOut])

  const value = useMemo<AuthContextValue>(
    () => ({
      status,
      user,
      isAdmin: !!user?.roles.includes(ADMIN_ROLE),
      sessionExpired,
      login,
      logout,
    }),
    [status, user, sessionExpired, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>')
  return context
}
