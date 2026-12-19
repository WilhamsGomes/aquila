import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, buildQuery } from '@/lib/api'
import type { Customer, OrderDetails, OrderStatus, OrderSummary, PagedResult, Product } from '@/types/api'
import type { OrderListFilters } from './filters'

export const ORDERS_PAGE_SIZE = 20

function listQuery(
  filters: OrderListFilters,
  overrides: Partial<{ status: OrderStatus | undefined; pageSize: number }>,
) {
  return buildQuery({
    status: 'status' in overrides ? overrides.status : filters.status,
    from: filters.from,
    to: filters.to,
    customerId: filters.customerId,
    sortBy: filters.sortBy,
    sortDirection: filters.sortDirection,
    page: overrides.pageSize === 1 ? 1 : filters.page,
    pageSize: overrides.pageSize ?? ORDERS_PAGE_SIZE,
  })
}

export function useOrders(filters: OrderListFilters) {
  return useQuery({
    queryKey: ['orders', 'list', filters],
    queryFn: () => api<PagedResult<OrderSummary>>(`/api/orders${listQuery(filters, {})}`),
    placeholderData: keepPreviousData,
  })
}

export function useOrderCount(filters: OrderListFilters, status: OrderStatus | undefined) {
  return useQuery({
    queryKey: ['orders', 'count', { ...filters, page: 1, status }],
    queryFn: () => api<PagedResult<OrderSummary>>(`/api/orders${listQuery(filters, { status, pageSize: 1 })}`),
    select: (result) => result.totalCount,
    placeholderData: keepPreviousData,
  })
}

export function useOrder(id: number) {
  return useQuery({
    queryKey: ['orders', 'detail', id],
    queryFn: () => api<OrderDetails>(`/api/orders/${id}`),
    enabled: Number.isInteger(id) && id > 0,
  })
}

export function useCustomer(id: number | undefined) {
  return useQuery({
    queryKey: ['customers', 'detail', id],
    queryFn: () => api<Customer>(`/api/customers/${id}`),
    enabled: id !== undefined,
    staleTime: 5 * 60_000,
  })
}

export function searchCustomers(search: string, activeOnly: boolean) {
  return api<PagedResult<Customer>>(
    `/api/customers${buildQuery({ search, active: activeOnly ? true : undefined, pageSize: 8 })}`,
  ).then((result) => result.items)
}

export function searchProducts(search: string) {
  return api<PagedResult<Product>>(`/api/products${buildQuery({ search, active: true, pageSize: 8 })}`).then(
    (result) => result.items,
  )
}

function useOrderMutation(action: 'confirm' | 'cancel') {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => api<OrderDetails>(`/api/orders/${id}/${action}`, { method: 'POST' }),
    onSuccess: (order) => {
      queryClient.setQueryData(['orders', 'detail', order.id], order)
      queryClient.invalidateQueries({ queryKey: ['orders', 'list'] })
      queryClient.invalidateQueries({ queryKey: ['orders', 'count'] })
      queryClient.invalidateQueries({ queryKey: ['orders', 'pending'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard'] })
      queryClient.invalidateQueries({ queryKey: ['products'] })
    },
  })
}

export const useConfirmOrder = () => useOrderMutation('confirm')
export const useCancelOrder = () => useOrderMutation('cancel')

export interface NewOrderInput {
  customerId: number
  items: { productId: number; quantity: number }[]
}

export function useCreateOrder() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: NewOrderInput) =>
      api<OrderDetails>('/api/orders', { method: 'POST', body: JSON.stringify(input) }),
    onSuccess: (order) => {
      queryClient.setQueryData(['orders', 'detail', order.id], order)
      queryClient.invalidateQueries({ queryKey: ['orders'] })
    },
  })
}
