# GULORA — RBAC Permission Matrix (12 Roles)

| Role | Scope | Core Capabilities | Restricted From |
|---|---|---|---|
| **Customer** | Own account (`userId`) | Browse catalog, Bouquet Studio, cart, checkout, track own orders, approve/reject bouquet photos, reviews, gift calendar, subscriptions, loyalty | Other customers' orders, admin/staff endpoints |
| **Florist** | Assigned branch | View preparation queue, assemble bouquets, propose substitutions, upload bouquet photos, handoff to QC | Financial ledger, pricing settings, other branches |
| **Courier** | Assigned active deliveries | View assigned route, recipient contact (active only), update delivery status (`InTransit`, `Delivered`, `DeliveryFailed`), upload POD | Unassigned deliveries, financial reports, catalog editing |
| **Storekeeper** | Assigned warehouse/branch | Receive stock, manage flower batches (FEFO), stock transfers, write-offs, spoilage, stock counts | Financial settlements, user roles, marketing |
| **SalesManager** | Branch / B2B | Manage corporate accounts, B2B quotations, bulk orders, CRM notes, customer outreach | System config, financial ledger edits |
| **SupportAgent** | Global / Ticket queue | View support tickets, order timelines, initiate refund/replacement requests, escalate complaints | Direct ledger postings, role management |
| **Accountant** | Global / Financial | View revenue, COGS, refunds, bank reconciliation, seller settlements, export financial reports | System settings, catalog/inventory edits |
| **Marketer** | Global / Campaigns | Manage promo codes, seasonal campaigns, banners, customer segments, analytics | Financial ledger, user role management |
| **Partner** | Own seller store (`sellerId`) | Manage own store catalog, prices, availability, view own orders, commissions, settlements | Other sellers' data, platform-wide settings |
| **BranchManager** | Assigned branch (`branchId`) | Manage branch staff, branch inventory, branch orders, delivery capacity, branch KPIs | Other branches, SuperAdmin settings |
| **Administrator** | Global | Manage users, catalog, orders, branches, feature flags, audit logs | SuperAdmin-only destructive system ops |
| **SuperAdmin** | Unrestricted | Full platform governance, role/permission management, backup/recovery controls | None |
