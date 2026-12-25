# The migration, commit by commit

The short account is [migration.md](migration.md). Branch from `ab10e4c`, dotnet/eShop on .NET 11. The tools
are `dotnet modules` of FusionModules 0.23.0. A commit is either what a tool wrote, named by its command, or
`manual:`, with the reason in its message.

## The commits

| Commit | What | Files | Lines |
|---|---|---:|---:|
| `9c1f01a` | Before the migration: the test runner | 1 | +7 -0 |
| `83f2a4e` | Before the migration: the measuring script | 1 | +615 -0 |
| | **Modules** | | |
| `0902532` | The package in the seven services | 8 | +11 -0 |
| `011aa8e` | `convert` | 33 | +247 -85 |
| `dbf5409` | Its 2 markers | 4 | +4 -17 |
| | **One process** | | |
| `eb0c16c` | WebApp's basket client by https: `join` refused without it | 1 | +1 -1 |
| `38438ce` | `join`; 12 267 of the lines are its report, `modules-before-join.json` | 230 | +12958 -459 |
| `7030882` | Sign-in: 4 markers | 8 | +39 -40 |
| `7e8c9f0` | Events with one name: 4 markers | 6 | +22 -36 |
| `711056a` | The event log: 1 marker | 2 | +21 -12 |
| `e6ee62a` | `join` again: the registry of the events is a decision | 1 | +50 -0 |
| | **Kept apart** | | |
| `38039e6` | `baseline create` | 1 | +93 -0 |
| | **Calls in the process** | | |
| `dc6f7dc` | The mobile BFF goes | 15 | +70 -96 |
| `f101336` | Contracts instead of HTTP and gRPC | 34 | +234 -214 |
| `7d49a01` | The catalog's contract out of the UI library, as `check` showed | 17 | +21 -16 |
| `3b932b7` | `join` again: 12 differences decided | 1 | +72 -0 |
| | **One database, no broker, no MediatR** | | |
| `ccfbf4f` | EF Core 11.0.0 — Npgsql's provider for it is released | 1 | +4 -5 |
| `ec3fcc3` | One DbContext in the host, composed from the modules' entity configurations (`8d3596a`) | 88 | +2606 -4436 |
| `79bda48` | Ask Ordering for the orders after the grace period (`d8134fc`) | 10 | +88 -88 |
| `9d187a8` | Answer an order that is not valid with the errors, not with Ok (`7bdc6f5`) | 6 | +185 -25 |
| `7ca97cf` | Serialize the creation of a buyer so concurrent first orders do not insert it twice (`c21827f`) | 4 | +35 -0 |
| `4efd105` | Make the commands of Ordering fail honestly and the idempotency safe against a race (`bd7f6d7`) | 7 | +173 -89 |
| `0251393` | Replace the MediatR commands of Ordering with OrderCommands (`e3cc5a0`) | 39 | +322 -999 |
| `876a51e` | Remove the domain events of Ordering and MediatR (`df1b257`) | 36 | +140 -586 |
| `4f77871` | Work with the DbContext in Ordering instead of repositories and a unit of work (`00ee9bc`) | 12 | +39 -255 |
| `15368ed` | Add the stock of the catalog as a contract that takes units atomically (`fb06c2e`) | 5 | +213 -0 |
| `34f660e` | Take the stock when the order is made and fulfil it in one transaction (`1290979`) | 59 | +350 -609 |
| `178dd74` | Empty the basket and tell the buyer after the commit through contracts, not events (`dd7241e`) | 25 | +186 -277 |
| `13c1e89` | Deliver the webhooks through a queue with a worker, tied to the transaction of the event (`9882232`) | 39 | +1773 -360 |
| `4cf9b27` | Remove RabbitMQ, the event bus and the event log (`d38fde7`) | 58 | +841 -1046 |
| `e8c4965` | Leave the last words about the bus out of the code (`c3d6deb`) | 2 | +2 -2 |
| `7b0e2f0` | Keep one shape of an order in Ordering and drop what stood between the callers and the commands (`4319ad1`) | 30 | +292 -917 |
| `74e3f24` | Give the worker of the orders its times as times, with defaults, and keep the settings in one place (`6f277ba`) | 8 | +49 -16 |
| `0285749` | Share the fixture of the functional tests and the container of Webhooks (`c140918`) | 10 | +150 -217 |
| `129fe13` | Ignore the inventory files of the modules tool (`98761be`) | 1 | +3 -0 |
| `1816754` | Hold the order while it is paid, so workers that meet on one order pay it once (`bae7434`) | 3 | +63 -1 |
| `156ae46` | Post a webhook once per try of the worker: the client of the hooks has no resilience of its own (`f5be58f`) | 4 | +86 -2 |
| `d77cc88` | Count every add to the basket: one atomic call instead of a read followed by an update (`b77d85e`) | 8 | +133 -19 |
| `81e1833` | Pay outside any transaction: the order is claimed as PaymentPending, the gateway is asked with a key per order, the answer is recorded in a new transaction (`a739b75`) | 20 | +1096 -36 |
| `8efcaca` | Take the old order statuses out: the orders that waited for the stock are submitted, their stock is taken by the migration (`ddb75c6`) | 5 | +889 -3 |
| `91f3a90` | Remove the appsettings of the modules: the host reads only its own (`b1800e1`) | 15 | +0 -190 |
| `f14e151` | The storefront signs in and stays over http, as the Playwright workflow runs it | 2 | +14 -1 |
| `df2dbbd` | The join is over: its report and its decisions go | 4 | +0 -12397 |

