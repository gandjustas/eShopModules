# From services to a modular monolith

This page tells how eShop's services became modules of one application, which part the tools of
[FusionModules](https://github.com/gandjustas/FusionModules) did, and which part was left to people.

In short: **the tools got nine processes down to two; people did the rest**. The tools move code and check
that nothing got lost. They do not redesign the application: one database, no message broker and simpler
ordering code were decided and written by hand.

| | Services | Now |
|---|---:|---:|
| .NET processes (the demo webhook client included) | 9 | 2 |
| Containers | 4 | 2 |
| Databases | 4 | 1 |
| Memory of the processes, idle | 1294 MB | 369 MB |
| Types in `src` | 340 | 231 |

## The steps

| Step | How |
|---|---|
| 1. Make each service a module | `dotnet modules convert`, then 2 places by hand |
| 2. Put the modules into one host | `dotnet modules join`, after one line by hand |
| 3. Sign-in, events with one name, the event log | by hand, at the 9 places `join` marked |
| 4. Keep the modules apart | `dotnet modules baseline create`, then `check` after every change |
| 5. Call modules directly, not over the network | by hand: contracts in `eShop.Contracts` |
| 6. One database with one `DbContext` | by hand |
| 7. Ordering without MediatR and repositories; contracts instead of events, no RabbitMQ | by hand |
| 8. Fix the bugs found on the way | by hand |

Each commit is either a tool's output, named by its command, or starts with `manual:` and says why. The
commits one by one are in [tool-migration-log.md](tool-migration-log.md).
No file describes the modules to the tools: a module is a project with a `ModuleBase` and the libraries
only that project uses.

## What the tools did not do

- **Sign-in.** The storefront uses cookies and the APIs use tokens. In one host someone has to say which
  requests use which. `join` found every place and named the way; the rule was written by hand. That was the
  hardest part.
- **One database.** `join` keeps each service's `DbContext`: each has a database of its own, and moving the
  data is not the tool's to decide.
- **Direct calls.** Replacing HTTP, gRPC and events with contracts is a design decision.
- **Behaviour.** `join` compares what the applications are made of, not what they do. After it all 129 server
  tests passed, and the cart and the checkout did not work in a browser. The comments it left named the causes.

## What `check` showed

- When the calls moved into the process, the catalog's module started to use the storefront's UI library: the
  contract was there. It is in `eShop.Contracts` now.
- It failed on none of the 28 commits with code after the baseline: no module started to depend on another,
  though events between them became calls. All of them go through `eShop.Contracts`.

## Compared with the migration by hand

The same system was first migrated wholly by hand (branch
[`manual-migration`](https://github.com/gandjustas/eShopModules/tree/manual-migration)). Both end in the
same place: 231 types against 230, and the same cost to run.

**This was not a blind trial.** What eShop would trip over was known, and steps 5 to 8 are the manual
migration's own commits, moved here. From one database on they fitted almost as they were: 138 of about
16 000 changed lines had to differ. So the tools' result is a base that hand-written work can go on from. It
does not show how fast someone would do it the first time.

## How it was measured

- **Checks.** Every commit from the baseline on builds and passes all the server tests, 129 at first and 177 at
  the end; one needed a second run, and the [log](tool-migration-log.md#the-checks) says why. The browser tests ran
  at eight of these commits over https, and at the end over http too. The mobile apps are built, not run.
- **Memory and threads.** One development machine, debug builds, four browser tests as the load. The
  services: the median of three runs. This branch and the manual one: the mean of two runs each. Memory of
  the containers varies from run to run by a third.
- **CPU.** Six rounds of the tests took 8.1 and 7.6 seconds of processor time in this branch, 8.6 and 7.7 in the
  manual one: two runs of one branch differ as much as the branches do.
- **Start and response.** Three starts each. The storefront showed its products 21 to 30 s after the start of the
  AppHost with the services, 17 to 23 s in this branch, 19 to 30 s in the manual one. The catalog's page took
  5 to 8 ms (median) in all three: no difference that can be told from noise.
- **Lines and types.** Counted by one script for all; without empty lines, migrations, generated code and the
  mobile apps.
