# Architecture & Engineering Decisions (ADR)

## ADR-001: Evolve Existing Projects In-Place
- **Decision:** Keep `flower-shop-backend` and `flower-shop` directory names and `.csproj`/`.slnx` structure while rebranding the product to **GULORA** in UI, API metadata, and documentation.
- **Rationale:** Preserves Git history, existing migrations, CI/CD pipelines, and avoids breaking relative paths.

## ADR-002: Modular Monolith with Transactional Outbox
- **Decision:** Organize new GULORA modules (Inventory/FEFO, Florist, Courier, Finance, Marketplace, AI) as clean domain/application/infrastructure slices inside the existing solution, connected via `OutboxMessages`.
- **Rationale:** Avoids premature distributed microservices overhead while maintaining strict domain boundaries.

## ADR-003: Premium Botanical Minimalism Design System
- **Decision:** Adopt GULORA palette (`#233F33` Forest Green, `#829782` Sage Green, `#F7F4ED` Ivory, `#E9C9CA` Dusty Rose, `#B99565` Champagne Gold, `#222522` Charcoal) in `flower-shop/src/index.css` via Tailwind v4 `@theme` tokens.
- **Rationale:** Ensures accessible contrast, cohesive luxury floral identity, and light/dark mode support.

## ADR-004: Deterministic Fallbacks for External AI & Payment Adapters
- **Decision:** All external integrations (Alif, Dushanbe City, SmartPay, Eskiz SMS, Telegram, OpenAI/Ollama) are implemented behind clean interfaces with explicit `Sandbox`/`Mock`/`Unavailable` status reporting and deterministic fallbacks.
- **Rationale:** Guarantees full platform operability without live third-party credentials.
