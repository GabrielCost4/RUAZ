---
name: validacao-arquitetura-web
description: >-
  Valida e orienta qualquer criação, alteração ou revisão no frontend WEB do RUAZ (Angular 22).
  LEITURA OBRIGATÓRIA sempre que for fazer alterações no diretório WEB para manter a solidez
  full-stack do projeto. Verifica arquitetura Feature-Based, separação estrita entre componentes
  e services (HttpClient apenas), contratos TypeScript alinhados aos DTOs da API, Tailwind CSS,
  AnimateIcons, lazy loading, guards, interceptors, SessionStore e pasta environments.
---

# Validação de Arquitetura WEB — RUAZ (Angular 22)

## Objetivo

Garantir que toda alteração no frontend `WEB/` do RUAZ mantenha solidez full-stack com o backend `.NET 10`, organização **Feature-Based**, separação estrita de responsabilidades, contratos TypeScript fiéis aos DTOs da API e uso consistente de Tailwind CSS, AnimateIcons, lazy loading, guards, interceptors, `SessionStore` e `environments`.

Esta Skill complementa o `AGENTS.md` da raiz do repositório; não substitui seus requisitos de SDD, Git, comentários ou segurança.

## Quando aplicar (obrigatório)

- **Sempre antes de criar ou modificar qualquer arquivo em `WEB/`.**
- Ao criar features, páginas, componentes, services HTTP, contratos TypeScript, rotas, guards, interceptors, stores ou configurações de ambiente.
- Na revisão final de qualquer tarefa que toque o frontend `WEB/`.
- Quando o usuário solicitar auditoria, revisão ou refatoração arquitetural no frontend.

Em pedidos de **somente validação**, produza um diagnóstico e sugestões sem modificar arquivos. Em pedidos de implementação ou correção, aplique as regras aos arquivos dentro do escopo autorizado.

## 1. Estrutura Feature-Based obrigatória

Organize `WEB/src/` seguindo a estrutura abaixo (criando pastas sob demanda conforme as features forem implementadas):

```text
WEB/src/
├── environments/
│   ├── environment.ts
│   └── environment.development.ts
└── app/
    ├── core/
    │   ├── guards/
    │   │   ├── auth.guard.ts
    │   │   └── role.guard.ts
    │   ├── interceptors/
    │   │   ├── auth.interceptor.ts
    │   │   └── error.interceptor.ts
    │   └── stores/
    │       └── session.store.ts
    ├── shared/
    │   ├── components/
    │   ├── models/
    │   └── enums/
    ├── features/
    │   ├── auth/
    │   │   ├── components/
    │   │   ├── pages/
    │   │   ├── services/
    │   │   ├── models/
    │   │   └── auth.routes.ts
    │   ├── products/
    │   ├── orders/
    │   └── notifications/
    ├── app.config.ts
    ├── app.routes.ts
    └── app.ts
```

Regras de dependência entre pastas:
- `features/*` pode importar de `core/`, `shared/`, `environments/` e da própria feature.
- Evite importações cruzadas diretas entre features distintas (`features/orders` não deve importar componentes internos de `features/products`); promova tipos/componentes reutilizados para `shared/`.
- `shared/` não deve depender de `features/` nem de serviços HTTP específicos de uma feature.
- `core/` concentra infraestrutura transversal (guards, interceptors, `SessionStore`), sem depender de componentes de `features/`.

## 2. Separação entre Componentes e Services

- **Dentro de cada feature, mantenha `components/` (e/ou `pages/`) separados de `services/`.**
- **Componentes (`standalone`):**
  - **Arquivos separados obrigatórios (`.ts`, `.html` e `.scss`/`.css`):** toda página e componente Angular deve possuir seu próprio arquivo de template (`.html` via `templateUrl`), seu próprio arquivo de estilo (`.scss` ou `.css` via `styleUrl`) e sua classe lógica (`.ts`). **É proibido usar `template` ou `styles` inline dentro do `.ts`.**
  - Focados exclusivamente em apresentação, interação do usuário, formulários e controle de estados de tela (`loading`, sucesso, ausência de dados e erro) usando Signals do Angular.
  - Consomem services HTTP e `SessionStore`, mas **nunca** usam `HttpClient` diretamente nem montam URLs da API.
