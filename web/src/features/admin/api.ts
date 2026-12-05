import type { QueryClient } from '@tanstack/react-query'
import { apiClient } from '@/services/apiClient'
import type {
  AdminCategory,
  AdminCategoryTree,
  AdminProduct,
  AdminProductListItem,
  AdminProductQuery,
  ContactMessage,
  PagedResult,
  ProductImage,
  SortOrderItem,
  UpsertCategoryRequest,
  UpsertProductRequest,
} from '@/types/api'

export interface ContactMessageQuery {
  isRead?: boolean
  page?: number
  pageSize?: number
}

export const adminKeys = {
  all: ['admin'] as const,
  dashboard: ['admin', 'dashboard'] as const,
  categories: ['admin', 'categories'] as const,
  categoryTree: ['admin', 'categories', 'tree'] as const,
  category: (id: string) => ['admin', 'categories', id] as const,
  products: ['admin', 'products'] as const,
  productList: (query: AdminProductQuery) => ['admin', 'products', 'list', query] as const,
  product: (id: string) => ['admin', 'products', id] as const,
  messages: ['admin', 'messages'] as const,
  messageList: (query: ContactMessageQuery) => ['admin', 'messages', 'list', query] as const,
}

const data = <T>(promise: Promise<{ data: T }>) => promise.then((r) => r.data)

function filesForm(field: string, files: File[]) {
  const form = new FormData()
  files.forEach((file) => form.append(field, file))
  return form
}

type UploadProgress = (percent: number) => void

export const adminApi = {
  categories: {
    tree: () => data(apiClient.get<AdminCategoryTree[]>('/admin/categories')),
    get: (id: string) => data(apiClient.get<AdminCategory>(`/admin/categories/${id}`)),
    create: (request: UpsertCategoryRequest) => data(apiClient.post<AdminCategory>('/admin/categories', request)),
    update: (id: string, request: UpsertCategoryRequest) =>
      data(apiClient.put<AdminCategory>(`/admin/categories/${id}`, request)),
    reorder: (items: SortOrderItem[]) => apiClient.put<void>('/admin/categories/order', items),
    remove: (id: string) => apiClient.delete<void>(`/admin/categories/${id}`),
    uploadImage: (id: string, file: File) =>
      data(apiClient.post<AdminCategory>(`/admin/categories/${id}/image`, filesForm('file', [file]))),
    removeImage: (id: string) => data(apiClient.delete<AdminCategory>(`/admin/categories/${id}/image`)),
  },

  products: {
    list: (query: AdminProductQuery) =>
      data(apiClient.get<PagedResult<AdminProductListItem>>('/admin/products', { params: query })),
    get: (id: string) => data(apiClient.get<AdminProduct>(`/admin/products/${id}`)),
    create: (request: UpsertProductRequest) => data(apiClient.post<AdminProduct>('/admin/products', request)),
    update: (id: string, request: UpsertProductRequest) =>
      data(apiClient.put<AdminProduct>(`/admin/products/${id}`, request)),
    remove: (id: string) => apiClient.delete<void>(`/admin/products/${id}`),
  },

  productImages: {
    upload: (productId: string, files: File[], onProgress?: UploadProgress) =>
      data(
        apiClient.post<ProductImage[]>(`/admin/products/${productId}/images`, filesForm('files', files), {
          onUploadProgress: (e) => e.total && onProgress?.(Math.round((e.loaded / e.total) * 100)),
        }),
      ),
    setMain: (productId: string, imageId: string) =>
      data(apiClient.put<ProductImage[]>(`/admin/products/${productId}/images/${imageId}/main`)),
    reorder: (productId: string, items: SortOrderItem[]) =>
      data(apiClient.put<ProductImage[]>(`/admin/products/${productId}/images/order`, items)),
    remove: (productId: string, imageId: string) =>
      data(apiClient.delete<ProductImage[]>(`/admin/products/${productId}/images/${imageId}`)),
  },

  messages: {
    list: (query: ContactMessageQuery) =>
      data(apiClient.get<PagedResult<ContactMessage>>('/admin/contact-messages', { params: query })),
    markAsRead: (id: string) => apiClient.put<void>(`/admin/contact-messages/${id}/read`),
    remove: (id: string) => apiClient.delete<void>(`/admin/contact-messages/${id}`),
  },
}

/** Catalog changes affect counts on several admin screens (dashboard, category product counts, lists). */
export function invalidateCatalog(queryClient: QueryClient) {
  return Promise.all([
    queryClient.invalidateQueries({ queryKey: adminKeys.categories }),
    queryClient.invalidateQueries({ queryKey: adminKeys.products }),
    queryClient.invalidateQueries({ queryKey: adminKeys.dashboard }),
    // Public pages (added on day 6) cache under 'catalog'.
    queryClient.invalidateQueries({ queryKey: ['catalog'] }),
  ])
}

/** Image upload limits — must match the backend (ImageFiles / Product.MaxImages). */
export const imageRules = {
  maxBytes: 5 * 1024 * 1024,
  maxPerProduct: 10,
  accept: 'image/jpeg,image/png,image/webp',
  types: ['image/jpeg', 'image/png', 'image/webp'],
}
