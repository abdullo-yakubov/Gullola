import { useState } from 'react'
import { MapPin, Phone, CheckCircle, Truck, XCircle } from 'lucide-react'
import { Button } from '@/shared/ui/Button'
import { toast } from '@/shared/ui/toast.store'

interface CourierDelivery {
  id: string
  orderNumber: string
  recipient: string
  address: string
  slot: string
  status: 'AssignedToCourier' | 'InTransit' | 'Delivered' | 'DeliveryFailed'
}

const INITIAL_DELIVERIES: CourierDelivery[] = [
  {
    id: 'd1',
    orderNumber: '#000140',
    recipient: 'Мадина Р.',
    address: 'пр. Рудаки, 45, кв. 12',
    slot: '14:00–16:00',
    status: 'AssignedToCourier',
  },
  {
    id: 'd2',
    orderNumber: '#000141',
    recipient: 'Фаррух Т.',
    address: 'ул. Айни, 18, офис 4',
    slot: '15:00–17:00',
    status: 'InTransit',
  },
]

export function CourierPage() {
  const [deliveries, setDeliveries] = useState<CourierDelivery[]>(INITIAL_DELIVERIES)

  const updateStatus = (id: string, status: CourierDelivery['status'], message: string) => {
    setDeliveries((prev) => prev.map((d) => (d.id === id ? { ...d, status } : d)))
    toast.success(message)
  }

  return (
    <div className="mx-auto max-w-3xl px-4 py-8">
      <div className="mb-6">
        <h1 className="font-serif text-3xl font-semibold text-ink">Кабинет курьера</h1>
        <p className="text-sm text-muted">
          Активные маршруты, контакты получателей и подтверждение вручения (M19)
        </p>
      </div>

      <div className="space-y-4">
        {deliveries.map((d) => (
          <div key={d.id} className="rounded-2xl border border-border bg-surface p-5 shadow-sm">
            <div className="flex items-center justify-between">
              <span className="font-mono text-sm font-bold text-green-deep">{d.orderNumber}</span>
              <span className="rounded-full bg-cream px-3 py-0.5 text-xs font-medium text-ink">
                {d.status}
              </span>
            </div>

            <div className="mt-3 space-y-1.5 text-sm">
              <div className="font-medium text-ink">Получатель: {d.recipient}</div>
              <div className="flex items-center gap-1.5 text-muted">
                <MapPin className="h-4 w-4 text-green-deep" /> {d.address}
              </div>
              <div className="text-xs text-gold font-medium">Слот доставки: {d.slot}</div>
            </div>

            <div className="mt-4 flex flex-wrap gap-2 border-t border-border pt-3">
              <Button
                variant="outline"
                size="sm"
                onClick={() => updateStatus(d.id, 'InTransit', `Заказ ${d.orderNumber}: в пути`)}
              >
                <Truck className="mr-1.5 h-4 w-4" /> В пути
              </Button>
              <Button
                size="sm"
                onClick={() =>
                  updateStatus(d.id, 'Delivered', `Заказ ${d.orderNumber}: доставлен!`)
                }
              >
                <CheckCircle className="mr-1.5 h-4 w-4" /> Вручён (POD)
              </Button>
              <Button
                variant="ghost"
                size="sm"
                onClick={() =>
                  updateStatus(
                    d.id,
                    'DeliveryFailed',
                    `Зафиксирована недоставка по ${d.orderNumber}`
                  )
                }
              >
                <XCircle className="mr-1.5 h-4 w-4" /> Недозвон
              </Button>
              <Button variant="ghost" size="sm" onClick={() => toast.info('Звонок получателю...')}>
                <Phone className="mr-1.5 h-4 w-4" /> Позвонить
              </Button>
            </div>
          </div>
        ))}
      </div>
    </div>
  )
}
