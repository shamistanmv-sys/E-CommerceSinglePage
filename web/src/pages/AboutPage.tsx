import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { BadgeCheck, Hammer, Headset, Truck } from 'lucide-react'
import { Breadcrumbs } from '@/components/catalog/Breadcrumbs'
import { buttonClasses } from '@/components/ui/Button'
import { site } from '@/config/site'

export default function AboutPage() {
  const { t } = useTranslation()
  const values = [
    { icon: <BadgeCheck className="size-6" />, title: t('about.values.qualityTitle'), text: t('about.values.qualityText') },
    { icon: <Headset className="size-6" />, title: t('about.values.adviceTitle'), text: t('about.values.adviceText') },
    { icon: <Hammer className="size-6" />, title: t('about.values.rangeTitle'), text: t('about.values.rangeText') },
    { icon: <Truck className="size-6" />, title: t('about.values.supplyTitle'), text: t('about.values.supplyText') },
  ]

  return (
    <div className="mx-auto max-w-7xl px-4 py-6 sm:px-6 sm:py-8">
      <title>{`${t('nav.about')} | ${site.name}`}</title>
      <meta name="description" content={t('about.metaDescription', { name: site.name })} />

      <Breadcrumbs items={[{ label: t('nav.about') }]} />

      <div className="mt-6 grid gap-10 lg:grid-cols-5">
        <div className="lg:col-span-3">
          <div className="mb-3 h-1 w-10 rounded-full bg-brand-500" />
          <h1 className="text-3xl font-bold tracking-tight text-ink-900 sm:text-4xl">
            {t('about.title', { name: site.name })}
          </h1>
          <div className="mt-6 space-y-4 text-lg leading-relaxed text-ink-600">
            <p>{t('about.paragraph1', { name: site.name })}</p>
            <p>{t('about.paragraph2')}</p>
            <p>{t('about.paragraph3')}</p>
          </div>
          <div className="mt-8 flex flex-wrap gap-3">
            <Link to="/products" className={buttonClasses('primary', 'lg')}>
              {t('home.heroCta')}
            </Link>
            <Link to="/contact" className={buttonClasses('secondary', 'lg')}>
              {t('nav.contact')}
            </Link>
          </div>
        </div>
        <div className="rounded-2xl bg-ink-900 p-8 text-white lg:col-span-2">
          <p className="text-sm font-medium tracking-wide text-brand-400 uppercase">{t('about.contactTitle')}</p>
          <dl className="mt-6 space-y-5">
            {[
              [t('contact.phone'), site.contact.phone],
              [t('contact.email'), site.contact.email],
              [t('contact.address'), site.contact.address],
              [t('contact.hours'), site.contact.workingHours],
            ].map(([label, value]) => (
              <div key={label}>
                <dt className="text-sm text-ink-400">{label}</dt>
                <dd className="mt-0.5 font-medium">{value}</dd>
              </div>
            ))}
          </dl>
        </div>
      </div>

      <div className="mt-14 grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
        {values.map((value) => (
          <div key={value.title} className="rounded-xl border border-ink-100 p-6">
            <span className="flex size-12 items-center justify-center rounded-xl bg-brand-50 text-brand-600">{value.icon}</span>
            <h2 className="mt-4 font-semibold text-ink-900">{value.title}</h2>
            <p className="mt-1 text-sm leading-relaxed text-ink-500">{value.text}</p>
          </div>
        ))}
      </div>
    </div>
  )
}
