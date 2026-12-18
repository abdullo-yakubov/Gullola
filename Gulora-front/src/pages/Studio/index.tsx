import { useMemo, useState } from 'react'
import { Flower2, Sparkles, Check, Clock, Package } from 'lucide-react'
import { Button } from '@/shared/ui/Button'
import { toast } from '@/shared/ui/toast.store'

interface FlowerOption {
  id: string
  name: string
  color: string
  priceTjs: number
}

const FLOWERS: FlowerOption[] = [
  { id: 'rose-ivory', name: 'Эквадорская роза Ivory', color: '#F7F4ED', priceTjs: 28 },
  { id: 'rose-dusty', name: 'Пионовидная роза Dusty Rose', color: '#E9C9CA', priceTjs: 35 },
  { id: 'peony', name: 'Пион Sarah Bernhardt', color: '#F2B5C4', priceTjs: 45 },
  { id: 'hydrangea', name: 'Гортензия White Cloud', color: '#E2E8F0', priceTjs: 55 },
  { id: 'tulip', name: 'Тюльпан French', color: '#D9778A', priceTjs: 18 },
]

const PACKAGINGS = [
  { id: 'kraft', name: 'Крафт премиум', priceTjs: 25 },
  { id: 'silk', name: 'Матовая шёлковая плёнка', priceTjs: 40 },
  { id: 'hatbox', name: 'Шляпная коробка GULORA', priceTjs: 80 },
]

const RIBBONS = [
  { id: 'champagne', name: 'Champagne Gold', hex: '#B99565' },
  { id: 'forest', name: 'Forest Green', hex: '#233F33' },
  { id: 'rose', name: 'Dusty Rose', hex: '#E9C9CA' },
]

