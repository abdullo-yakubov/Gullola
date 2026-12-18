# GULORA — Architecture Overview

## 1. Architectural Style
**Modular Monolith** built on Clean Architecture & Domain-Driven Design principles:
- **Backend:** .NET 10 LTS, ASP.NET Core, Entity Framework Core, PostgreSQL 16, FluentValidation, SignalR, Serilog, OpenTelemetry.
- **Frontend:** React 19, TypeScript, Vite 8, Tailwind CSS v4, TanStack Query, Zustand, React Hook Form, Zod, i18next (`ru`, `tg`, `en`).

## 2. Target Solution Structure
We evolve the existing `flower-shop-backend` and `flower-shop` in-place without duplicating projects:
- `FlowerShop.Domain`: Core entities, enums, value objects, domain events, constants.
- `FlowerShop.Application`: Use-case services, DTOs, FluentValidation validators, interfaces (`IPaymentGateway`, `INotificationSender`, `IAiProvider`, `IInventoryService`).
- `FlowerShop.Infrastructure`: EF Core `AppDbContext`, Npgsql migrations, Transactional Outbox, background workers, concrete adapters.
- `FlowerShop.API`: Versioned REST controllers (`/api/v1/...`), SignalR hubs (`/hubs/orders`), RBAC policies, rate limiting, security headers.
- `flower-shop/`: Feature-Sliced Design (`app`, `pages`, `features`, `entities`, `shared`) supporting Storefront, Bouquet Studio, Customer Account, Florist Workspace, Courier PWA, and Role Dashboards.

## 3. Core Architectural Invariants
1. **Server-Side Pricing Authority:** All totals, discounts, delivery fees, and loyalty redemptions are calculated exclusively on the backend.
2. **Transactional Outbox:** Domain events (order confirmed, payment captured, bouquet photo uploaded) are persisted in `OutboxMessages` within the same DB transaction.
3. **12-Role RBAC:** Enforced via backend authorization policies and branch/seller scoping; never rely on frontend hiding.
4. **Concurrency & Idempotency:** `pg_advisory_xact_lock` for order numbers, optimistic concurrency (`RowVersion`) for inventory/loyalty, and `IdempotencyKey` for orders & payments.
