import { useEffect } from 'react'
import { useQuery } from '@tanstack/react-query'
import { apiClient } from '@/services/apiClient'

export interface SiteSettings {
  brandColor: string
}

export const DEFAULT_BRAND_COLOR = '#F26B1D'
/** Also read by the inline script in index.html (applies the colour before React renders — no flash). */
const STORAGE_KEY = 'theme.brandColor'
const HEX = /^#[0-9a-f]{6}$/i

export const settingsKeys = { all: ['settings'] as const }

export const settingsApi = {
  get: () => apiClient.get<SiteSettings>('/settings').then((r) => r.data),
  update: (settings: SiteSettings) => apiClient.put<SiteSettings>('/admin/settings', settings).then((r) => r.data),
}

/** Sets the CSS variable every brand-* colour is derived from (see index.css). */
export function applyBrandColor(color: string, persist = true) {
  if (!HEX.test(color)) return
  document.documentElement.style.setProperty('--brand', color)
  updateFavicon(color)
  if (persist) {
    try {
      localStorage.setItem(STORAGE_KEY, color)
    } catch {
      // storage unavailable (private mode) — the colour still applies for this visit
    }
  }
}

/** Same icon as public/favicon.svg, recoloured. */
function updateFavicon(color: string) {
  const link = document.querySelector<HTMLLinkElement>('link[rel="icon"]')
  if (!link) return
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32"><rect width="32" height="32" rx="7" fill="${color}"/>` +
    '<path d="M19.6 8.4a5 5 0 0 0-6.3 6.3l-5.1 5.1a1.8 1.8 0 0 0 2.5 2.5l5.1-5.1a5 5 0 0 0 6.3-6.3l-2.9 2.9-2.2-.3-.3-2.2z" fill="#fff"/></svg>'
  link.href = `data:image/svg+xml,${encodeURIComponent(svg)}`
}

/** Loads the site settings and keeps the page colour in sync with them. */
export function useSiteSettings() {
  const query = useQuery({ queryKey: settingsKeys.all, queryFn: settingsApi.get, staleTime: 5 * 60_000 })
  const color = query.data?.brandColor
  useEffect(() => {
    if (color) applyBrandColor(color)
  }, [color])
  return query
}

/** Relative luminance contrast of white text on the colour (WCAG). Below 3 white button text is hard to read. */
export function contrastWithWhite(hex: string): number {
  if (!HEX.test(hex)) return 21
  const channel = (i: number) => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
  }
  const luminance = 0.2126 * channel(1) + 0.7152 * channel(3) + 0.0722 * channel(5)
  return 1.05 / (luminance + 0.05)
}

export const BRAND_PRESETS: { name: string; color: string }[] = [
  { name: 'orange', color: '#F26B1D' },
  { name: 'red', color: '#DC2626' },
  { name: 'blue', color: '#2563EB' },
  { name: 'teal', color: '#0D9488' },
  { name: 'green', color: '#16A34A' },
  { name: 'violet', color: '#7C3AED' },
  { name: 'amber', color: '#D97706' },
  { name: 'graphite', color: '#475569' },
]
