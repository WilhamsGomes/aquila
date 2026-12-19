import { ArrowDownRight, ArrowUpRight, Minus } from 'lucide-react'
import { formatGrowth } from '@/lib/format'
import { cn } from '@/lib/utils'

export function GrowthBadge({
  value,
  inverted = false,
  className,
}: {
  value: number | null
  inverted?: boolean
  className?: string
}) {
  if (value === null) {
    return (
      <span
        title="Sem vendas no período anterior para comparar"
        className={cn(
          'inline-flex items-center rounded-full bg-surface-muted px-2 py-0.5 text-xs font-medium text-ink-faint',
          className,
        )}
      >
        N/A
      </span>
    )
  }

  const Icon = value > 0 ? ArrowUpRight : value < 0 ? ArrowDownRight : Minus
  const tone = inverted
    ? 'bg-white/15 text-white'
    : value > 0
      ? 'bg-positive-soft text-positive'
      : value < 0
        ? 'bg-negative-soft text-negative'
        : 'bg-surface-muted text-ink-soft'

  return (
    <span
      className={cn(
        'num inline-flex items-center gap-0.5 rounded-full px-2 py-0.5 text-xs font-semibold',
        tone,
        className,
      )}
    >
      <Icon className="size-3.5" aria-hidden />
      {formatGrowth(value)}
    </span>
  )
}
