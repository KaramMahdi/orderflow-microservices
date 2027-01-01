# Commands

For PowerShell, in the folder of the repository. How to run the system for the first time is in the [README](../README.md).

## Build

Warnings are errors in Release, as in CI:

```powershell
dotnet build OrderFlow.sln --configuration Release
```

## Test

Docker must be running: the integration tests start their own containers. The whole suite, about six minutes:

```powershell
dotnet test --solution OrderFlow.sln --configuration Release
```

One project:

```powershell
dotnet test --project test/OrderFlow.Domain.Tests --configuration Release
```

One class of a project. The name may start with `*`:

```powershell
dotnet run --project test/OrderFlow.Architecture.Tests --configuration Release -- -class "*DecisionTests"
```

The insert of one million rows, which never runs with the others ([ADR-0031](decisions/ADR-0031-test-tools-and-minimal-ci.md)). It takes
more than two minutes and loads the disk:

```powershell
dotnet run --project test/OrderFlow.EntityFrameworkCore.Tests --configuration Release -- -explicit only -class "*GuidKeyTests" -showLiveOutput
```

## Website

Run these in the folder `web`, with Node 26 or newer. The first time, or after a change of `package-lock.json`, install the packages. This
also installs the commit hook, which checks the changed files of `web/`:

```powershell
npm ci
```

The addresses that the website calls. Do it once:

```powershell
Copy-Item .env.example .env
```

The dev server, on <http://localhost:5173>. The port is fixed, because the API and Keycloak allow no other one. The container of the
website uses it too, so stop that one first (`docker compose stop web`, in the folder of the repository):

```powershell
npm run dev
```

The checks:

```powershell
npm run lint
```

```powershell
npm run type-check
```

```powershell
npm test
```

```powershell
npm run build
```

Is the generated client up to date? It is generated again and compared with the one in Git:

```powershell
npm run check:client
```

The size of that build, against its budget:

```powershell
npm run size
```

The end-to-end tests, in a real browser against the whole system behind nginx. Docker must be running, and nothing else: the command starts a
system of its own with new passwords, puts the data in, runs the tests, and removes the system with its data. It has its own ports (5273, 8180 to 8182),
images and volumes, so your containers, your data and your `.env` stay as they are. It takes some minutes, the first time longer:

```powershell
npm run test:e2e
```

Only the files with a name, here the orders:

```powershell
npm run test:e2e -- orders
```

After a change of the API, generate the client again. First the document, from the folder of the repository. It needs no database and no Docker:

```powershell
dotnet run --project test/OrderFlow.HttpApi.Host.Tests --configuration Release -- -explicit only -method "*WriteTheDocumentOfTheWebsite"
```

Then the client, in the folder `web`:

```powershell
npm run generate
```

Put the files into the layout of Prettier:

```powershell
npx prettier --write .
```

## Run with Docker Compose

Start, and wait until every container is healthy:

```powershell
docker compose up --build --detach --wait
```

The state of the containers, and the log of one:

```powershell
docker compose ps --all
```

```powershell
docker compose logs --tail 50 --follow host
```

Stop, and keep the data:

```powershell
docker compose down
```

## Add a migration

The version of the tool must fit EF Core 10. This installs it in the temporary folder, once, and changes no global tool:

```powershell
dotnet tool install dotnet-ef --version 10.0.16 --tool-path "$env:TEMP\orderflow-ef"
```

Change the model and its configuration class first, and the row in [indexes.md](indexes.md) for an index. Then:

```powershell
& "$env:TEMP\orderflow-ef\dotnet-ef" migrations add <Name> --project src/OrderFlow.EntityFrameworkCore --startup-project src/OrderFlow.EntityFrameworkCore
```

Read the created file before you commit it. This checks that no change of the model misses its migration:

```powershell
& "$env:TEMP\orderflow-ef\dotnet-ef" migrations has-pending-model-changes --project src/OrderFlow.EntityFrameworkCore --startup-project src/OrderFlow.EntityFrameworkCore
```

Nobody updates a database by hand: the container `migrator` applies the migrations when Compose starts.
