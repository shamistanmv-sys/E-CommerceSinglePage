import { useState } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router'
import { ChevronDown, Mail, MailOpen, Phone, Reply, Trash2 } from 'lucide-react'
import { toast } from 'sonner'
import { AdminPageHeader } from '@/components/admin/AdminPageHeader'
import { Badge } from '@/components/ui/Badge'
import { Button, buttonClasses } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { Pagination } from '@/components/ui/Pagination'
import { PageLoader } from '@/components/ui/Spinner'
import { EmptyState, ErrorState } from '@/components/ui/States'
import { getErrorMessage } from '@/services/apiClient'
import type { ContactMessage } from '@/types/api'
import { cn } from '@/utils/cn'
import { formatDateTime } from '@/utils/format'
import { adminApi, adminKeys, type ContactMessageQuery } from '../api'

const PAGE_SIZE = 20
const TABS = ['all', 'unread', 'read'] as const
type Tab = (typeof TABS)[number]

export default function MessagesPage() {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()

  const tab: Tab = TABS.includes(params.get('filter') as Tab) ? (params.get('filter') as Tab) : 'all'
  const query: ContactMessageQuery = {
    isRead: tab === 'all' ? undefined : tab === 'read',
    page: Number(params.get('page')) || 1,
    pageSize: PAGE_SIZE,
  }

  const list = useQuery({
    queryKey: adminKeys.messageList(query),
    queryFn: () => adminApi.messages.list(query),
    placeholderData: keepPreviousData,
  })

  const [expandedId, setExpandedId] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<ContactMessage | null>(null)

  const refresh = () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: adminKeys.messages }),
      queryClient.invalidateQueries({ queryKey: adminKeys.dashboard }),
    ])

  const markAsRead = useMutation({
    mutationFn: (id: string) => adminApi.messages.markAsRead(id),
    onSuccess: refresh,
    onError: (e) => toast.error(getErrorMessage(e)),
  })

  const remove = useMutation({
    mutationFn: (id: string) => adminApi.messages.remove(id),
    onSuccess: async () => {
      await refresh()
      toast.success(t('admin.messages.deleted'))
      setToDelete(null)
    },
    onError: (e) => {
      toast.error(getErrorMessage(e))
      setToDelete(null)
    },
  })

  const toggle = (message: ContactMessage) => {
    const opening = expandedId !== message.id
    setExpandedId(opening ? message.id : null)
    if (opening && !message.isRead) markAsRead.mutate(message.id)
  }

  const setTab = (next: Tab) => {
    setExpandedId(null)
    setParams(next === 'all' ? {} : { filter: next }, { replace: true })
  }

  const setPage = (page: number) => {
    setExpandedId(null)
    setParams(
      (prev) => {
        const next = new URLSearchParams(prev)
        if (page > 1) next.set('page', String(page))
        else next.delete('page')
        return next
      },
      { replace: true },
    )
  }

  return (
    <>
      <AdminPageHeader title={t('admin.messages.title')} subtitle={t('admin.messages.subtitle')} />

      <div role="tablist" className="mb-4 inline-flex rounded-lg bg-ink-100 p-1">
        {TABS.map((key) => (
          <button
            key={key}
            type="button"
            role="tab"
            aria-selected={tab === key}
            onClick={() => setTab(key)}
            className={cn(
              'rounded-md px-3 py-1.5 text-sm font-medium transition-colors',
              tab === key ? 'bg-white text-ink-900 shadow-sm' : 'text-ink-600 hover:text-ink-900',
            )}
          >
            {t(`admin.messages.tabs.${key}`)}
          </button>
        ))}
      </div>

      <Card className={cn('overflow-hidden', list.isFetching && list.isPlaceholderData && 'opacity-60')}>
        {list.isPending ? (
          <PageLoader />
        ) : list.error ? (
          <ErrorState error={list.error} onRetry={() => void list.refetch()} />
        ) : list.data.items.length === 0 ? (
          <EmptyState icon={<Mail className="size-6" />} title={t(`admin.messages.empty.${tab}`)} />
        ) : (
          <ul className="divide-y divide-ink-100">
            {list.data.items.map((message) => (
              <MessageItem
                key={message.id}
                message={message}
                expanded={expandedId === message.id}
                onToggle={() => toggle(message)}
                onDelete={() => setToDelete(message)}
              />
            ))}
          </ul>
        )}
      </Card>

      {list.data && (
        <Pagination className="mt-6" page={list.data.page} totalPages={list.data.totalPages} onChange={setPage} />
      )}

      <ConfirmDialog
        open={toDelete !== null}
        title={t('admin.messages.deleteTitle')}
        text={toDelete ? t('admin.messages.deleteText', { name: toDelete.name }) : undefined}
        loading={remove.isPending}
        onConfirm={() => toDelete && remove.mutate(toDelete.id)}
        onClose={() => setToDelete(null)}
      />
    </>
  )
}

