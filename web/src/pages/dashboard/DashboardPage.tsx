import { useIsFetching } from '@tanstack/react-query'
import { Loader2 } from 'lucide-react'
import { useAuth } from '@/auth/context'
import { firstName, formatDateOnly, greeting, todayInBusinessZone } from '@/lib/format'
import { AttentionPanel } from './AttentionPanel'
import { CategoryRevenue } from './CategoryRevenue'
import { ExportMenu } from './ExportMenu'
import { FilterBar } from './FilterBar'
import { useDashboardFilters } from './filters'
import { KpiGrid } from './KpiGrid'
import { useRevenueByCategory, useRevenueEvolution, useSummary, useTopProducts } from './queries'
import { RevenueChart } from './RevenueChart'
import { TopProducts } from './TopProducts'

export function DashboardPage() {
  const { user } = useAuth()
  const { filters, activePreset, update } = useDashboardFilters()
  const summary = useSummary(filters)
  const evolution = useRevenueEvolution(filters)
  const topProducts = useTopProducts(filters)
  const byCategory = useRevenueByCategory(filters)
  const fetching = useIsFetching({ queryKey: ['dashboard'] }) > 0

  const todayText = formatDateOnly(todayInBusinessZone(), { weekday: 'long', day: 'numeric', month: 'long' })
  const today = todayText.charAt(0).toUpperCase() + todayText.slice(1)

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">
            {greeting()}, {firstName(user?.name ?? '')}
          </h1>
          <p className="mt-1 flex flex-wrap items-center gap-x-2 text-sm text-ink-soft">
            <span>{today}</span>
            <span aria-hidden className="hidden sm:inline">
              ·
            </span>
            <span>Somente pedidos confirmados entram nos indicadores</span>
            {fetching && <Loader2 className="size-3.5 animate-spin text-brand" aria-label="Atualizando" />}
          </p>
        </div>
        <ExportMenu filters={filters} />
      </div>

      <FilterBar filters={filters} activePreset={activePreset} onChange={update} />

      <KpiGrid
        summary={summary.data}
        isLoading={summary.isLoading}
        error={summary.error}
        onRetry={() => summary.refetch()}
      />

      <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_380px]">
        <RevenueChart
          data={evolution.data}
          isLoading={evolution.isLoading}
          error={evolution.error}
          onRetry={() => evolution.refetch()}
        />
        <AttentionPanel categoryId={filters.categoryId} />
      </div>

      <div className="grid gap-4 xl:grid-cols-[minmax(0,1fr)_380px]">
        <TopProducts
          data={topProducts.data}
          isLoading={topProducts.isLoading}
          error={topProducts.error}
          onRetry={() => topProducts.refetch()}
        />
        <CategoryRevenue
          data={byCategory.data}
          isLoading={byCategory.isLoading}
          error={byCategory.error}
          onRetry={() => byCategory.refetch()}
          selectedCategoryId={filters.categoryId}
          onSelect={(categoryId) => update({ categoryId })}
        />
      </div>
    </div>
  )
}
