export type UserRole = 'Admin' | 'Operator' | 'Manager'
export type OrderStatus = 'Pending' | 'Confirmed' | 'Cancelled'
export type RevenueGranularity = 'Day' | 'Month'

export interface AuthenticatedUser {
  id: number
  name: string
  email: string
  role: UserRole
}

export interface AuthResult {
  accessToken: string
  expiresAt: string
  user: AuthenticatedUser
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface Category {
  id: number
  name: string
  active: boolean
}

export interface Product {
  id: number
  categoryId: number
  categoryName: string
  sku: string
  name: string
  price: number
  stockQuantity: number
  minStock: number
  isStockCritical: boolean
  active: boolean
  createdAt: string
  updatedAt: string
}

export interface OrderSummary {
  id: number
  orderDate: string
  status: OrderStatus
  customerId: number
  customerName: string
  userName: string
  itemCount: number
  subtotal: number
  discount: number
  total: number
}

export interface DashboardPeriod {
  from: string
  to: string
}

export interface SalesKpis {
  revenue: number
  orders: number
  averageTicket: number
  activeCustomers: number
}

export interface DashboardSummary {
  period: DashboardPeriod
  previousPeriod: DashboardPeriod
  current: SalesKpis
  previous: SalesKpis
  revenueGrowth: number | null
  ordersGrowth: number | null
  averageTicketGrowth: number | null
  activeCustomersGrowth: number | null
  criticalStockProducts: number
}

export interface RevenuePoint {
  period: string
  revenue: number
  orders: number
}

export interface RevenueEvolution {
  granularity: RevenueGranularity
  period: DashboardPeriod
  previousPeriod: DashboardPeriod
  current: RevenuePoint[]
  previous: RevenuePoint[]
}

export interface TopProduct {
  position: number
  productId: number
  sku: string
  productName: string
  categoryName: string
  units: number
  revenue: number
  unitShare: number
  previousPosition: number | null
  previousUnits: number | null
}

export interface CategoryRevenue {
  categoryId: number
  categoryName: string
  units: number
  revenue: number
  revenueShare: number
}

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  code?: string
  traceId?: string
  errors?: Record<string, string[]>
}

export interface Customer {
  id: number
  name: string
  document: string
  email: string | null
  phone: string | null
  active: boolean
  createdAt: string
  updatedAt: string
}

export interface OrderItem {
  productId: number
  sku: string
  productName: string
  quantity: number
  unitPrice: number
  lineTotal: number
}

export interface OrderDetails {
  id: number
  orderDate: string
  status: OrderStatus
  customerId: number
  customerName: string
  customerDocument: string
  userId: number
  userName: string
  subtotal: number
  discount: number
  total: number
  confirmedAt: string | null
  cancelledAt: string | null
  items: OrderItem[]
}

export type OrderSortField = 'OrderDate' | 'Total' | 'Customer' | 'Id'
export type SortDirection = 'Asc' | 'Desc'

export interface StockForecastItem {
  productId: number
  sku: string
  productName: string
  categoryId: number
  categoryName: string
  stockQuantity: number
  minStock: number
  unitsSold: number
  dailyDemand: number
  coverageDays: number
  stockoutDate: string
}

export interface StockForecast {
  referenceDate: string
  windowDays: number
  horizonDays: number
  items: StockForecastItem[]
}
