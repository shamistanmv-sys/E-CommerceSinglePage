import { useEffect, useState } from 'react'
import { QueryClient, QueryClientProvider, useQueryClient } from '@tanstack/react-query'
import i18n from '@/i18n'
import { RouterProvider } from 'react-router'
import { Toaster } from 'sonner'
import { AuthProvider } from '@/features/auth/AuthContext'
import { useSiteSettings } from '@/features/theme/theme'
import { getErrorStatus } from '@/services/apiClient'
import { router } from './router'

function createQueryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 60_000,
        refetchOnWindowFocus: false,
        // Do not retry client errors (404, 401, validation); retry network/server errors once.
        retry: (failureCount, error) => {
          const status = getErrorStatus(error)
          if (status !== undefined && status < 500) return false
          return failureCount < 1
        },
      },
    },
  })
}

/** Applies the site-wide theme colour from /api/settings (public and admin pages alike). */
function ThemeSync() {
  useSiteSettings()
  return null
}

/**
 * API responses (product/category texts, error messages) depend on the language sent in Accept-Language,
 * so the cache is dropped and active queries refetch whenever the language changes.
 */
function LanguageSync() {
  const queryClient = useQueryClient()
  useEffect(() => {
    const onChange = () => void queryClient.resetQueries()
    i18n.on('languageChanged', onChange)
    return () => i18n.off('languageChanged', onChange)
  }, [queryClient])
  return null
}

export default function App() {
  const [queryClient] = useState(createQueryClient)

  return (
    <QueryClientProvider client={queryClient}>
      <ThemeSync />
      <LanguageSync />
      <AuthProvider>
        <RouterProvider router={router} />
        <Toaster position="top-right" richColors closeButton />
      </AuthProvider>
    </QueryClientProvider>
  )
}
