import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, buildQuery } from '@/lib/api'
import type { Category, PagedResult, Product } from '@/types/api'

export const PRODUCTS_PAGE_SIZE = 20

export interface ProductListFilters {
  search?: string
  categoryId?: number
  active?: boolean
  criticalStock?: boolean
  page: number
}

export interface ProductInput {
  categoryId: number
  sku: string
  name: string
  price: number
  minStock: number
  stockQuantity?: number
}

export function useProducts(filters: ProductListFilters) {
  return useQuery({
    queryKey: ['products', 'list', filters],
    queryFn: () =>
      api<PagedResult<Product>>(
        `/api/products${buildQuery({
          search: filters.search,
          categoryId: filters.categoryId,
          active: filters.active,
          criticalStock: filters.criticalStock,
          page: filters.page,
          pageSize: PRODUCTS_PAGE_SIZE,
        })}`,
      ),
    placeholderData: keepPreviousData,
  })
}

export function useAllCategories() {
  return useQuery({
    queryKey: ['categories', 'all'],
    queryFn: () => api<Category[]>('/api/categories'),
    staleTime: 5 * 60_000,
  })
}

function useInvalidateProducts() {
  const queryClient = useQueryClient()
  return () => {
    queryClient.invalidateQueries({ queryKey: ['products'] })
    queryClient.invalidateQueries({ queryKey: ['search-select'] })
    queryClient.invalidateQueries({ queryKey: ['dashboard'] })
  }
}

export function useSaveProduct() {
  const invalidate = useInvalidateProducts()
  return useMutation({
    mutationFn: ({ id, input }: { id?: number; input: ProductInput }) =>
      api<Product>(id ? `/api/products/${id}` : '/api/products', {
        method: id ? 'PUT' : 'POST',
        body: JSON.stringify(input),
      }),
    onSuccess: () => invalidate(),
  })
}

export function useSetProductActive() {
  const invalidate = useInvalidateProducts()
  return useMutation({
    mutationFn: ({ id, active }: { id: number; active: boolean }) =>
      api<void>(`/api/products/${id}/${active ? 'activate' : 'deactivate'}`, { method: 'POST' }),
    onSuccess: () => invalidate(),
  })
}
