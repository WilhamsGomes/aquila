import { CalendarDays, Tag } from 'lucide-react'
import { cn } from '@/lib/utils'
import { periodPresets, presetRange, type DashboardFilters, type PresetKey } from './filters'
import { useCategories } from './queries'

const fieldClass =
  'h-9 rounded-lg border border-line bg-surface px-2.5 text-sm text-ink outline-none transition focus:border-brand focus:ring-3 focus:ring-brand/15'

export function FilterBar({
  filters,
  activePreset,
  onChange,
}: {
  filters: DashboardFilters
  activePreset: PresetKey | null
  onChange: (next: Partial<DashboardFilters>) => void
}) {
  const categories = useCategories()

  return (
    <div className="flex flex-wrap items-center gap-x-4 gap-y-3" role="group" aria-label="Filtros do painel">
      <div className="flex items-center gap-1 rounded-xl border border-line bg-surface p-1">
        {periodPresets.map((preset) => (
          <button
            key={preset.key}
            type="button"
            aria-pressed={activePreset === preset.key}
            onClick={() => onChange(presetRange(preset.days))}
            className={cn(
              'h-7 rounded-lg px-3 text-xs font-medium transition-colors',
              activePreset === preset.key
                ? 'bg-brand text-white'
                : 'text-ink-soft hover:bg-surface-muted hover:text-ink',
            )}
          >
            {preset.label}
          </button>
        ))}
      </div>

      <div className="flex w-full items-center gap-2 sm:w-auto">
        <CalendarDays className="size-4 text-ink-faint" aria-hidden />
        <label className="sr-only" htmlFor="filtro-de">
          Data inicial
        </label>
        <input
          id="filtro-de"
          type="date"
          value={filters.from}
          max={filters.to}
          onChange={(e) => e.target.value && onChange({ from: e.target.value })}
          className={cn(fieldClass, 'num min-w-0 flex-1 sm:flex-none')}
        />
        <span className="text-xs text-ink-faint">até</span>
        <label className="sr-only" htmlFor="filtro-ate">
          Data final
        </label>
        <input
          id="filtro-ate"
          type="date"
          value={filters.to}
          min={filters.from}
          onChange={(e) => e.target.value && onChange({ to: e.target.value })}
          className={cn(fieldClass, 'num min-w-0 flex-1 sm:flex-none')}
        />
      </div>

      <div className="flex w-full items-center gap-2 sm:w-auto">
        <Tag className="size-4 text-ink-faint" aria-hidden />
        <label className="sr-only" htmlFor="filtro-categoria">
          Categoria
        </label>
        <select
          id="filtro-categoria"
          value={filters.categoryId ?? ''}
          onChange={(e) => onChange({ categoryId: e.target.value ? Number(e.target.value) : undefined })}
          className={cn(fieldClass, 'min-w-0 flex-1 pr-8 sm:flex-none')}
          disabled={categories.isLoading}
        >
          <option value="">Todas as categorias</option>
          {categories.data?.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
      </div>
    </div>
  )
}