- **Services (`features/<feature>/services/*.service.ts`):**
  - **Responsabilidade estrita: apenas usar `HttpClient` para fazer requisições HTTP à API.**
  - Recebem contratos tipados (ou `FormData` quando o endpoint exigir `[FromForm]`) e retornam `Observable<T>` tipado.
  - **Não** devem conter lógica de UI (navegação `Router`, toasts/alerts, estado visual de tela) nem gerenciar sessão (responsabilidade da `SessionStore`).
  - Montam URLs exclusivamente a partir de `environment.apiUrl`.

## 3. Environments (URL da API)

- Armazene a URL base da API em `WEB/src/environments/`:
  - `environment.development.ts` (ex.: `apiUrl: 'https://localhost:7255/api'` ou conforme perfil local da API).
  - `environment.ts` (configuração de produção).
- Configure `fileReplacements` no `WEB/angular.json` para substituir `environment.ts` por `environment.development.ts` na configuração `development`.
- **Proibido hardcodar URLs da API** (`http://localhost:...`, `https://...`) em services, interceptors ou componentes.

## 4. Contratos TypeScript alinhados aos DTOs da API

- Todo payload enviado ou recebido da API deve ter contrato TypeScript explícito (sem `any`).
- **Alinhamento full-stack obrigatório:** antes de criar ou alterar um contrato no `WEB`, inspecione os DTOs reais em `API/RUAZ.Application/Contracts/`, `API/RUAZ.API/Contracts/` e os enums em `API/RUAZ.Domain/Enums/`.
- Mantenha nomes em `camelCase` compatíveis com a serialização JSON padrão do ASP.NET Core (`System.Text.Json`), por exemplo:
  - `LoginRequest`, `LoginResponse` (`tokenJWT`, `role`, `expiresIn`), `RegisterRequest`
  - `CreateProductRequest` (enviado como `FormData` em `POST /api/Products` por causa de `[FromForm]`), `UpdateProductRequest`, `ProductResponse`, `ProductFilterRequest`
  - `CreateOrderRequest`, `CreateOrderItemRequest`, `OrderResponse`, `OrderItemResponse`, `OrderFilterRequest`
  - `NotificationResponse`, `NotificationFilterRequest`
  - `PagedResult<T>` em `shared/models/paged-result.model.ts`
- Mantenha **um contrato principal por arquivo** (ex.: `create-order-request.model.ts`, `order-response.model.ts`), contendo apenas tipos/interfaces/enums — sem métodos ou lógica operacional.

## 5. Lazy Loading, Guards, Interceptors e SessionStore

- **Lazy Loading (`app.routes.ts`):**
  - Carregue todas as features sob demanda com `loadChildren` (apontando para `<feature>.routes.ts`) ou `loadComponent`.
  - Evite importar páginas de features diretamente de forma eager em `app.routes.ts`.
- **SessionStore (`core/stores/session.store.ts`):**
  - Serviço `providedIn: 'root'` responsável por manter o estado reativo da sessão com Angular Signals (`token`, `role`, `isAuthenticated`, dados básicos extraídos da sessão).
  - Centraliza login (`setSession`), logout (`clearSession`) e restauração segura do armazenamento do navegador (`localStorage`/`sessionStorage`).
  - Nunca armazene senhas em memória persistente ou storage do navegador.
- **Guards (`core/guards/`):**
  - Use guards funcionais (`CanActivateFn` / `CanMatchFn`) consumindo `SessionStore`:
    - `authGuard`: bloqueia rotas autenticadas quando não há sessão válida e redireciona para o login.
    - `roleGuard`: verifica o papel (`User`, `Store`, `Admin`) espelhando as policies da API (`AuthPolicies`) para esconder/proteger rotas restritas.
- **Interceptors (`core/interceptors/`):**
  - Registre via `provideHttpClient(withInterceptors([...]))` em `WEB/src/app/app.config.ts`:
    - `authInterceptor`: anexa `Authorization: Bearer <token>` automaticamente nas requisições destinadas a `environment.apiUrl`.
    - `errorInterceptor`: trata respostas de erro padronizadas (`401` limpando sessão e redirecionando ao login; extração consistente de `ProblemDetails` / `ValidationProblemDetails` da API).

