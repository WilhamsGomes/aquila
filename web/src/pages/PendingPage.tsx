import { Construction } from 'lucide-react'
import { Card } from '@/components/ui/card'

export function PendingPage({ title }: { title: string }) {
  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
      <Card className="flex items-center gap-3 p-6 text-sm text-ink-soft">
        <Construction className="size-5 text-ink-faint" aria-hidden />
        Esta tela ainda está em desenvolvimento.
      </Card>
    </div>
  )
}