export function StudioPage() {
  const [selected, setSelected] = useState<Record<string, number>>({
    'rose-ivory': 5,
    'rose-dusty': 4,
  })
  const [packagingId, setPackagingId] = useState('silk')
  const [ribbonId, setRibbonId] = useState('champagne')
  const [greenery, setGreenery] = useState(true)
  const [cardText, setCardText] = useState('')

  const totalStems = useMemo(
    () => Object.values(selected).reduce((sum, n) => sum + n, 0),
    [selected]
  )

  const totalPrice = useMemo(() => {
    const flowersSum = FLOWERS.reduce((sum, f) => sum + (selected[f.id] || 0) * f.priceTjs, 0)
    const packPrice = PACKAGINGS.find((p) => p.id === packagingId)?.priceTjs ?? 0
    const greeneryPrice = greenery ? 30 : 0
    return flowersSum + packPrice + greeneryPrice
  }, [selected, packagingId, greenery])

  const assemblyMinutes = Math.max(15, 10 + totalStems * 1.5)

  const updateCount = (id: string, delta: number) => {
    setSelected((prev) => {
      const next = Math.max(0, Math.min(51, (prev[id] || 0) + delta))
      return { ...prev, [id]: next }
    })
  }

  const handleSaveDesign = () => {
    if (totalStems < 3) {
      toast.error('Выберите минимум 3 стебля для создания букета')
      return
    }
    toast.success(`Дизайн букета (${totalStems} стеб., ${totalPrice} с) сохранён для флориста!`)
  }

  return (
    <div className="mx-auto max-w-6xl px-4 py-8">
      <div className="mb-8 flex flex-col gap-2">
        <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-green-deep/10 px-3 py-1 text-xs font-medium text-green-deep">
          <Sparkles className="h-3.5 w-3.5" /> GULORA Bouquet Studio 2D
        </span>
        <h1 className="font-serif text-3xl font-semibold text-ink md:text-4xl">
          Создайте свой идеальный букет
        </h1>
        <p className="text-sm text-muted">
          Схематический 2D-конструктор: выберите цветы, упаковку, ленту и текст открытки. Итоговый
          состав передаётся флористу.
        </p>
      </div>

      <div className="grid gap-8 lg:grid-cols-12">
        {/* 2D Schematic Preview */}
        <div className="lg:col-span-5">
          <div className="sticky top-24 rounded-2xl border border-border bg-surface p-6 shadow-sm">
            <div className="mb-4 flex items-center justify-between">
              <span className="text-xs font-medium uppercase tracking-wider text-muted">
                2D Схема композиции
              </span>
              <span className="inline-flex items-center gap-1 text-xs text-muted">
                <Clock className="h-3.5 w-3.5" /> ~{Math.round(assemblyMinutes)} мин сборки
              </span>
            </div>

            <div className="relative flex h-72 items-center justify-center rounded-xl bg-cream/70 p-4">
              <div className="flex flex-wrap items-center justify-center gap-2 max-w-[240px]">
                {FLOWERS.flatMap((f) =>
                  Array.from({ length: Math.min(selected[f.id] || 0, 15) }).map((_, idx) => (
                    <span
                      key={`${f.id}-${idx}`}
                      title={f.name}
                      className="h-8 w-8 rounded-full border border-ink/15 shadow-sm transition-transform hover:scale-110"
                      style={{ backgroundColor: f.color }}
                    />
                  ))
                )}
                {totalStems === 0 && (
                  <p className="text-center text-sm text-muted">Добавьте цветы справа</p>
                )}
              </div>
              <div
                className="absolute bottom-3 left-1/2 -translate-x-1/2 rounded-full px-4 py-1 text-xs font-medium text-white shadow"
                style={{ backgroundColor: RIBBONS.find((r) => r.id === ribbonId)?.hex }}
              >
                {PACKAGINGS.find((p) => p.id === packagingId)?.name}
              </div>
            </div>

            <div className="mt-6 space-y-3 border-t border-border pt-4">
              <div className="flex justify-between text-sm">
                <span className="text-muted">Всего стеблей:</span>
                <span className="font-medium text-ink">{totalStems} шт.</span>
              </div>
              <div className="flex justify-between text-lg font-semibold">
                <span className="text-ink">Итого:</span>
                <span className="text-green-deep">{totalPrice} TJS</span>
              </div>
              <Button onClick={handleSaveDesign} className="w-full" size="lg">
                <Check className="mr-2 h-4 w-4" /> Сохранить и передать флористу
              </Button>
            </div>
          </div>
        </div>

        {/* Controls */}
        <div className="space-y-6 lg:col-span-7">
          <section className="rounded-2xl border border-border bg-surface p-6">
            <h2 className="mb-4 flex items-center gap-2 font-serif text-xl font-semibold text-ink">
              <Flower2 className="h-5 w-5 text-green-deep" /> 1. Выберите цветы
            </h2>
            <div className="space-y-3">
              {FLOWERS.map((flower) => {
                const count = selected[flower.id] || 0
                return (
                  <div
                    key={flower.id}
                    className="flex items-center justify-between rounded-xl border border-border/70 p-3"
                  >
                    <div className="flex items-center gap-3">
                      <span
                        className="h-6 w-6 rounded-full border border-ink/15"
                        style={{ backgroundColor: flower.color }}
                      />
                      <div>
                        <div className="text-sm font-medium text-ink">{flower.name}</div>
                        <div className="text-xs text-muted">{flower.priceTjs} TJS / стебель</div>
                      </div>
                    </div>
                    <div className="flex items-center gap-2">
                      <button
                        type="button"
                        onClick={() => updateCount(flower.id, -1)}
                        className="h-8 w-8 rounded-lg border border-border text-sm font-medium hover:bg-cream"
                        aria-label={`Уменьшить ${flower.name}`}
                      >
                        −
                      </button>
                      <span className="w-6 text-center text-sm font-semibold">{count}</span>
                      <button
                        type="button"
                        onClick={() => updateCount(flower.id, 1)}
                        className="h-8 w-8 rounded-lg border border-border text-sm font-medium hover:bg-cream"
                        aria-label={`Увеличить ${flower.name}`}
                      >
                        +
                      </button>
                    </div>
                  </div>
                )
              })}
            </div>
          </section>

          <section className="rounded-2xl border border-border bg-surface p-6">
            <h2 className="mb-4 flex items-center gap-2 font-serif text-xl font-semibold text-ink">
              <Package className="h-5 w-5 text-green-deep" /> 2. Упаковка и лента
            </h2>
            <div className="grid gap-3 sm:grid-cols-3">
              {PACKAGINGS.map((p) => (
                <button
                  key={p.id}
                  type="button"
                  onClick={() => setPackagingId(p.id)}
                  className={`rounded-xl border p-3 text-left transition ${
                    packagingId === p.id
                      ? 'border-green-deep bg-green-deep/5'
                      : 'border-border hover:border-green-light'
                  }`}
                >
                  <div className="text-sm font-medium text-ink">{p.name}</div>
                  <div className="text-xs text-muted">+{p.priceTjs} TJS</div>
                </button>
              ))}
            </div>

            <div className="mt-4 flex flex-wrap items-center gap-3">
              <span className="text-sm text-muted">Лента:</span>
              {RIBBONS.map((r) => (
                <button
                  key={r.id}
                  type="button"
                  onClick={() => setRibbonId(r.id)}
                  className={`flex items-center gap-2 rounded-full border px-3 py-1 text-xs font-medium ${
                    ribbonId === r.id ? 'border-green-deep bg-green-deep/10' : 'border-border'
                  }`}
                >
                  <span className="h-3 w-3 rounded-full" style={{ backgroundColor: r.hex }} />
                  {r.name}
                </button>
              ))}
            </div>

            <label className="mt-4 flex items-center gap-2 text-sm text-ink">
              <input
                type="checkbox"
                checked={greenery}
                onChange={(e) => setGreenery(e.target.checked)}
                className="h-4 w-4 rounded accent-green-deep"
              />
              Добавить декоративную зелень (эвкалипт, писташ) +30 TJS
            </label>
          </section>

          <section className="rounded-2xl border border-border bg-surface p-6">
            <h2 className="mb-3 font-serif text-xl font-semibold text-ink">3. Открытка</h2>
            <textarea
              value={cardText}
              onChange={(e) => setCardText(e.target.value)}
              rows={3}
              placeholder="Напишите тёплые слова для получателя..."
              className="w-full rounded-xl border border-border bg-cream/40 p-3 text-sm text-ink focus:border-green-deep focus:outline-none"
            />
          </section>
        </div>
      </div>
    </div>
  )
}