## 6. Estilização (Tailwind CSS) e Ícones (AnimateIcons)

- **Tailwind CSS:**
  - Utilize **Tailwind CSS** como padrão principal de estilização de layout, espaçamento, tipografia, cores e responsividade.
  - Mantenha estilos globais enxutos em `WEB/src/styles.scss` e use arquivos `.scss` de componente apenas quando houver necessidade específica não atendida de forma limpa por utilitários Tailwind.
- **AnimateIcons:**
  - Utilize **AnimateIcons** como padrão de ícones animados da interface.
  - Centralize wrappers ou componentes de ícone reutilizáveis em `shared/components/` quando necessário para manter consistência de tamanho, cor (`currentColor`) e acessibilidade (`aria-hidden` / `aria-label`).
  - Não misture múltiplas bibliotecas concorrentes de ícones sem decisão explícita.

## 7. Verificação e Testes no WEB

- **Build obrigatório:** execute `npm run build` em `WEB/` ao concluir alterações para validar compilação TypeScript, templates Angular, Tailwind CSS e geração do bundle sem erros.
- **Testes automatizados são opcionais no `WEB`:** podem ser adicionados com Vitest (`npm test -- --watch=false`) para fluxos críticos (como `SessionStore`, guards ou interceptors) quando útil, mas **não são foco principal nem obrigatórios** para aprovar alterações no frontend.
- Preserve comentários existentes e **não adicione novos comentários ou JSDoc** sem pedido explícito do usuário.

## 8. Fluxo de Validação Arquitetural WEB

1. Leia `AGENTS.md`, esta Skill, o pedido atual e confira `git status --short` / `git diff`.
2. Quando a tela consumir endpoints do backend, leia os controllers e DTOs correspondentes em `API/` para validar o contrato real.
3. Confirme a estrutura Feature-Based (`core/`, `shared/`, `features/<feature>/`, `environments/`).
4. Verifique se cada service da feature faz **apenas** requisições HTTP com `HttpClient` usando `environment.apiUrl`.
5. Confirme que rotas usam lazy loading, rotas protegidas usam guards, o JWT passa pelo interceptor e o estado de autenticação fica na `SessionStore`.
6. Verifique uso consistente de Tailwind CSS, AnimateIcons e contratos TypeScript tipados sem `any`.
7. Execute `npm run build` em `WEB/` e revise o diff final antes de concluir.

## 9. Critérios Objetivos de Aprovação

- [ ] Estrutura Feature-Based respeitada (`core/`, `shared/`, `features/<feature>/`, `environments/`).
- [ ] Toda página e componente possui arquivos separados `.ts`, `.html` (`templateUrl`) e `.scss`/`.css` (`styleUrl`), sem `template` ou `styles` inline.
- [ ] Dentro das features, componentes estão separados de services.
- [ ] Services utilizam exclusivamente `HttpClient` para chamadas à API (sem lógica de UI ou sessão).
- [ ] URL base da API está centralizada em `WEB/src/environments/`, sem URLs hardcoded.
- [ ] Contratos TypeScript tipados (sem `any`) estão alinhados aos DTOs reais da API.
- [ ] Rotas de features usam lazy loading (`loadChildren` / `loadComponent`).
- [ ] Autenticação e controle de acesso usam `SessionStore`, `guards` e `interceptors` em `core/`.
- [ ] Estilização utiliza Tailwind CSS e ícones seguem o padrão AnimateIcons.
- [ ] `npm run build` em `WEB/` passa sem erros (testes unitários no WEB permanecem opcionais).
- [ ] Escopo, comentários existentes e formatação do projeto foram respeitados.

## 10. Formato da Entrega (em auditorias/revisões)

Apresente, em português brasileiro:

1. **Resultado:** aprovado, aprovado com ressalvas ou reprovado.
2. **Não conformidades:** arquivo/caminho, problema, regra violada e impacto; ordene por gravidade.
3. **Correções:** o que foi ajustado no escopo ou o que precisa ser alterado.
4. **Verificações:** comandos executados (`npm run build`, e `npm test` se aplicável) e resultados.
5. **Pendências:** decisões ou riscos remanescentes.
