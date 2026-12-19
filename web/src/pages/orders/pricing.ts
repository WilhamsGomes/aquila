export const FIVE_PERCENT_THRESHOLD = 500
export const TEN_PERCENT_THRESHOLD = 1000

const toCents = (value: number) => Math.round(value * 100)

export function discountRate(subtotal: number) {
  if (subtotal >= TEN_PERCENT_THRESHOLD) return 10
  if (subtotal >= FIVE_PERCENT_THRESHOLD) return 5
  return 0
}

export function previewTotals(lines: { price: number; quantity: number }[]) {
  const subtotalCents = lines.reduce((sum, line) => sum + toCents(line.price) * line.quantity, 0)
  const subtotal = subtotalCents / 100
  const rate = discountRate(subtotal)
  const discountCents = Math.round((subtotalCents * rate) / 100)
  return {
    subtotal,
    rate,
    discount: discountCents / 100,
    total: (subtotalCents - discountCents) / 100,
  }
}
