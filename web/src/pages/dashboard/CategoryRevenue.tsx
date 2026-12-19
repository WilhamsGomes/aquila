import { Card, CardHeader } from '@/components/ui/card'
import { EmptyState, ErrorState, Skeleton } from '@/components/ui/feedback'
import { formatCurrency, formatInteger, formatPercent } from '@/lib/format'
import { cn } from '@/lib/utils'
import type { CategoryRevenue as CategoryRevenueRow } from '@/types/api'

export function CategoryRevenue({
  data,
  isLoading,
  error,
  onRetry,
  selectedCategoryId,
  onSelect,
}: {
  data?: CategoryRevenueRow[]
  isLoading: boolean
  error: unknown
  onRetry: () => void
  selectedCategoryId?: number
  onSelect: (categoryId: number | undefined) => void
}) {
  const sorted = [...(data ?? [])].sort((a, b) => b.revenue - a.revenue)
  const max = Math.max(...sorted.map((row) => row.revenue), 1)

  return (
    <Card className="min-w-0">
      <CardHeader title="Faturamento por categoria" description="Clique numa categoria para filtrar o painel" />
      {error && !data ? (
        <ErrorState error={error} onRetry={onRetry} />
      ) : isLoading || !data ? (
        <div className="space-y-3 p-5">
          {Array.from({ length: 5 }, (_, i) => (
            <Skeleton key={i} className="h-8" />
          ))}
        </div>
      ) : sorted.length === 0 ? (
        <EmptyState>Nenhuma venda neste período.</EmptyState>
      ) : (
        <ul className="space-y-0.5 px-3 pb-4 pt-3">
          {sorted.map((row) => {
            const selected = selectedCategoryId === row.categoryId
            return (
              <li key={row.categoryId}>
                <button
                  type="button"
                  aria-pressed={selected}
                  onClick={() => onSelect(selected ? undefined : row.categoryId)}
                  className={cn(
                    'w-full rounded-lg px-2 py-2 text-left transition-colors',
                    selected ? 'bg-brand-soft' : 'hover:bg-surface-muted',
                  )}
                >
                  <div className="flex items-baseline justify-between gap-3 text-sm">
                    <span className="truncate font-medium">{row.categoryName}</span>
                    <span className="num shrink-0">
                      <span className="font-medium">{formatCurrency(row.revenue)}</span>
                      <span className="ml-2 inline-block w-12 text-right text-xs text-ink-faint">
                        {formatPercent(row.revenueShare)}
                      </span>
                    </span>
                  </div>
                  <div className="mt-1.5 flex items-center gap-2">
                    <div className="h-2 flex-1 overflow-hidden rounded-full bg-surface-muted" aria-hidden>
                      <div
                        className="h-full rounded-full bg-brand"
                        style={{ width: `${(row.revenue / max) * 100}%` }}
                      />
                    </div>
                    <span className="num w-20 shrink-0 text-right text-[11px] text-ink-faint">
                      {formatInteger(row.units)} unid.
                    </span>
                  </div>
                </button>
              </li>
            )
          })}
        </ul>
      )}
    </Card>
  )
}
