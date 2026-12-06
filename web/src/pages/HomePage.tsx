import type { ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ArrowRight, BadgeCheck, FolderTree, Headset, Phone, Tag, Wrench } from 'lucide-react'
import { ProductCard, ProductCardSkeleton, ProductGrid } from '@/components/catalog/ProductCard'
import { buttonClasses } from '@/components/ui/Button'
import { site } from '@/config/site'
import { catalogApi, catalogKeys, mainCategories, useCategoryTree } from '@/features/catalog/api'
import type { CategoryTree, ProductListItem } from '@/types/api'

const FEATURED_TAKE = 8
const SALE_QUERY = { onSale: true, pageSize: 4, sort: 'newest' as const }

export default function HomePage() {
  const { t } = useTranslation()
  const tree = useCategoryTree()
  const featured = useQuery({ queryKey: catalogKeys.featured(FEATURED_TAKE), queryFn: () => catalogApi.featured(FEATURED_TAKE) })
  const sale = useQuery({ queryKey: catalogKeys.productList(SALE_QUERY), queryFn: () => catalogApi.products(SALE_QUERY) })

  const categories = tree.data ? mainCategories(tree.data) : []

  return (
    <>
      <title>{`${site.name} — ${t('site.tagline')}`}</title>
      <meta name="description" content={t('home.metaDescription')} />

      {/* Root counts include subcategories, so their sum is the number of active products. */}
      <Hero productCount={tree.data?.reduce((sum, root) => sum + root.productCount, 0) ?? 0} />

      <Section
        title={t('home.categoriesTitle')}
        action={<SectionLink to="/products">{t('catalog.viewAllProducts')}</SectionLink>}
      >
        {tree.isPending ? (
          <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
            {Array.from({ length: 4 }, (_, i) => (
              <div key={i} className="aspect-[4/3] animate-pulse rounded-xl bg-ink-100" />
            ))}
          </div>
        ) : categories.length > 0 ? (
          <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4">
            {categories.map((category) => (
              <CategoryCard key={category.id} category={category} />
            ))}
          </div>
        ) : null}
      </Section>

      <ProductsSection
        title={t('home.featuredTitle')}
        products={featured.data}
        loading={featured.isPending}
        skeletons={FEATURED_TAKE}
        action={<SectionLink to="/products">{t('catalog.viewAllProducts')}</SectionLink>}
      />

      <Benefits />

      <ProductsSection
        title={t('home.saleTitle')}
        products={sale.data?.items}
        loading={sale.isPending}
        skeletons={4}
        action={<SectionLink to="/products?onSale=true">{t('home.allDeals')}</SectionLink>}
      />

      <ContactBanner />
    </>
  )
}

function Hero({ productCount }: { productCount: number }) {
  const { t } = useTranslation()
  return (
    <section className="relative overflow-hidden bg-ink-900">
      {/* Decorative blueprint grid */}
      <div
        aria-hidden
        className="absolute inset-0 opacity-[0.07]"
        style={{
          backgroundImage:
            'linear-gradient(to right, white 1px, transparent 1px), linear-gradient(to bottom, white 1px, transparent 1px)',
          backgroundSize: '48px 48px',
        }}
      />
      <div aria-hidden className="absolute -top-24 -right-24 size-96 rounded-full bg-brand-500/20 blur-3xl" />
      <div className="relative mx-auto grid max-w-7xl items-center gap-10 px-4 py-16 sm:px-6 sm:py-24 lg:grid-cols-5">
        <div className="lg:col-span-3">
          <p className="inline-flex items-center gap-2 rounded-full bg-white/10 px-3 py-1 text-xs font-medium text-brand-300">
            <Wrench className="size-3.5" />
            {t('home.heroBadge')}
          </p>
          <h1 className="mt-5 text-4xl leading-tight font-bold tracking-tight text-white sm:text-5xl">{t('site.tagline')}</h1>
          <p className="mt-5 max-w-xl text-lg leading-relaxed text-ink-300">{t('home.heroText')}</p>
          <div className="mt-8 flex flex-wrap gap-3">
            <Link to="/products" className={buttonClasses('primary', 'lg')}>
              {t('home.heroCta')}
              <ArrowRight className="size-5" />
            </Link>
            <Link to="/contact" className={buttonClasses('secondary', 'lg', 'bg-white/5 text-white ring-white/20 hover:bg-white/10')}>
              {t('home.heroContact')}
            </Link>
          </div>
        </div>
        <div className="hidden lg:col-span-2 lg:block">
          <div className="grid grid-cols-2 gap-4">
            {[
              { value: '100%', label: t('home.statOriginal') },
              { value: '6', label: t('home.statDays') },
              { value: '09–19', label: t('home.statHours') },
              { value: productCount > 0 ? String(productCount) : '—', label: t('home.statProducts') },
            ].map((stat) => (
              <div key={stat.label} className="rounded-xl border border-white/10 bg-white/5 p-5">
                <p className="text-3xl font-bold text-white">{stat.value}</p>
                <p className="mt-1 text-sm text-ink-400">{stat.label}</p>
              </div>
            ))}
          </div>
        </div>
      </div>
      <div aria-hidden className="h-1.5 bg-[repeating-linear-gradient(-45deg,var(--color-brand-500)_0_14px,var(--color-ink-900)_14px_28px)]" />
    </section>
  )
}

