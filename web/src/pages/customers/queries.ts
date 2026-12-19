import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, buildQuery } from '@/lib/api'
import type { Customer, PagedResult } from '@/types/api'

export const CUSTOMERS_PAGE_SIZE = 20

export interface CustomerListFilters {
  search?: string
  active?: boolean
  page: number
}

export interface CustomerInput {
  name: string
  document: string
  email: string | null
  phone: string | null
}

export function useCustomers(filters: CustomerListFilters) {
  return useQuery({
    queryKey: ['customers', 'list', filters],
    queryFn: () =>
      api<PagedResult<Customer>>(
        `/api/customers${buildQuery({
          search: filters.search,
          active: filters.active,
          page: filters.page,
          pageSize: CUSTOMERS_PAGE_SIZE,
        })}`,
      ),
    placeholderData: keepPreviousData,
  })
}

function useInvalidateCustomers() {
  const queryClient = useQueryClient()
  return (customer?: Customer) => {
    if (customer) queryClient.setQueryData(['customers', 'detail', customer.id], customer)
    queryClient.invalidateQueries({ queryKey: ['customers'] })
    queryClient.invalidateQueries({ queryKey: ['search-select'] })
  }
}

export function useSaveCustomer() {
  const invalidate = useInvalidateCustomers()
  return useMutation({
    mutationFn: ({ id, input }: { id?: number; input: CustomerInput }) =>
      api<Customer>(id ? `/api/customers/${id}` : '/api/customers', {
        method: id ? 'PUT' : 'POST',
        body: JSON.stringify(input),
      }),
    onSuccess: (customer) => invalidate(customer),
  })
}

export function useSetCustomerActive() {
  const invalidate = useInvalidateCustomers()
  return useMutation({
    mutationFn: ({ id, active }: { id: number; active: boolean }) =>
      api<void>(`/api/customers/${id}/${active ? 'activate' : 'deactivate'}`, { method: 'POST' }),
    onSuccess: () => invalidate(),
  })
}
