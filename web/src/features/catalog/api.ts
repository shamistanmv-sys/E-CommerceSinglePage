import { useQuery } from '@tanstack/react-query'
import { apiClient } from '@/services/apiClient'
import type {
  CategoryDetails,
  CategoryTree,
  CreateContactMessageRequest,
  PagedResult,
  ProductDetails,
  ProductListItem,
  ProductQuery,
} from '@/types/api'

/** Everything public lives under 'catalog' — admin changes invalidate this prefix (see invalidateCatalog). */
export const catalogKeys = {
  all: ['catalog'] as const,
  categoryTree: ['catalog', 'categories'] as const,
  category: (slug: string) => ['catalog', 'categories', slug] as const,
  productList: (query: ProductQuery) => ['catalog', 'products', 'list', query] as const,
  featured: (take: number) => ['catalog', 'products', 'featured', take] as const,
  product: (slug: string) => ['catalog', 'products', slug] as const,
}

const data = <T>(promise: Promise<{ data: T }>) => promise.then((r) => r.data)

export const catalogApi = {
  categoryTree: () => data(apiClient.get<CategoryTree[]>('/categories')),
  category: (slug: string) => data(apiClient.get<CategoryDetails>(`/categories/${encodeURIComponent(slug)}`)),
  products: (query: ProductQuery) => data(apiClient.get<PagedResult<ProductListItem>>('/products', { params: query })),
  featured: (take: number) => data(apiClient.get<ProductListItem[]>('/products/featured', { params: { take } })),
  product: (slug: string) => data(apiClient.get<ProductDetails>(`/products/${encodeURIComponent(slug)}`)),
  sendContactMessage: (request: CreateContactMessageRequest) => apiClient.post<void>('/contact', request),
  /** Fire-and-forget: the API answers 202 immediately; a failed count must never disturb the page. */
  registerView: (productId: string) => apiClient.post(`/products/${productId}/views`).catch(() => undefined),
}

/** Products already counted in this browser tab session: no repeated requests when navigating back and forth. */
const viewedThisSession = new Set<string>()

export function registerProductView(productId: string) {
  if (viewedThisSession.has(productId)) return
  viewedThisSession.add(productId)
  void catalogApi.registerView(productId)
}

/** The category tree is small and changes rarely: shared by the header, footer, home and catalog. */
export function useCategoryTree() {
  return useQuery({
    queryKey: catalogKeys.categoryTree,
    queryFn: catalogApi.categoryTree,
    staleTime: 5 * 60_000,
  })
}

/**
 * Categories to show as "main" entries. The shop usually has a single root ("Xırdavat"),
 * so when a root has children, its children are shown instead of the root itself.
 */
export function mainCategories(tree: CategoryTree[]): CategoryTree[] {
  return tree.flatMap((root) => (root.children.length > 0 ? root.children : [root]))
}
