import { useCallback, useMemo } from 'react'
import { useSearchParams } from 'react-router-dom'
import { addDays, todayInBusinessZone } from '@/lib/format'

export interface DashboardFilters {
  from: string
  to: string
  categoryId?: number
}

export const periodPresets = [
  { key: '7d', label: '7 dias', days: 7 },
  { key: '30d', label: '30 dias', days: 30 },
  { key: '90d', label: '90 dias', days: 90 },
  { key: '12m', label: '12 meses', days: 365 },
] as const

export type PresetKey = (typeof periodPresets)[number]['key']

const datePattern = /^\d{4}-\d{2}-\d{2}$/

export function presetRange(days: number) {
  const to = todayInBusinessZone()
  return { from: addDays(to, -(days - 1)), to }
}

export function useDashboardFilters() {
  const [params, setParams] = useSearchParams()

  const filters = useMemo<DashboardFilters>(() => {
    const fallback = presetRange(30)
    const from = params.get('de') ?? ''
    const to = params.get('ate') ?? ''
    const category = Number(params.get('categoria'))
    const valid = datePattern.test(from) && datePattern.test(to) && from <= to
    return {
      from: valid ? from : fallback.from,
      to: valid ? to : fallback.to,
      categoryId: Number.isInteger(category) && category > 0 ? category : undefined,
    }
  }, [params])

  const activePreset = useMemo<PresetKey | null>(() => {
    const match = periodPresets.find((preset) => {
      const range = presetRange(preset.days)
      return range.from === filters.from && range.to === filters.to
    })
    return match?.key ?? null
  }, [filters])

  const update = useCallback(
    (next: Partial<DashboardFilters>) => {
      setParams(
        (current) => {
          const merged = new URLSearchParams(current)
          if (next.from !== undefined) merged.set('de', next.from)
          if (next.to !== undefined) merged.set('ate', next.to)
          if ('categoryId' in next) {
            if (next.categoryId) merged.set('categoria', String(next.categoryId))
            else merged.delete('categoria')
          }
          return merged
        },
        { replace: true },
      )
    },
    [setParams],
  )

  return { filters, activePreset, update }
}
