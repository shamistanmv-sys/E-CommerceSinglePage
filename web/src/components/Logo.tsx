import { Wrench } from 'lucide-react'
import { site } from '@/config/site'
import { cn } from '@/utils/cn'

export function Logo({ className, inverted }: { className?: string; inverted?: boolean }) {
  return (
    <span className={cn('inline-flex items-center gap-2 font-bold tracking-tight', className)}>
      <span className="flex size-8 items-center justify-center rounded-lg bg-brand-500 text-white">
        <Wrench className="size-4.5" strokeWidth={2.5} />
      </span>
      <span className={cn('text-lg', inverted ? 'text-white' : 'text-ink-900')}>{site.name}</span>
    </span>
  )
}
