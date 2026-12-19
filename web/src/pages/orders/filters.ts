import { useCallback, useMemo } from 'react'
import { useSearchParams } from 'react-router-dom'
import type { OrderSortField, OrderStatus, SortDirection } from '@/types/api'

export interface OrderListFilters {
  status?: OrderStatus
  from?: string
  to?: string
  customerId?: number
  sortBy: OrderSortField
  sortDirection: SortDirection
  page: number
}

const statuses: OrderStatus[] = ['Pending', 'Confirmed', 'Cancelled']
const sortFields: OrderSortField[] = ['OrderDate', 'Total', 'Customer', 'Id']
const datePattern = /^\d{4}-\d{2}-\d{2}$/

const keys = {
  status: 'status',
  from: 'de',
  to: 'ate',
  customerId: 'cliente',
  sortBy: 'ordem',
  sortDirection: 'dir',
  page: 'pagina',
} as const

function positiveInt(value: string | null) {
  const n = Number(value)
  return Number.isInteger(n) && n > 0 ? n : undefined
}

export function useOrderFilters() {
  const [params, setParams] = useSearchParams()

  const filters = useMemo<OrderListFilters>(() => {
    const status = params.get(keys.status) as OrderStatus | null
    const from = params.get(keys.from) ?? ''
    const to = params.get(keys.to) ?? ''
    const sortBy = params.get(keys.sortBy) as OrderSortField | null
    const validRange =
      (!from || !to || from <= to) && (!from || datePattern.test(from)) && (!to || datePattern.test(to))
    return {
      status: status && statuses.includes(status) ? status : undefined,
      from: validRange && from ? from : undefined,
      to: validRange && to ? to : undefined,
      customerId: positiveInt(params.get(keys.customerId)),
      sortBy: sortBy && sortFields.includes(sortBy) ? sortBy : 'OrderDate',
      sortDirection: params.get(keys.sortDirection) === 'Asc' ? 'Asc' : 'Desc',
      page: positiveInt(params.get(keys.page)) ?? 1,
    }
  }, [params])

  const update = useCallback(
    (next: Partial<OrderListFilters>) => {
      setParams(
        (current) => {
          const merged = new URLSearchParams(current)
          for (const [field, value] of Object.entries(next)) {
            const key = keys[field as keyof typeof keys]
            if (value === undefined || value === '' || value === null) merged.delete(key)
            else merged.set(key, String(value))
          }
          if (!('page' in next)) merged.delete(keys.page)
          return merged
        },
        { replace: true },
      )
    },
    [setParams],
  )

  const toggleSort = useCallback(
    (field: OrderSortField) => {
      const sameField = filters.sortBy === field
      const direction: SortDirection = sameField
        ? filters.sortDirection === 'Desc'
          ? 'Asc'
          : 'Desc'
        : field === 'Customer'
          ? 'Asc'
          : 'Desc'
      update({ sortBy: field, sortDirection: direction })
    },
    [filters.sortBy, filters.sortDirection, update],
  )

  return { filters, update, toggleSort }
}
