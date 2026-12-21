import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api, buildQuery } from '@/lib/api'
import type {
  Category,
  CategoryRevenue,
  DashboardSummary,
  OrderSummary,
  PagedResult,
  Product,
  RevenueEvolution,
  StockForecast,
  TopProduct,
} from '@/types/api'
import type { DashboardFilters } from './filters'

function filterQuery(filters: DashboardFilters) {
  return buildQuery({ from: filters.from, to: filters.to, categoryId: filters.categoryId })
}

export function useSummary(filters: DashboardFilters) {
  return useQuery({
    queryKey: ['dashboard', 'summary', filters],
    queryFn: () => api<DashboardSummary>(`/api/dashboard/summary${filterQuery(filters)}`),
    placeholderData: keepPreviousData,
  })
}

export function useRevenueEvolution(filters: DashboardFilters) {
  return useQuery({
    queryKey: ['dashboard', 'evolution', filters],
    queryFn: () => api<RevenueEvolution>(`/api/dashboard/revenue-evolution${filterQuery(filters)}`),
    placeholderData: keepPreviousData,
  })
}

export function useTopProducts(filters: DashboardFilters) {
  return useQuery({
    queryKey: ['dashboard', 'top-products', filters],
    queryFn: () => api<TopProduct[]>(`/api/dashboard/top-products${filterQuery(filters)}`),
    placeholderData: keepPreviousData,
  })
}

export function useRevenueByCategory(filters: DashboardFilters) {
  return useQuery({
    queryKey: ['dashboard', 'by-category', filters],
    queryFn: () => api<CategoryRevenue[]>(`/api/dashboard/revenue-by-category${filterQuery(filters)}`),
    placeholderData: keepPreviousData,
  })
}

export function useCategories() {
  return useQuery({
    queryKey: ['categories', 'active'],
    queryFn: () => api<Category[]>('/api/categories?active=true'),
    staleTime: 5 * 60_000,
  })
}

export function useCriticalStock(categoryId?: number) {
  return useQuery({
    queryKey: ['products', 'critical', categoryId],
    queryFn: () =>
      api<PagedResult<Product>>(
        `/api/products${buildQuery({ criticalStock: true, active: true, categoryId, pageSize: 5 })}`,
      ),
  })
}

export function usePendingOrders() {
  return useQuery({
    queryKey: ['orders', 'pending', 'oldest'],
    queryFn: () =>
      api<PagedResult<OrderSummary>>(
        `/api/orders${buildQuery({ status: 'Pending', sortBy: 'OrderDate', sortDirection: 'Asc', pageSize: 5 })}`,
      ),
  })
}

export function useStockForecast(categoryId?: number) {
  return useQuery({
    queryKey: ['dashboard', 'stock-forecast', categoryId],
    queryFn: () => api<StockForecast>(`/api/dashboard/stock-forecast${buildQuery({ categoryId })}`),
  })
}
