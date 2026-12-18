import { useState } from 'react'
import { CheckCircle2, Camera, AlertTriangle, ClipboardList } from 'lucide-react'
import { Button } from '@/shared/ui/Button'
import { toast } from '@/shared/ui/toast.store'

interface FloristOrder {
  id: string
  number: string
  title: string
  stems: string
  deadline: string
  status: 'Preparing' | 'QualityControl' | 'AwaitingCustomerApproval'
}

const INITIAL_QUEUE: FloristOrder[] = [
  {
    id: '1',
    number: '#000142',
    title: 'Эквадорские розы Ivory + Dusty Rose (9 шт)',
    stems: '5x Ivory, 4x Dusty Rose, шёлковая плёнка',
    deadline: 'Сегодня, 15:30',
    status: 'Preparing',
  },
  {
    id: '2',
    number: '#000143',
    title: 'Шляпная коробка «Нежность»',
    stems: '7x Пион Sarah Bernhardt, эвкалипт',
    deadline: 'Сегодня, 16:00',
    status: 'QualityControl',
  },
]

export function FloristPage() {
  const [orders, setOrders] = useState<FloristOrder[]>(INITIAL_QUEUE)

  const advanceStatus = (id: string, next: FloristOrder['status'], label: string) => {
    setOrders((prev) => prev.map((o) => (o.id === id ? { ...o, status: next } : o)))
    toast.success(label)
  }

  return (
    <div className="mx-auto max-w-5xl px-4 py-8">
      <div className="mb-6 flex items-center justify-between">
        <div>
          <h1 className="font-serif text-3xl font-semibold text-ink">Рабочее место флориста</h1>
          <p className="text-sm text-muted">
            Очередь сборки, контроль качества и фотоподтверждение (M29 / M21 / M22)
          </p>
        </div>
        <span className="rounded-full bg-green-deep px-3 py-1 text-xs font-medium text-white">
          В очереди: {orders.length}
        </span>
      </div>

      <div className="space-y-4">
        {orders.map((order) => (
          <div key={order.id} className="rounded-2xl border border-border bg-surface p-5 shadow-sm">
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div>
                <div className="flex items-center gap-2">
                  <span className="font-mono text-sm font-bold text-green-deep">
                    {order.number}
                  </span>
                  <span className="rounded-full bg-cream px-2.5 py-0.5 text-xs font-medium text-ink">
                    {order.status}
                  </span>
                </div>
                <h2 className="mt-1 font-serif text-lg font-semibold text-ink">{order.title}</h2>
                <p className="text-sm text-muted">{order.stems}</p>
                <p className="mt-1 text-xs text-gold font-medium">
                  Дедлайн сборки: {order.deadline}
                </p>
              </div>

              <div className="flex flex-wrap gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() =>
                    advanceStatus(order.id, 'QualityControl', `Заказ ${order.number} передан в QC`)
                  }
                >
                  <ClipboardList className="mr-1.5 h-4 w-4" /> В контроль качества
                </Button>
                <Button
                  size="sm"
                  onClick={() =>
                    advanceStatus(
                      order.id,
                      'AwaitingCustomerApproval',
                      `Фото для ${order.number} отправлено клиенту`
                    )
                  }
                >
                  <Camera className="mr-1.5 h-4 w-4" /> Загрузить фото
                </Button>
                <Button
                  variant="ghost"
                  size="sm"
                  onClick={() =>
                    toast.info(`Запрос на замену по ${order.number} отправлен клиенту`)
                  }
                >
                  <AlertTriangle className="mr-1.5 h-4 w-4" /> Замена
                </Button>
              </div>
            </div>
            <div className="mt-4 flex items-center gap-2 border-t border-border pt-3 text-xs text-muted">
              <CheckCircle2 className="h-4 w-4 text-green-deep" />
              Чек-лист: свежесть стеблей, точное количество, открытка, упаковка.
            </div>
          </div>
        ))}
      </div>
    </div>
  )
}