function Section({ title, action, children }: { title: string; action?: ReactNode; children: ReactNode }) {
  return (
    <section className="mx-auto max-w-7xl px-4 pt-14 sm:px-6 sm:pt-20">
      <div className="mb-6 flex items-end justify-between gap-4">
        <div>
          <div className="mb-2 h-1 w-10 rounded-full bg-brand-500" />
          <h2 className="text-2xl font-bold tracking-tight text-ink-900 sm:text-3xl">{title}</h2>
        </div>
        {action}
      </div>
      {children}
    </section>
  )
}

function SectionLink({ to, children }: { to: string; children: ReactNode }) {
  return (
    <Link to={to} className="flex shrink-0 items-center gap-1 text-sm font-semibold text-brand-600 hover:text-brand-700">
      {children}
      <ArrowRight className="size-4" />
    </Link>
  )
}

function ProductsSection({
  title,
  products,
  loading,
  skeletons,
  action,
}: {
  title: string
  products?: ProductListItem[]
  loading: boolean
  skeletons: number
  action?: ReactNode
}) {
  // An empty block looks broken: hide the section when there is nothing to show (or the request failed).
  if (!loading && (!products || products.length === 0)) return null
  return (
    <Section title={title} action={action}>
      <ProductGrid>
        {loading
          ? Array.from({ length: skeletons }, (_, i) => <ProductCardSkeleton key={i} />)
          : products!.map((product) => <ProductCard key={product.id} product={product} />)}
      </ProductGrid>
    </Section>
  )
}

function CategoryCard({ category }: { category: CategoryTree }) {
  const { t } = useTranslation()
  return (
    <Link
      to={`/categories/${category.slug}`}
      className="group relative flex aspect-[4/3] flex-col justify-end overflow-hidden rounded-xl bg-ink-800 p-4 sm:p-5"
    >
      {category.imageUrl ? (
        <img
          src={category.imageUrl}
          alt=""
          loading="lazy"
          className="absolute inset-0 size-full object-cover transition-transform duration-300 group-hover:scale-105"
        />
      ) : (
        <FolderTree aria-hidden className="absolute top-4 right-4 size-16 text-white/10 sm:size-20" />
      )}
      <div aria-hidden className="absolute inset-0 bg-gradient-to-t from-ink-950/85 via-ink-950/30 to-transparent" />
      <div className="relative">
        <h3 className="font-semibold text-white sm:text-lg">{category.name}</h3>
        <p className="mt-0.5 flex items-center gap-1 text-xs text-ink-300 sm:text-sm">
          {t('catalog.productCount', { count: category.productCount })}
          <ArrowRight className="size-3.5 transition-transform group-hover:translate-x-0.5" />
        </p>
      </div>
      <div aria-hidden className="absolute inset-x-0 bottom-0 h-1 origin-left scale-x-0 bg-brand-500 transition-transform group-hover:scale-x-100" />
    </Link>
  )
}

function Benefits() {
  const { t } = useTranslation()
  const items = [
    { icon: <BadgeCheck className="size-6" />, title: t('home.benefits.originalTitle'), text: t('home.benefits.originalText') },
    { icon: <Headset className="size-6" />, title: t('home.benefits.adviceTitle'), text: t('home.benefits.adviceText') },
    { icon: <Tag className="size-6" />, title: t('home.benefits.pricesTitle'), text: t('home.benefits.pricesText') },
  ]
  return (
    <section className="mx-auto max-w-7xl px-4 pt-14 sm:px-6 sm:pt-20">
      <div className="grid gap-4 rounded-2xl bg-ink-50 p-6 sm:p-8 md:grid-cols-3">
        {items.map((item) => (
          <div key={item.title} className="flex gap-4">
            <span className="flex size-12 shrink-0 items-center justify-center rounded-xl bg-white text-brand-600 shadow-xs">
              {item.icon}
            </span>
            <div>
              <h3 className="font-semibold text-ink-900">{item.title}</h3>
              <p className="mt-1 text-sm leading-relaxed text-ink-500">{item.text}</p>
            </div>
          </div>
        ))}
      </div>
    </section>
  )
}

function ContactBanner() {
  const { t } = useTranslation()
  return (
    <section className="mx-auto max-w-7xl px-4 pt-14 sm:px-6 sm:pt-20">
      <div className="flex flex-col items-start justify-between gap-6 rounded-2xl bg-brand-500 p-8 sm:flex-row sm:items-center sm:p-10">
        <div>
          <h2 className="text-2xl font-bold text-white">{t('home.ctaTitle')}</h2>
          <p className="mt-2 max-w-xl text-brand-50">{t('home.ctaText')}</p>
        </div>
        <div className="flex flex-wrap gap-3">
          <a href={`tel:${site.contact.phone.replace(/\s/g, '')}`} className={buttonClasses('dark', 'lg')}>
            <Phone className="size-5" />
            {site.contact.phone}
          </a>
          <Link to="/contact" className={buttonClasses('secondary', 'lg', 'ring-0')}>
            {t('home.ctaWrite')}
          </Link>
        </div>
      </div>
    </section>
  )
}
