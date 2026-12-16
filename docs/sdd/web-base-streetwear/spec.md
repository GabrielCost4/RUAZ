# Especificação — Base WEB RUAZ (Streetwear / Skate — Angular 22)

## 1. Objetivo

Construir a primeira versão funcional do frontend `WEB/` do RUAZ em **Angular 22** com estética **streetwear/skate**, seguindo rigorosamente a skill `validacao-arquitetura-web`: arquitetura **Feature-Based**, **Tailwind CSS**, **AnimateIcons**, contratos TypeScript alinhados aos DTOs reais da API `.NET 10`, services estritamente focados em `HttpClient`, `SessionStore`, `guards`, `interceptors`, **lazy loading** e `environments`.

## 2. Identidade Visual (Paleta Streetwear / Skate)

- **Base escura urbana (Asphalt & Concrete):**
  - Fundo principal: `#0B0B0D` (Asphalt Black)
  - Superfícies/Cards: `#141418` e `#1B1B22` (Raw Concrete)
  - Bordas nítidas: `#2B2B35`
- **Acentos de alta voltagem (Drop / Skate):**
  - Primário: `#CCFF00` (Acid Lime / Volt) para CTAs principais, destaques e badges ativos
  - Secundário: `#FF4D00` (Safety Orange) para alertas, status esgotado e notificações não lidas
  - Texto principal: `#F4F4F0` (Chalk White) e secundário `#9A9AA6` (Concrete Gray)
- **Tipografia:** `Syne` / `Space Grotesk` para títulos de impacto editorial e `JetBrains Mono` para preços, estoque, códigos de pedido e tags.
- **Ícones:** componente reutilizável `AnimateIconComponent` no estilo **AnimateIcons** (SVGs animados por CSS em hover/interação).

## 3. Escopo

- **Configuração e Ambientes (`WEB/`):**
  - Instalação e configuração de **Tailwind CSS v4** (`tailwindcss`, `@tailwindcss/postcss`, `postcss`, `.postcssrc.json`, `styles.scss`).
  - `WEB/src/environments/environment.ts` e `environment.development.ts` com `apiUrl` + `fileReplacements` no `WEB/angular.json`.
  - Habilitação de CORS em desenvolvimento na API (`http://localhost:4200`) para integração full-stack local.
- **Core (`WEB/src/app/core/`):**
  - `stores/session.store.ts`: Signals reativos (`token`, `role`, `userId`, `userName`, `isAuthenticated`), persistência em `localStorage` e expiração.
  - `guards/auth.guard.ts` e `guards/role.guard.ts`.
  - `interceptors/auth.interceptor.ts` (anexa Bearer JWT para `environment.apiUrl`) e `interceptors/error.interceptor.ts` (trata `401` limpando sessão e normaliza `ProblemDetails`).
  - `models/problem-details.model.ts`.
- **Shared (`WEB/src/app/shared/`):**
  - Enums alinhados a `API/RUAZ.Domain/Enums/`: `TypeActivity`, `ProductsCategory`, `StatusProduct`, `StatusOrder`.
  - `models/paged-result.model.ts`.
  - `components/animate-icon/animate-icon.component.ts` (AnimateIcons).
  - `components/navbar/navbar.component.ts` (barra de navegação streetwear com links, badge de perfil e logout).
- **Features (`WEB/src/app/features/` — todas em lazy loading via `app.routes.ts`):**
  - `auth/`: login, cadastro (`User`/`Store`), `AuthApiService` (apenas `HttpClient`) e contratos `LoginRequest`, `LoginResponse`, `RegisterRequest`.
  - `products/`: catálogo streetwear com hero banner, filtros de categoria/status, paginação, criação de novo produto (`FormData`), ação rápida de compra e `ProductsApiService` (apenas `HttpClient`).
  - `orders/`: listagem paginada de pedidos do usuário, filtro por status, detalhamento de itens e botão de cancelamento (`POST /Orders/{id}/cancel`), com `OrdersApiService` (apenas `HttpClient`).
  - `notifications/`: central de notificações do proprietário com filtro `onlyUnread`, marcar 1 como lida (`PATCH /Notifications/{id}/read`) e marcar todas (`PATCH /Notifications/read-all`), com `NotificationsApiService` (apenas `HttpClient`).

Fora do escopo:
- Upload real para Cloudflare R2 (endpoint já aceita `FormData` com `Image` opcional).
- Carrinho multi-página persistido em banco ou checkout de pagamento.

## 4. Diretrizes Arquiteturais (`validacao-arquitetura-web`)

- Services dentro de `features/<feature>/services/` fazem **exclusivamente** requisições HTTP via `HttpClient` usando `environment.apiUrl`.
- Contratos TypeScript (1 por arquivo, sem `any`) espelham fielmente os DTOs de `API/RUAZ.Application/Contracts` e `API/RUAZ.API/Contracts`.
- Todas as telas tratam estados de carregamento (`loading`), sucesso, ausência de dados e erro.
- Todas as rotas de features usam lazy loading (`loadChildren`).
- `npm run build` obrigatório; testes unitários no `WEB` opcionais.
