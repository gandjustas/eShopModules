# eShopModules - eShop as a modular monolith

This is a fork of the [dotnet/eShop](https://github.com/dotnet/eShop) reference application. The original runs an online store as a set of services that talk over HTTP, gRPC and RabbitMQ. This fork keeps the same store and the same features, and runs the services as modules of one ASP.NET Core host with one database, built with [FusionModules](https://github.com/gandjustas/FusionModules).

The services became modules of one host with FusionModules' own tool, `dotnet modules`; what came after, one database, no broker and simpler ordering code, was done by hand. [docs/migration.md](docs/migration.md) tells how, in one page. The same migration made wholly by hand is the branch [`manual-migration`](https://github.com/gandjustas/eShopModules/tree/manual-migration), described in the articles [one process](https://habr.com/ru/articles/1109596/) and [one database, no bus and no MediatR](https://habr.com/ru/articles/1111730/) (in Russian).

The history is a sequence of small commits on top of upstream `main` (.NET 11 and the current Aspire): each is either a tool's output, named by its command, or starts with `manual:` and says why.

![eShop homepage screenshot](img/eshop_homepage.png)

## Architecture

```text
Browser ──────────────► WebApp (one process)
MAUI clients ─────────►  ├─ Blazor storefront
                         ├─ Identity.API       module, schema identity
                         ├─ Catalog.API        module, schema catalog
                         ├─ Basket.API         module, Redis
                         ├─ Ordering.API       module, schema ordering
                         ├─ Webhooks.API       module, schema webhooks
                         ├─ OrderProcessor     module, background worker
                         └─ PaymentProcessor   module, payment gateway stub
                               │
                               ├─► PostgreSQL, one database `shopdb`
                               └─► Redis

WebhookClient (separate process, a sample receiver of the webhooks)
```

- **One host.** `WebApp` is the only application process. The former services are loaded into it as modules through `IHostingStartup`; the set of modules is the `ASPNETCORE_HOSTINGSTARTUPASSEMBLIES` variable in [`AppHost.cs`](src/eShop.AppHost/AppHost.cs). The HTTP and gRPC endpoints of the modules are still there, at the address of the host.
- **One database, one `DbContext`.** `ShopContext` lives in the host and is assembled from the entity configurations of the loaded modules. Each module keeps its tables in its own schema and works with the context as a plain `DbContext`. There is one migration history.
- **Calls instead of messages.** Modules call each other through seven interfaces in [`eShop.Contracts`](src/eShop.Contracts): `ICatalogService`, `IBasketService`, `IStockService`, `IOrderingService`, `IOrderStatusListener`, `IPaymentService`, `IWebhookEvents`. A module never references another module, only the contracts.
- **One transaction per step of an order.** Creating an order takes the stock, saves the order, the buyer and the card in a single transaction. Paying it writes the status and the webhook deliveries in another one.
- **Queues only where the other side is foreign.** Webhooks are delivered from a table in the same database (`FOR UPDATE SKIP LOCKED`, retries with a limit). The payment gateway is asked outside any transaction, with a lease on the order and an idempotency key.

## What is different from the original eShop

| | dotnet/eShop | this fork |
|---|---|---|
| Application processes | 9 | 2 (`WebApp`, `WebhookClient`) |
| Containers | PostgreSQL, Redis, RabbitMQ (and the mobile BFF) | PostgreSQL, Redis |
| Databases | 4 | 1, a schema per module |
| `DbContext` classes | 4 | 1 in the host |
| Calls between services | HTTP, gRPC, RabbitMQ | method calls through `eShop.Contracts` |
| Order from "placed" to "paid" | 8 integration events, 12 handlers, 4 transactions | 2 method calls, 2 transactions |
| In the ordering code | MediatR commands and behaviors, domain events, repositories, unit of work | one `OrderCommands` class over `DbContext` |
| Event bus | `EventBus`, `EventBusRabbitMQ`, `IntegrationEventLogEF` | removed |
| Mobile BFF (YARP) | yes | removed, the clients talk to the host |

Removed along the way: RabbitMQ, MediatR, the event bus and the integration event log, domain events, repositories and the unit of work, the YARP mobile BFF.

### Behavior that changed

- Stock is taken when the order is created, not after the payment. An order for more than there is in stock gets a 400 at once, and a cancelled order returns its stock.
- The statuses `AwaitingValidation` and `StockConfirmed` are gone. An order goes `Submitted` → `PaymentPending` → `Paid` → `Shipped`, or `Cancelled`.
- The 10-second `Task.Delay` calls that imitated the work of the stock and the payment are gone.
- The `ProductPriceChanged` event, which had no working handler, is gone.

### Bugs of the original that are fixed here

- An invalid order was answered with 200 and was not created; the retry with the same request id was then taken for a duplicate.
- Two first orders of a new buyer placed at the same time failed on a unique index.
- A failed command was remembered as a done request.
- Two requests with the same request id raced, and the loser got a 500.
- The card number was written to the log when the request id was missing or the validation failed.
- Two workers that met on one order paid it twice; the webhook client could get one hook up to twenty times; concurrent adds to the basket lost items.

### Numbers

Measured with [`scripts/measure-resources.ps1`](scripts/measure-resources.ps1) while the Playwright journeys run, on one developer machine, debug builds. Compare the columns with each other, not with a server. The last column is the same migration made wholly by hand.

| | dotnet/eShop | this fork | by hand |
|---|---:|---:|---:|
| Working set of all processes, idle | 1294 MB | 369 MB | 376 MB |
| Memory of the containers | 308 MB | 88 MB | 88 MB |
| Threads | 478 | 108 | 104 |
| Types in `src` | 340 | 231 | 230 |
| Lines of C# and Razor in `src` | 10695 | 8645 | 8667 |
| Lines of tests | 2494 | 3292 | 3628 |

Empty lines, migrations, generated code and the MAUI clients are not counted. How each number was taken is in [docs/migration.md](docs/migration.md#how-it-was-measured).

## Getting started

### Prerequisites

1. A [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) that satisfies [`global.json`](global.json).
2. The [Aspire CLI](https://aspire.dev/get-started/install-cli/).
3. A running container runtime, [Docker Desktop](https://www.docker.com/products/docker-desktop/) or [Podman](https://podman.io/docs/installation).

```console
git clone https://github.com/gandjustas/eShopModules.git
cd eShopModules
```

### Running

```console
aspire run
```

The root [`aspire.config.json`](aspire.config.json) selects `src/eShop.AppHost/eShop.AppHost.csproj`. The CLI prints the URL of the dashboard, the store is the `webapp` resource there. Use `aspire start` and `aspire stop` to run the AppHost in the background.

In Visual Studio open `eShop.Web.slnf` and start `src/eShop.AppHost`.

### Tests

The server tests need the container runtime: the functional tests run against a real PostgreSQL.

```powershell
dotnet test --solution eShop.Web.slnf
```

The Playwright journeys start the AppHost themselves:

```powershell
npm ci
npx playwright install chromium
npm run test:e2e
```

### The boundaries of the modules

`dotnet modules check` compares the modules with [the baseline](.fusionmodules/baseline.json): a new cycle between them fails it, a new dependency or a library that got another user is shown.

```powershell
dotnet tool install --global FusionModules.Tool
dotnet modules check eShop.Web.slnf --no-inventory
```

### Optional: AI chatbot with Microsoft Foundry

Inherited from upstream and not changed here:

```powershell
az login
aspire secret set "Azure:SubscriptionId" "<subscription-id>"
aspire secret set "Azure:Location" "eastus"
$env:UseFoundry = "true"
aspire run
```

## What is not done

- The storefront signs in to Identity through OpenID Connect, although both live in one process.
- The MAUI clients (`ClientApp`, `HybridApp`) are built but were not run against this host.
- Deployment to Azure Container Apps is still declared in the AppHost and was not tried after the migration.
- There is no data migration from the four databases of the original: the single database is created from scratch.

## Related

- [FusionModules](https://github.com/gandjustas/FusionModules), the library and the analyzers behind the modules.
- The articles this repository was made for (in Russian): [why modularity without microservices](https://habr.com/ru/articles/1102904/), [a modular monolith in ASP.NET out of the box](https://habr.com/ru/articles/1103286/), [a modular data model in EF Core](https://habr.com/ru/articles/1104050/), [how a modular monolith breaks](https://habr.com/ru/articles/1105034/).
- The original application: [dotnet/eShop](https://github.com/dotnet/eShop). The license and the sample data are the same; the catalog names and images are fictional and were generated with GPT-35-Turbo and DALL·E 3.
