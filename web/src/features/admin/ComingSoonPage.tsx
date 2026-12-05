import { Construction } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { Card } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/States'

/** Placeholder for admin sections built on day 5 (categories, products, messages, account). */
export default function ComingSoonPage({ titleKey }: { titleKey: string }) {
  const { t } = useTranslation()
  return (
    <>
      <AdminPageHeader title={t(titleKey)} />
      <Card>
        <EmptyState icon={<Construction className="size-6" />} title={t('admin.comingSoon')} />
      </Card>
    </>
  )
}
