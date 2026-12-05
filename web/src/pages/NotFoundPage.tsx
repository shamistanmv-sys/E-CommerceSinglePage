import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { buttonClasses } from '@/components/ui/Button'
import { site } from '@/config/site'

export default function NotFoundPage() {
  const { t } = useTranslation()
  return (
    <div className="mx-auto flex max-w-lg flex-col items-center px-4 py-24 text-center">
      <title>{`${t('notFound.title')} | ${site.name}`}</title>
      <meta name="robots" content="noindex" />
      <p className="text-7xl font-bold text-brand-500">404</p>
      <h1 className="mt-4 text-2xl font-semibold text-ink-900">{t('notFound.title')}</h1>
      <p className="mt-2 text-ink-500">{t('notFound.text')}</p>
      <Link to="/" className={buttonClasses('dark', 'md', 'mt-8')}>
        {t('notFound.home')}
      </Link>
    </div>
  )
}
