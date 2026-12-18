# GULORA Implementation Progress

**Last Updated:** 2026-12-18
**Current Phase:** Phase 06 (start) — Inventory and logistics
**Current Module:** M27 (Warehouse and Inventory) — foundation done, wiring pending

## Completed
- [x] **Phase 01 — Audit & Stabilization:** toolchain verified (.NET 10.0.404, Node v22.22.0, Docker 29.9.3); `docs/INITIAL_AUDIT.md`, `ARCHITECTURE.md`, `DECISIONS.md`, `REQUIREMENTS_MATRIX.md`, `RBAC_MATRIX.md` created.
- [x] **Phase 02 — Branding & Design System:** GULORA tokens (`#233F33`, `#829782`, `#F7F4ED`, `#E9C9CA`, `#B99565`, `#222522`), Logo, `index.html`, i18n ru/en/tg.
- [x] **Domain foundation:** 12 `UserRole`s, extended `OrderStatus`, `OrderStateMachine` + tests.
- [x] **Repo layout:** working tree uses `Gulora-backend/` and `Gulora-front/`. Old `flower-shop*` paths are deleted in the working tree but **not committed**; `docs/`, `Gulora-*` are untracked.
- [x] **M27 foundation (2026-12-18):**
  - `FefoAllocator` (pure), `InventoryMovement` (append-only history), `InventoryBatch.BatchCode`.
  - Optimistic concurrency via PostgreSQL `xmin`; CHECK constraints against negative stock; unique `(BranchCode, Sku, BatchCode)`.
  - `InventoryService`: transaction + retry on concurrency conflict + movements.
  - Migration `AddInventoryOutboxPayments`: also creates `OutboxMessages`, `PaymentTransactions`, `CustomBouquetDesigns`, which previously had **no migration** (P0 fixed).

## Verification evidence (2026-12-18)
| Check | Result |
|---|---|
| Backend baseline before changes (`dotnet test`) | PASS 47/47 |
| Backend after changes, no DB | PASS 56, SKIPPED 4 (PG tests), FAIL 0 |
| PostgreSQL 17 clean DB, `ef database update` (all 6 migrations) | PASS |
| PostgreSQL integration tests (race for last flower, no oversell, release, negative-stock CHECK) | PASS 4/4 |
| Frontend `tsc -b`, `eslint .`, `vitest` | PASS (vitest 56/56) |
| Migration against a representative *existing* schema with data | NOT RUN |
| Frontend build, Playwright E2E, Docker build, security scan, Lighthouse | NOT RUN |

## Environment notes
- `dotnet build FlowerShop.slnx` fails at restore (NuGet "file already exists"). `dotnet test tests/FlowerShop.Tests -c Release` works.
- `dotnet ef` needs `DOTNET_ROLL_FORWARD=LatestMajor` (broken 8.0.14 runtime). Run from `src/FlowerShop.Infrastructure`: `dotnet ef migrations add X -s ../FlowerShop.API`.
- PG tests: start a disposable postgres, `dotnet ef database update --connection "<cs>" -s ../FlowerShop.API`, set `GULORA_TEST_PG=<cs>`, run `dotnet test --filter Category=PostgresIntegration`.

## Known defects / open items
- P2: `Order.Status` has a DB default but CLR default is `Draft` (EF warning at model build); review order-creation defaults.
- Inventory is not yet wired into order creation; no reservation-expiry job; `OutboxPublisher` only writes rows (no processor, retry or dead-letter handling yet).
- M27 missing: receiving, transfers, stock counts, write-offs, BOM, UI.
- Requirements matrix: see `docs/REQUIREMENTS_MATRIX.md` (almost all modules NOT_STARTED/PARTIAL; no module is VERIFIED yet).

## Next Actions
1. Get user decision on committing the rename (see open question).
2. Wire inventory reservation into order creation + reservation expiry job; Outbox processor with retry/dead-letter.
3. Bouquet Studio BOM (M06); Payment ledger/webhooks (M17); backend RBAC policies for all 12 roles.

## Update 2026-12-18 (batch 1A/1B)
- RBAC: permission matrix (`Permissions.cs`) + policies `perm:*` registered in Program.cs; case-insensitive name-only role parsing. Tests: `RbacTests` — PASS. M38/M40: PARTIAL (controllers still mostly `[Authorize]` only).
- Inventory: reservations by reference (idempotent, TTL), release/consume/expire, append-only movements — PASS on PostgreSQL 17 (`GULORA_TEST_PG`).
- Outbox: `OutboxDispatcher` (exponential backoff, dead-letter after 8 attempts) + `OutboxWorker`, `ReservationExpiryWorker` registered — PASS (PG tests). No concrete `IOutboxHandler` implementations yet.
- Migration `AddReservationsOutboxRetry` applied to a fresh PG 17 container.
- Backend tests: 106 PASS / 0 FAIL / 0 skipped with PG; frontend not re-run in this batch (NOT RUN).
- Not done: inventory wiring into OrderService, real payment webhooks, Bouquet Studio BOM, SignalR, CRM/finance/marketplace/B2B, CI/Docker/backup updates, full project launch.

## Update 2026-12-19 (batch 2A: order workflow, demo data, /health)

- M08/M09 order workflow: `OrderWorkflowService` + `StaffOrdersController` (`GET api/v1/staff/orders`, `POST api/v1/staff/orders/{id}/status`). Transitions are permission-gated (`orders.prepare`, `orders.deliver`, `orders.view.all`), stock is consumed on `preparing`, released on `cancelled`, history and `order.status_changed` outbox event are written. Status: PARTIAL (no PG regression test for the workflow yet).
- Order creation reserves FEFO stock per item (idempotent by reference) and publishes `order.created`; cancel releases it.
- Dev-only `DemoDataSeeder`: 12 demo users (one per role, phones +992900000000..+992900000011), stock batches per product, repairs stale product image URLs. Mock SMS OTP code is `123456` (Development only).
- Product seed images now use bundled photos from `/flowers/*` (front-end `public/`), not external stock URLs.
- `GET /health` added.
- Manual E2E (local API + PG17, NOT automated): customer -> 403 on staff status change; florist preparing/QC/ready OK; courier assign/in_transit/delivered OK; transition after delivery -> 409; reservation ends as `Consumed`. Cancel-releases-stock path covered only by unit/PG-gated tests (NOT RUN end-to-end).
- Backend tests: 116 passed / 9 skipped (PG-gated) / 0 failed.