In the last part the hash in brackets is the commit of the branch `manual-migration` it was taken from.

## What was written by hand to get one process

190 changed lines in `src`, added and removed, the tools' comments included:

| | Lines |
|---|---:|
| The two markers of `convert` | 21 |
| The basket's client | 2 |
| Sign-in | 76 |
| Events with one name | 58 |
| The event log | 33 |

## The checks

The server tests are every test project of `eShop.Web.slnf`. The browser tests are the Playwright journeys
against the app started by Aspire over https: login, browse, cart, checkout.

| After | Server tests | Browser |
|---|---|---|
| `38438ce` `join`, as written | 129 of 129 | login and browse; cart and checkout fail |
| `711056a` its markers done | 129 of 129 | 4 of 4 |
| `7d49a01` calls in the process | 129 of 129 | 4 of 4 |
| `ec3fcc3` one `DbContext` | 129 of 129 | 4 of 4 |
| `34f660e` stock in the order's transaction | 152 of 152 | 4 of 4 |
| `178dd74` the basket after the commit | 155 of 155 | 4 of 4 |
| `13c1e89` the queue of the webhooks | 168 of 168 | 4 of 4 |
| `4cf9b27` no broker | 168 of 168 | 4 of 4 |
| `7b0e2f0` | 163 of 163, see below | 4 of 4 |
| `81e1833` | 176 of 176 | 4 of 4 |
| `df2dbbd` the end | 177 of 177 | 4 of 4 by https, 5 of 5 by http |

Every commit after `38039e6` was also built, tested and compared with the baseline by `check`. `check` failed on
none. The tests failed once: two of the webhooks' at `7b0e2f0`, while three commits were being tested at a time;
run again alone, all 163 passed. The cause is in the original eShop: each application takes `sub` out of the static
`JsonWebTokenHandler.DefaultInboundClaimTypeMap` as it starts, a `Dictionary` without a lock. From `13c1e89` to
`74e3f24` the webhooks' tests start two hosts side by side in one process, and the two can break it. From `0285749`
on they share one host.

## What the tools said that is worth keeping

- **`join` refused at first.** The storefront called the basket's gRPC without TLS, and one host serves HTTP/2
  by https only. Seven settings had several values, one for each service: one process has one, and it is given
  as `--setting`.
- **The registry of the events is right and `join` cannot see it.** It keeps a set of types for a name now, and
  the key is still the name. So it is a decision, with its reason, in `join-decisions.json`.
- **Calls in the process are losses for `join`.** It compares the host with the services, whose HTTP clients and
  forwarder are gone. 12 differences, decided with one reason.
- **`join` merged no `DbContext`.** Each service has a database of its own.
- **`join` ends where the services do.** With no broker and one database there is nothing to compare the host
  with, so its report and its decisions are removed by `df2dbbd`.

## What events hid

`evaluate --no-inventory` of `eShop.Web.slnf`: how many times one module needs what another one answers.

| After | Projects | Types reached | Needs between modules |
|---|---:|---:|---:|
| `38438ce` one process | 16 | 297 | 0 |
| `7d49a01` calls in the process | 17 | 295 | 0 |
| `ec3fcc3` one `DbContext` | 17 | 280 | 0 |
| `4cf9b27` no broker | 14 | 176 | 5 |
| `df2dbbd` the end | 14 | 166 | 5 |

While modules talked through the broker, the code showed nothing between them. Now it says that Ordering needs
Basket, Catalog, PaymentProcessor and Webhooks, and OrderProcessor needs Ordering. `dotnet modules topology`
names the lines and the smallest set of modules each one starts with.

## Not in this branch

- `Topology.Tests` of the manual migration. `check` reads the source and starts nothing, so nobody tests that
  each module starts alone, serves its routes and owns its tables.
- The mobile apps are built, not run. The deployment to Azure was not tried.

## Running it on Windows with WSL in mirrored mode

A container's port on `::1` accepts a connection and never answers, and Aspire waits for PostgreSQL forever.
`-DisableIPv6` of the measuring script, or `DOTNET_SYSTEM_NET_DISABLEIPV6=1`, goes around it.
