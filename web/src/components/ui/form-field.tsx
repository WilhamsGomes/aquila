import type { ReactNode } from 'react'

export function FormField({
  id,
  label,
  hint,
  error,
  optional,
  children,
}: {
  id: string
  label: ReactNode
  hint?: ReactNode
  error?: string
  optional?: boolean
  children: ReactNode
}) {
  return (
    <div className="space-y-1.5">
      <label htmlFor={id} className="flex items-baseline justify-between text-sm font-medium">
        {label}
        {optional && <span className="text-xs font-normal text-ink-faint">opcional</span>}
      </label>
      {children}
      {error ? (
        <p id={`${id}-erro`} className="text-xs text-negative">
          {error}
        </p>
      ) : (
        hint && (
          <p id={`${id}-dica`} className="text-xs text-ink-faint">
            {hint}
          </p>
        )
      )}
    </div>
  )
}
