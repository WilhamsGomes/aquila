import { ArrowDown, ArrowUp, Minus } from 'lucide-react'
import { Card, CardHeader } from '@/components/ui/card'
import { EmptyState, ErrorState, Skeleton } from '@/components/ui/feedback'
import { formatCurrency, formatInteger, formatPercent } from '@/lib/format'
import type { TopProduct } from '@/types/api'

function Movement({ product }: { product: TopProduct }) {
  if (product.previousPosition === null) {
    return <span className="rounded bg-brand-soft px-1 text-[10px] font-semibold uppercase text-brand-ink">novo</span>
  }
  const delta = product.previousPosition - product.position
  if (delta === 0) {
    return (
      <span className="text-ink-faint" title="Mesma posição do período anterior">
        <Minus className="size-3.5" aria-label="Mesma posição" />
      </span>
    )
  }
  const Icon = delta > 0 ? ArrowUp : ArrowDown
  return (
    <span
      className={`num flex items-center text-[11px] font-semibold ${delta > 0 ? 'text-positive' : 'text-negative'}`}
      title={`Era ${product.previousPosition}º no período anterior`}
    >
      <Icon className="size-3" aria-hidden />
      {Math.abs(delta)}
      <span className="sr-only">{delta > 0 ? ' posições acima' : ' posições abaixo'}</span>
    </span>
  )
}

export function TopProducts({
  data,
  isLoading,
  error,
  onRetry,
}: {
  data?: TopProduct[]
  isLoading: boolean
  error: unknown
  onRetry: () => void
}) {
  const maxShare = Math.max(...(data?.map((p) => p.unitShare) ?? [0]), 1)

  return (
    <Card className="min-w-0">
      <CardHeader title="Produtos mais vendidos" description="Por unidades · posição comparada ao período anterior" />
      {error && !data ? (
        <ErrorState error={error} onRetry={onRetry} />
      ) : isLoading || !data ? (
        <div className="space-y-2 p-5">
          {Array.from({ length: 6 }, (_, i) => (
            <Skeleton key={i} className="h-9" />
          ))}
        </div>
      ) : data.length === 0 ? (
        <EmptyState>Nenhum produto vendido neste período.</EmptyState>
      ) : (
        <div className="overflow-x-auto px-2 pb-3 pt-2">
          <table className="w-full table-fixed text-sm">
            <thead className="text-xs text-ink-faint">
              <tr>
                <th className="w-14 px-3 py-2 text-left font-medium">#</th>
                <th className="px-3 py-2 text-left font-medium">Produto</th>
                <th className="hidden w-48 px-3 py-2 text-left font-medium sm:table-cell">Participação</th>
                <th className="hidden w-16 px-3 py-2 text-right font-medium sm:table-cell">Unid.</th>
                <th className="w-28 px-3 py-2 text-right font-medium sm:w-32">Faturamento</th>
              </tr>
            </thead>
            <tbody>
              {data.map((product) => (
                <tr key={product.productId} className="border-t border-line/70">
                  <td className="pl-3 pr-1 py-2">
                    <div className="flex items-center gap-1.5">
                      <span className="num font-semibold">{product.position}</span>
                      <Movement product={product} />
                    </div>
                  </td>
                  <td className="px-3 py-2">
                    <p className="truncate font-medium">{product.productName}</p>
                    <p className="truncate text-xs text-ink-faint">
                      {product.categoryName}
                      <span className="num sm:hidden"> · {formatInteger(product.units)} unid.</span>
                    </p>
                  </td>
                  <td className="hidden px-3 py-2 sm:table-cell">
                    <div className="flex items-center gap-2">
                      <div className="h-1.5 flex-1 overflow-hidden rounded-full bg-surface-muted" aria-hidden>
                        <div
                          className="h-full rounded-full bg-brand"
                          style={{ width: `${(product.unitShare / maxShare) * 100}%` }}
                        />
                      </div>
                      <span className="num w-11 text-right text-xs text-ink-soft">
                        {formatPercent(product.unitShare)}
                      </span>
                    </div>
                  </td>
                  <td className="num hidden px-3 py-2 text-right sm:table-cell">{formatInteger(product.units)}</td>
                  <td className="num px-3 py-2 text-right font-medium">{formatCurrency(product.revenue)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </Card>
  )
}
