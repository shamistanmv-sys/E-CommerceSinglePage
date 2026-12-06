import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The API runs on https://localhost:7100 (see docs/DEVELOPMENT.md).
// In development, /api and /uploads are proxied so the browser sees a single origin (no CORS issues).
const apiTarget = process.env.VITE_API_PROXY_TARGET ?? 'https://localhost:7100'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  build: {
    rollupOptions: {
      output: {
        // Libraries change far less often than app code: separate chunks stay cached between deploys.
        manualChunks(id) {
          if (!id.includes('node_modules')) return undefined
          if (/[\\/]node_modules[\\/](react|react-dom|scheduler|react-router)[\\/]/.test(id)) return 'vendor-react'
          if (/[\\/]node_modules[\\/](zod|react-hook-form|@hookform)[\\/]/.test(id)) return 'vendor-forms'
          if (/[\\/]node_modules[\\/](@tanstack|axios|i18next|react-i18next|sonner)[\\/]/.test(id)) return 'vendor-data'
          return undefined
        },
      },
    },
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      // xfwd: pass the visitor IP in X-Forwarded-For (used by the view counter and rate limits).
      '/api': { target: apiTarget, changeOrigin: true, secure: false, xfwd: true },
      '/uploads': { target: apiTarget, changeOrigin: true, secure: false },
    },
  },
})