function MessageItem({
  message,
  expanded,
  onToggle,
  onDelete,
}: {
  message: ContactMessage
  expanded: boolean
  onToggle: () => void
  onDelete: () => void
}) {
  const { t } = useTranslation()
  const subject = message.subject || t('admin.messages.noSubject')
  const mailto = `mailto:${message.email}?subject=${encodeURIComponent(`Re: ${subject}`)}`

  return (
    <li className={cn(!message.isRead && 'bg-brand-50/40')}>
      <button
        type="button"
        onClick={onToggle}
        aria-expanded={expanded}
        className="flex w-full items-start gap-3 px-5 py-4 text-left hover:bg-ink-50"
      >
        <span className={cn('mt-0.5 shrink-0', message.isRead ? 'text-ink-400' : 'text-brand-600')}>
          {message.isRead ? <MailOpen className="size-5" /> : <Mail className="size-5" />}
        </span>
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
            <span className={cn('text-sm text-ink-900', !message.isRead && 'font-semibold')}>{message.name}</span>
            <span className="text-xs text-ink-500">{message.email}</span>
            {!message.isRead && <Badge tone="brand">{t('admin.messages.new')}</Badge>}
          </div>
          <p className={cn('mt-0.5 truncate text-sm', message.isRead ? 'text-ink-600' : 'font-medium text-ink-800')}>
            {subject}
          </p>
          {!expanded && <p className="mt-0.5 line-clamp-1 text-sm text-ink-500">{message.message}</p>}
        </div>
        <div className="flex shrink-0 items-center gap-2">
          <span className="hidden text-xs text-ink-500 sm:inline">{formatDateTime(message.createdAt)}</span>
          <ChevronDown className={cn('size-4 text-ink-400 transition-transform', expanded && 'rotate-180')} />
        </div>
      </button>

      {expanded && (
        <div className="border-t border-ink-100 bg-white px-5 py-4 sm:pl-13">
          <p className="mb-3 text-xs text-ink-500 sm:hidden">{formatDateTime(message.createdAt)}</p>
          <p className="text-sm leading-relaxed whitespace-pre-wrap text-ink-800">{message.message}</p>
          {message.phone && (
            <p className="mt-3 flex items-center gap-2 text-sm text-ink-600">
              <Phone className="size-4" />
              <a href={`tel:${message.phone}`} className="hover:text-brand-600">
                {message.phone}
              </a>
            </p>
          )}
          <div className="mt-4 flex flex-wrap gap-2">
            <a href={mailto} className={buttonClasses('secondary', 'sm')}>
              <Reply className="size-4" />
              {t('admin.messages.reply')}
            </a>
            <Button
              variant="ghost"
              size="sm"
              icon={<Trash2 className="size-4" />}
              className="text-red-600 hover:bg-red-50"
              onClick={onDelete}
            >
              {t('common.delete')}
            </Button>
          </div>
        </div>
      )}
    </li>
  )
}
