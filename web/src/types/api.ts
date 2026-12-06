// DTOs returned by the backend API (see docs/API.md and Swagger).

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  /** True when the server stopped counting at a limit: the real total is greater (show "1000+"). */
  isTotalCapped: boolean
}

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  traceId?: string
  errors?: Record<string, string[]>
}

// ---------- Auth ----------

export interface CurrentUser {
  id: string
  email: string
  fullName: string
  roles: string[]
}

export interface AuthResponse {
  accessToken: string
  expiresAt: string
  user: CurrentUser
}

export interface LoginRequest {
  email: string
  password: string
}

export interface ChangePasswordRequest {
  currentPassword: string
  newPassword: string
}

// ---------- Catalog (public) ----------

export interface Breadcrumb {
  name: string
  slug: string
}

export interface CategoryRef {
  id: string
  name: string
  slug: string
}

export interface CategorySummary {
  id: string
  name: string
  slug: string
  imageUrl: string | null
  productCount: number
}

export interface CategoryTree {
  id: string
  name: string
  slug: string
  description: string | null
  imageUrl: string | null
  productCount: number
  children: CategoryTree[]
}

export interface CategoryDetails {
  id: string
  name: string
  slug: string
  description: string | null
  imageUrl: string | null
  productCount: number
  breadcrumbs: Breadcrumb[]
  children: CategorySummary[]
}

export interface ProductImage {
  id: string
  url: string
  altText: string | null
  isMain: boolean
  sortOrder: number
}

export interface ProductListItem {
  id: string
  name: string
  slug: string
  sku: string
  shortDescription: string | null
  price: number
  discountPrice: number | null
  currency: string
  inStock: boolean
  isFeatured: boolean
  mainImageUrl: string | null
  category: CategoryRef
  /** Unique visitors (by IP); refreshed in the background every few seconds. */
  viewCount: number
}

export interface ProductDetails {
  id: string
  name: string
  slug: string
  sku: string
  shortDescription: string | null
  description: string | null
  price: number
  discountPrice: number | null
  currency: string
  stockQuantity: number
  inStock: boolean
  isFeatured: boolean
  images: ProductImage[]
  category: CategoryRef
  breadcrumbs: Breadcrumb[]
  viewCount: number
}

export type ProductSort = 'newest' | 'price_asc' | 'price_desc' | 'name_asc' | 'name_desc'

export interface ProductQuery {
  category?: string
  q?: string
  minPrice?: number
  maxPrice?: number
  inStock?: boolean
  onSale?: boolean
  sort?: ProductSort
  page?: number
  pageSize?: number
}

export interface CreateContactMessageRequest {
  name: string
  email: string
  phone?: string
  subject?: string
  message: string
}

// ---------- Admin ----------

export interface AdminCategoryTree {
  id: string
  parentId: string | null
  name: string
  slug: string
  imageUrl: string | null
  sortOrder: number
  isActive: boolean
  productCount: number
  children: AdminCategoryTree[]
}

export interface AdminCategory {
  id: string
  parentId: string | null
  name: string
  slug: string
  description: string | null
  imageUrl: string | null
  sortOrder: number
  isActive: boolean
  productCount: number
  childCount: number
  createdAt: string
  updatedAt: string
  /** Texts in non-default languages (the default language is in name/description). */
  translations: CategoryTranslation[]
}

export interface CategoryTranslation {
  language: string
  name: string
  description: string | null
}

export interface UpsertCategoryRequest {
  name: string
  slug?: string | null
  description?: string | null
  parentId?: string | null
  sortOrder?: number | null
  isActive: boolean
  /** Omit to keep the current translations; a list replaces them. */
  translations?: CategoryTranslation[]
}

export interface SortOrderItem {
  id: string
  sortOrder: number
}

export interface AdminProductListItem {
  id: string
  name: string
  slug: string
  sku: string
  price: number
  discountPrice: number | null
  stockQuantity: number
  isActive: boolean
  isFeatured: boolean
  mainImageUrl: string | null
  category: CategoryRef
  updatedAt: string
  viewCount: number
}

export interface AdminProduct {
  id: string
  name: string
  slug: string
  sku: string
  categoryId: string
  shortDescription: string | null
  description: string | null
  price: number
  discountPrice: number | null
  stockQuantity: number
  isActive: boolean
  isFeatured: boolean
  images: ProductImage[]
  createdAt: string
  updatedAt: string
  /** Texts in non-default languages (the default language is in name/descriptions). */
  translations: ProductTranslation[]
}

export interface ProductTranslation {
  language: string
  name: string
  shortDescription: string | null
  description: string | null
}

export interface UpsertProductRequest {
  name: string
  slug?: string | null
  sku: string
  categoryId: string
  shortDescription?: string | null
  description?: string | null
  price: number
  discountPrice?: number | null
  stockQuantity: number
  isActive: boolean
  isFeatured: boolean
  /** Omit to keep the current translations; a list replaces them. */
  translations?: ProductTranslation[]
}

export interface AdminProductQuery {
  q?: string
  categoryId?: string
  isActive?: boolean
  isFeatured?: boolean
  lowStock?: boolean
  sort?: ProductSort
  page?: number
  pageSize?: number
}

export interface RecentProduct {
  id: string
  name: string
  sku: string
  price: number
  isActive: boolean
  mainImageUrl: string | null
  createdAt: string
}

export interface Dashboard {
  totalProducts: number
  activeProducts: number
  featuredProducts: number
  outOfStockProducts: number
  lowStockProducts: number
  lowStockThreshold: number
  totalCategories: number
  activeCategories: number
  unreadMessages: number
  recentProducts: RecentProduct[]
}

export interface ContactMessage {
  id: string
  name: string
  email: string
  phone: string | null
  subject: string | null
  message: string
  isRead: boolean
  createdAt: string
}
