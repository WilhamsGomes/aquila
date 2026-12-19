import { AlertTriangle, Loader2 } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '@/auth/context'
import { homePath } from '@/auth/permissions'
import { LogoMark } from '@/components/layout/Logo'
import { Button } from '@/components/ui/button'
import { ApiError } from '@/lib/api'

const demoAccounts = [
  { label: 'Admin', email: 'admin@aquila.local', password: 'Admin@123' },
  { label: 'Operador', email: 'operador@aquila.local', password: 'Operador@123' },
  { label: 'Gestor', email: 'gestor@aquila.local', password: 'Gestor@123' },
]

const showDemoAccounts = import.meta.env.VITE_DEMO_ACCOUNTS !== 'false'

export function LoginPage() {
  const { user, expired, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  if (user) return <Navigate to={homePath(user.role)} replace />

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setSubmitting(true)
    setError(null)
    try {
      const result = await login(email.trim(), password)
      const from = (location.state as { from?: string } | null)?.from
      navigate(from && from !== '/login' ? from : homePath(result.user.role), { replace: true })
    } catch (err) {
      if (err instanceof ApiError && err.status === 401) setError('E-mail ou senha incorretos, ou usuário inativo.')
      else if (err instanceof ApiError) setError(err.message)
      else setError('Não foi possível entrar agora. Tente novamente.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="grid min-h-dvh lg:grid-cols-[1fr_minmax(480px,560px)]">
      <section className="relative hidden overflow-hidden bg-brand p-12 text-white lg:flex lg:flex-col lg:justify-between">
        <div className="flex items-center gap-3">
          <LogoMark className="size-10 [&_rect]:fill-white [&_path]:fill-[var(--color-brand)]" />
          <span className="text-lg font-semibold">Aquila</span>
        </div>
        <div className="max-w-md">
          <h1 className="text-4xl font-semibold leading-tight tracking-tight">
            Pedidos, estoque e vendas no mesmo painel.
          </h1>
          <p className="mt-4 text-base text-white/75">
            Confirme pedidos com baixa de estoque automática, acompanhe produtos abaixo do mínimo e compare o
            faturamento com o período anterior.
          </p>
        </div>
        <p className="text-sm text-white/60">Desafio técnico · dados fictícios</p>
        <div
          aria-hidden
          className="pointer-events-none absolute -right-24 -top-24 size-96 rounded-full border-[56px] border-white/5"
        />
      </section>

      <section className="flex items-center justify-center px-5 py-10 sm:px-10">
        <div className="w-full max-w-sm">
          <div className="mb-8 flex items-center gap-3 lg:hidden">
            <LogoMark />
            <span className="text-lg font-semibold">Aquila</span>
          </div>

          <h2 className="text-2xl font-semibold tracking-tight">Entrar</h2>
          <p className="mt-1 text-sm text-ink-soft">Use seu e-mail e senha de acesso.</p>

          {expired && !error && (
            <p role="status" className="mt-6 rounded-lg bg-warning-soft px-3 py-2 text-sm text-warning">
              Sua sessão expirou. Entre novamente para continuar.
            </p>
          )}

          <form onSubmit={handleSubmit} className="mt-6 space-y-4" noValidate>
            <div className="space-y-1.5">
              <label htmlFor="email" className="text-sm font-medium">
                E-mail
              </label>
              <input
                id="email"
                type="email"
                autoComplete="username"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                className="h-11 w-full rounded-lg border border-line-strong bg-surface px-3 text-sm outline-none transition focus:border-brand focus:ring-3 focus:ring-brand/15"
              />
            </div>
            <div className="space-y-1.5">
              <label htmlFor="password" className="text-sm font-medium">
                Senha
              </label>
              <input
                id="password"
                type="password"
                autoComplete="current-password"
                required
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                className="h-11 w-full rounded-lg border border-line-strong bg-surface px-3 text-sm outline-none transition focus:border-brand focus:ring-3 focus:ring-brand/15"
              />
            </div>

            {error && (
              <p
                role="alert"
                className="flex items-start gap-2 rounded-lg bg-negative-soft px-3 py-2 text-sm text-negative"
              >
                <AlertTriangle className="mt-0.5 size-4 shrink-0" aria-hidden />
                {error}
              </p>
            )}

            <Button type="submit" className="h-11 w-full" disabled={submitting || !email || !password}>
              {submitting && <Loader2 className="animate-spin" />}
              Entrar
            </Button>
          </form>

          {showDemoAccounts && (
            <div className="mt-8 border-t border-line pt-5">
              <p className="text-xs font-medium uppercase tracking-wide text-ink-faint">Contas de demonstração</p>
              <div className="mt-3 flex flex-wrap gap-2">
                {demoAccounts.map((account) => (
                  <button
                    key={account.email}
                    type="button"
                    onClick={() => {
                      setEmail(account.email)
                      setPassword(account.password)
                      setError(null)
                    }}
                    className="rounded-full border border-line-strong bg-surface px-3 py-1 text-xs font-medium text-ink-soft transition-colors hover:border-brand hover:text-brand-ink"
                  >
                    {account.label}
                  </button>
                ))}
              </div>
            </div>
          )}
        </div>
      </section>
    </div>
  )
}
