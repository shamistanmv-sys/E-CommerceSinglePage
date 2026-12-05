import type { HTMLAttributes, ReactNode } from 'react'
import { cn } from '@/utils/cn'

export function Card({ className, ...rest }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn('rounded-xl border border-ink-100 bg-white shadow-xs', className)} {...rest} />
}

export function CardHeader({ title, action, className }: { title: string; action?: ReactNode; className?: string }) {
  return (
    <div className={cn('flex items-center justify-between gap-4 border-b border-ink-100 px-5 py-4', className)}>
      <h2 className="text-base font-semibold text-ink-900">{title}</h2>
      {action}
    </div>
  )
}
