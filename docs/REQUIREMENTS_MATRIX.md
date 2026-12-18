# GULORA — Requirements Matrix (40 Modules & 12 Roles)

**Status Legend:** `VERIFIED` | `PARTIAL` | `NOT_STARTED` | `BLOCKED` | `NOT_APPLICABLE`

## 1. Functional Modules (M01–M40)

| ID | Module | Status | Notes |
|---|---|---|---|
| M01 | Premium Home Page | PARTIAL | Existing storefront homepage; needs GULORA branding & full DB-driven sections |
| M02 | Product Catalog | PARTIAL | Existing products/categories; needs variants, attributes, gift categories |
| M03 | Intelligent Search | PARTIAL | Basic search exists; needs synonyms, autocomplete, analytics |
| M04 | Advanced Filtering | PARTIAL | Basic filters exist; needs seller, rating, delivery date, shareable URLs |
| M05 | Product Details | PARTIAL | Existing product page; needs composition, freshness, care, verified reviews |
| M06 | GULORA Bouquet Studio | NOT_STARTED | Interactive 2D constructor with BOM, price & stock validation |
| M07 | Favorites | PARTIAL | Client store exists; needs full account sync |
| M08 | Shopping Cart | PARTIAL | Cart + server quote exist; needs custom bouquets & guest migration |
| M09 | Checkout | PARTIAL | Checkout exists; needs anonymous delivery, map-assisted address |
| M10 | Gift Personalization | PARTIAL | Greeting card & wrapping exist; needs AI/template greetings & ribbons |
| M11 | Customer Account | PARTIAL | Profile, addresses, orders exist; needs saved designs, export, deletion |
| M12 | Reviews and Ratings | PARTIAL | Basic reviews exist; needs florist/delivery ratings, moderation, reporting |
| M13 | Gift Calendar | NOT_STARTED | Occasion reminders & timezone-aware scheduling |
| M14 | Flower Subscriptions | NOT_STARTED | Recurring weekly/monthly plans |
| M15 | Loyalty and Promotions | PARTIAL | Points & promo codes exist; needs gift cards, tiers, referral codes |
| M16 | Order Management | PARTIAL | Basic statuses exist; needs full 15-state machine & history |
| M17 | Payment Management | PARTIAL | Cash/card stubs; needs idempotency, webhooks, refunds, ledger |
| M18 | Delivery Management | PARTIAL | Zones & slots exist; needs capacity limits, holiday schedules |
| M19 | Courier Workspace | NOT_STARTED | Mobile-first courier PWA & POD |
| M20 | Real-Time Tracking | NOT_STARTED | SignalR order timeline & polling fallback |
| M21 | Photo Confirmation | PARTIAL | `photo_ready` status exists; needs customer approval/rejection flow |
| M22 | Quality Control | NOT_STARTED | QC checklists & employee sign-off |
| M23 | Customer Support | NOT_STARTED | Support tickets, SLA, escalation |
| M24 | Surprise and Anonymous Delivery | NOT_STARTED | Anonymous sender, hidden prices, recipient time selection |
| M25 | Notification Center | PARTIAL | Basic notification stubs; needs templates, outbox, preferences |
| M26 | CRM | NOT_STARTED | Segmentation, LTV, notes, consent |
| M27 | Warehouse and Inventory | PARTIAL | Done: FEFO allocator, batches, reservations with xmin concurrency, movement history, non-negative CHECKs, migration (7 unit + 4 PostgreSQL tests). Missing: receiving, transfers, stock counts, write-offs, BOM, expiry job, UI |
| M28 | Procurement | NOT_STARTED | Suppliers, POs, receiving |
| M29 | Florist Workspace | NOT_STARTED | Tablet/mobile queue, recipes, assembly, QC handoff |
| M30 | Financial Management | NOT_STARTED | Operational ledger, COGS, settlements |
| M31 | Marketing | NOT_STARTED | Campaigns, banners, attribution |
| M32 | Business Intelligence | PARTIAL | Basic admin stats; needs full KPI dashboards & exports |
| M33 | Multi-Vendor Marketplace | NOT_STARTED | Seller onboarding, isolation, commissions |
| M34 | Partner Management | NOT_STARTED | Partner agreements & settlements |
| M35 | Corporate Sales | NOT_STARTED | B2B accounts, quotations, bulk orders |
| M36 | GULORA AI | PARTIAL | Basic `flowerBot` mock; needs provider abstraction & deterministic fallback |
| M37 | Localization (ru/tg/en) | PARTIAL | i18next ru/tg/en exists; needs full GULORA & backend localization |
| M38 | Security and Identity | PARTIAL | JWT + OTP exists; needs 12-role RBAC, MFA, audit logs |
| M39 | Integration API | PARTIAL | Swagger/OpenAPI exists; needs scoped keys, webhooks, rate limits |
| M40 | System Administration | PARTIAL | Basic admin panel; needs feature flags, health, backups |

## 2. RBAC Roles (12 Roles)
`Customer`, `Florist`, `Courier`, `Storekeeper`, `SalesManager`, `SupportAgent`, `Accountant`, `Marketer`, `Partner`, `BranchManager`, `Administrator`, `SuperAdmin` — currently `NOT_STARTED` (only `Customer` and `Admin` exist).
