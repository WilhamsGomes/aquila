import type { ProblemDetails } from '@/types/api'

const TOKEN_KEY = 'aquila.session'

export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails

  constructor(status: number, problem: ProblemDetails) {
    const fieldErrors = problem.errors ? Object.values(problem.errors).flat() : []
    super(
      fieldErrors.length > 0
        ? fieldErrors.join(' ')
        : (problem.detail ?? problem.title ?? 'Não foi possível concluir a operação.'),
    )
    this.status = status
    this.problem = problem
  }
}

type UnauthorizedListener = () => void
let unauthorizedListener: UnauthorizedListener | null = null

export function onUnauthorized(listener: UnauthorizedListener) {
  unauthorizedListener = listener
}

export const sessionStore = {
  read<T>(): T | null {
    const raw = localStorage.getItem(TOKEN_KEY)
    if (!raw) return null
    try {
      return JSON.parse(raw) as T
    } catch {
      localStorage.removeItem(TOKEN_KEY)
      return null
    }
  },
  write(value: unknown) {
    localStorage.setItem(TOKEN_KEY, JSON.stringify(value))
  },
  clear() {
    localStorage.removeItem(TOKEN_KEY)
  },
}

let accessToken: string | null = null

export function setAccessToken(token: string | null) {
  accessToken = token
}

type QueryValue = string | number | boolean | null | undefined

export function buildQuery(params: Record<string, QueryValue>) {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value === null || value === undefined || value === '') continue
    search.set(key, String(value))
  }
  const text = search.toString()
  return text ? `?${text}` : ''
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  const type = response.headers.get('content-type') ?? ''
  if (type.includes('json')) {
    try {
      return (await response.json()) as ProblemDetails
    } catch {
      return { status: response.status }
    }
  }
  if (response.status === 503) {
    return {
      status: 503,
      title: 'Serviço indisponível',
      detail: 'O banco de dados está fora do ar. Tente novamente em instantes.',
    }
  }
  if (response.status === 502 || response.status === 504) {
    return {
      status: response.status,
      title: 'Serviço indisponível',
      detail: 'A API não está respondendo. Tente novamente em instantes.',
    }
  }
  return { status: response.status, title: response.statusText }
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  if (init.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')
  if (accessToken) headers.set('Authorization', `Bearer ${accessToken}`)

  let response: Response
  try {
    response = await fetch(path, { ...init, headers })
  } catch {
    throw new ApiError(0, {
      title: 'Sem conexão',
      detail: 'Não foi possível falar com a API. Verifique se ela está no ar.',
    })
  }

  if (response.status === 401 && accessToken) unauthorizedListener?.()

  if (!response.ok) throw new ApiError(response.status, await readProblem(response))
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

function fileNameFrom(disposition: string | null, fallback: string) {
  if (!disposition) return fallback
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)
  if (encoded) return decodeURIComponent(encoded[1])
  const plain = /filename="?([^";]+)"?/i.exec(disposition)
  return plain ? plain[1] : fallback
}

export async function download(path: string, fallbackName: string) {
  const headers = new Headers()
  if (accessToken) headers.set('Authorization', `Bearer ${accessToken}`)

  let response: Response
  try {
    response = await fetch(path, { headers })
  } catch {
    throw new ApiError(0, {
      title: 'Sem conexão',
      detail: 'Não foi possível falar com a API. Verifique se ela está no ar.',
    })
  }

  if (response.status === 401 && accessToken) unauthorizedListener?.()
  if (!response.ok) throw new ApiError(response.status, await readProblem(response))

  const url = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = fileNameFrom(response.headers.get('content-disposition'), fallbackName)
  document.body.append(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}
