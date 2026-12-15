# System Name
Resume life simplifier

# Contributors
- [Stéphane Denommé](https://github.com/CurlyFire)
- [Julien-Claude Diallo](https://github.com/AI-nakinSkywalker)

# Project Board
https://github.com/orgs/dialden/projects/3

# Licence
MIT

## System structure

### Architecture diagrams

#### System context diagram
```mermaid
flowchart LR
    user(["User"])

    subgraph rls["Resume Life Simplifier"]
        app["Job posting management, applications and resume review"]
    end

    jobSites["External job sites<br/>e.g. Jobillico"]

    user -->|Manages postings and applications| app
    app -->|Publishes postings| jobSites
```

#### Container diagram
```mermaid
flowchart LR
    user(["User"])
    browser["Web browser<br/>Blazor WebAssembly UI (.NET 10)"]

    subgraph rls["Resume Life Simplifier"]
        api["RLS API<br/>ASP.NET Core Minimal API (.NET 10)"]
        worker["RLS Worker<br/>Background processing and job-site plugins"]
        database[("PostgreSQL<br/>Application data and message queues")]
    end

    jobSites["External job sites<br/>e.g. Jobillico"]

    user -->|Uses| browser
    browser -->|Calls API over HTTP with JSON| api
    api -->|Reads and writes data, queues work| database
    worker -->|Consumes queued work| database
    worker -->|Publishes postings| jobSites
```

## Tech stack
Programming language: C#

Frameworks: .NET 10, Blazor WebAssembly

Database: PostgreSQL

### Education requirement

A posting may include one optional free-text education requirement specified at
creation. It appears on the public listing after publication and is passed to
the selected job sites. The API exposes `requiredEducation` on posting creation
and views. Blank values mean no requirement; other text is preserved.

The Jobillico adapter sends this text in `sskills_en`, matching the posting's
existing default language, and marks the education criterion completed. It
recognizes certain explicit diploma names and abbreviations, optionally followed
by a field of study, and otherwise leaves the diploma and level unspecified.
This inference is best-effort and does not interpret arbitrary free text; review
the result in Jobillico. For example, `Baccalauréat en génie logiciel` maps to a
bachelor's degree, whereas `DEC ou baccalauréat en informatique` is left
unspecified.
Jobillico sandbox verification is still needed for the competencies display and
for a completed criterion without a recognized diploma.

The posting API supports an optional `languageRequirements` array. Each entry
contains a `language` (`French` or `English`), `skill` (`Spoken` or `Written`),
and minimum `proficiency` (`Beginner`, `Intermediate`, or `Advanced`). Each
language/skill pair may occur once. An omitted or empty array means no
requirements. Recruiters can add and remove requirements when creating a
posting; they appear on the posting and public listing. Jobillico receives its
corresponding French and English fields.

Résumé analysis reports explicitly listed French and English language skills.
Unstated skills and proficiency remain unspecified. Clear proficiency labels
are standardized, including “fluent” as `Advanced`; unrecognized wording is
preserved without assigning a level. Required language skills are assessed as
part of candidate review; insufficient information requires verification.

## Candidate comparison

The applicants page groups candidates by résumé processing and their education
and language assessments. Core compares standardized language proficiency directly
against the required minimum, matching the language and spoken/written skill.
Explicit native-language labels (including `Langue maternelle`) and bilingual labels
(including `Parfaitement bilingue`) are standardized as Advanced. These clear levels
take precedence over AI verdicts, with confidence 1 and a link to the supporting entry.
If all language requirements can be assessed this way and no education is required,
no Ollama comparison request is needed.

When education or unstandardized language wording needs comparison, the worker sends
the posting criteria and extracted information to Ollama in one request. Model results
are used for education and unresolved language requirements; known language levels
remain governed by Core. Each criterion receives its own verdict, confidence, and
evidence link.
The Ollama response schema represents languages as an object with one required field
per requested language/skill (for example, `FrenchSpoken`), rather than an array of
repeated identifiers. Only the requested fields are allowed. The worker validates
the exact field set and returns assessments in posting requirement order.
If no requirements are specified, the candidate is ready without a comparison.
Education or language requirements without valid résumé support are not met.
Education assessments retain a validated text excerpt; language assessments instead
link to the supporting extracted résumé entry, without returning a separate text excerpt.
For each education entry, extraction treats a single stated date as the end date;
a stated range retains both start and end dates, including ongoing end markers.
The education comparison prompt asks Ollama to consider the institution and program
together when a credential level is unstated, without assuming every college program
is a DEC. It evaluates field equivalence by meaning, including synonyms, translations,
and academic or professional terminology, separately from regional credential levels.
Similar wording alone is not equivalence, and a higher credential must still be in the
required field; evidence must still come verbatim from the extracted entry.
The request separates the candidate's actual education from the posting's minimum,
preserves readable Unicode program names, and includes only relevant comparison instructions.
Extracted languages are omitted from the request when no language is required.
When several education entries are present, Ollama is asked to identify each entry's
discipline and credential and assess it against the requirement before selecting
evidence. It is instructed to infer unstated credentials from the institution and
program and to prefer a qualifying degree in the required discipline over a higher
degree in a broader or related field.
In the same call, the structured education response first asks Ollama to interpret the
candidate's and posting's disciplines and credential levels independently, then explain
the comparison before returning its verdict. This encourages comparison of academic
meaning rather than literal program titles; there is no qualification-name whitelist.
Equivalent programs at the same level satisfy the minimum too; differing technical,
professional, academic, or historical titles alone must not reverse that conclusion.
These interpretations and comparison text are validated structurally but are not persisted
or used by C# to calculate or override the model's verdict. Positive response alternatives
bind the evidence to a source qualification and its entry index. Qualifications longer
than the 4000-character evidence limit allow a shorter excerpt, still validated against
that source entry. The configured model, single comparison call, and inference options
are unchanged.
Ambiguous verdicts with a linked entry and positive assessments below 85% confidence
require human verification. The comparison prompt explicitly requires an unmet language
verdict when the skill or proficiency is unspecified, and forbids using the posting's
required proficiency as candidate information. Invalid AI education excerpts or language
entry references are discarded, a warning is logged without résumé contents, and Core
marks only that criterion not met with zero confidence and no link. Other valid
assessments are preserved. These recoverable validation failures return a rejection
reason instead of throwing. Malformed response structures, verdicts, and confidence
values still fail the comparison rather than being accepted.
The model's confidence is
an indication for review, not a calibrated probability or hiring decision.
An explicit verdict that the requirement is not met is grouped under
"Requirements not met" regardless of confidence. Negative education assessments
have no proof excerpt; the migration clears excerpts from existing negative
assessments. Recruiter overrides take precedence over the original assessment.
Each education entry has one qualification field, including the subject of
study. Existing qualification and field-of-study values are combined by the
database migration. Met requirements are shown beside their supporting extracted
entries when an explicit evidence link is available. Existing education assessments
without an entry link remain available for review without highlighting an entry.
Unmet education and language requirements are listed with the applicant.

Select two to four ready candidates to compare their assessments. Recruiters
can inspect the extracted information, download résumés, and save notes or
override and restore education and language verdicts. Notes and overrides are persisted;
selection is local to the page. Failed extraction or comparison remains visible
separately. Existing extracted applications with a requirement are queued for
comparison by the database migration, preserving existing education reviews.

# Contribute
## Software requirements
### Windows
- [Windows Subsystem for Linux](https://learn.microsoft.com/en-us/windows/wsl/install)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [Visual Studio Code](https://code.visualstudio.com/)
    - [Dev Containers extension](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers)
- [VcXsrv - Open-Source X Server for Windows](https://github.com/marchaesen/vcxsrv/releases)

### Linux
- Docker
- [Visual Studio Code](https://code.visualstudio.com/)
    - [Dev Containers extension](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers)

## Build, run and test the application
### Prerequisites
- Make sure you have installed the [software requirements](#software-requirements)
- Clone the repository
- Open the cloned folder in Visual Studio Code
- Reopen the folder inside a dev container when prompted

### Configure the development environment
The dev container reads its local settings from
[`.devcontainer/.env`](.devcontainer/.env). Edit that file before creating or
rebuilding the container:

| Variables | Purpose |
|-----------|---------|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Local PostgreSQL setup |
| `RLS_DEV_DATABASE`, `RLS_TEST_DATABASE` | Separate databases for development and tests |
| `PGHOST`, `PGPORT` | PostgreSQL address used inside the Compose network |
| `API_HTTP_URL`, `API_HTTPS_URL`, `UI_HTTP_URL`, `UI_HTTPS_URL` | API and UI launch URLs |
| `API_PROJECT_FILE`, `UI_PROJECT_FILE` | Project filenames used to generate VS Code launch settings |
| `ASPNETCORE_ENVIRONMENT` | ASP.NET Core environment |
| `TEST_HOSTING_MODE` | Test hosting mode: `InProcess` (default) or `External` |

The checked-in `.env` contains disposable local-development defaults. Do not put
production credentials in it. If `TEST_HOSTING_MODE` is `External`, configure
`RLS_TEST_Hosting__APIUrl` and `RLS_TEST_Hosting__UIUrl` in the container
environment as well. Rebuild the dev container after changing environment
values; setup regenerates the Git-ignored launch settings. See the
[development container guide](.devcontainer/README.md) for details.

### Build and run the application
- Make sure you have completed the [Prerequisites](#prerequisites)

#### From Visual Studio Code
- Select **API + Worker + UI** in Run and Debug and press F5.

### Build and run the tests
- Make sure you have completed the [Prerequisites](#prerequisites)
- Run `dotnet test src/tests/DialDen.RLS.Tests/DialDen.RLS.Tests.csproj` from the repository root.

The test project uses xUnit.net v3 with the VSTest adapter. The
`xunit.v3.mtp-off` package keeps Microsoft Testing Platform integration disabled
so existing `dotnet test` filters and runsettings remain supported on .NET 10.

#### Test harness migration

The assembly-wide `TestHarness` supports API and UI scenarios with in-process
hosting and either stubbed or real external systems:

```csharp
await harness.For(ExternalSystems.Stubbed).Through(Channel.API)
    .When().CreatePosting().WithTitle("Software Engineer")
    .Then().ShouldSucceed()
        .And().Posting().HasTitle("Software Engineer").HasStatus("Draft");
```

The harness types live in `src/tests/DialDen.RLS.Tests/Fixtures`:

- `TestHarness` is the assembly fixture and composes scenarios' clients, drivers,
  and DSLs.
- `TestHarness` owns a Flyway-migrated database template, shared WireMock
  access, and a lazily created Playwright/browser pair. Private methods
  encapsulate initialization, scenario setup, and cleanup.
- `TestScenarioSelection` captures the external-system mode and interaction
  channel. For fluent scenarios, it opens a `TestScope` only when the scenario
  is awaited, then disposes it even if an assertion fails.
- `TestScope` owns the scenario's DI scope, root service provider, and
  environment, and disposes them in that order. The DSL uses the scoped
  services without owning their lifetime.
- `TestEnvironment` owns a cloned database, separate API and worker hosts,
  a UI host when needed, and the scenario's WireMock mappings and request logs.
  After stopping its hosts, it uses `IDatabaseCleanup` to drop the clone and
  removes the scoped mappings and logs. Drivers configure the mappings but
  don't own their cleanup. Real-system environments retain their configured
  external endpoints rather than redirecting them to WireMock.

`TestHarness` exposes only `For(...)` to scenarios. xUnit manages initialization
and disposal through explicitly implemented lifecycle interfaces. The returned
selection exposes `Through(...)` for fluent scenarios and `ThroughUI()` for
UI-only presentation checks. `ThroughUI()` returns a `ScopedUIClient` that
forwards the full `IUIClient` API. Disposing the proxy with `await using`
disposes the scenario's `TestScope`; the underlying `UIClient` is responsible
only for its browser context:

```csharp
await using var ui = await harness.For(ExternalSystems.Stubbed).ThroughUI();
var homePage = await ui.OpenHomePage();
```

Assembly initialization migrates a uniquely named template once. Each awaited
scenario gets a clone; cleanup removes only that scenario's database and stub
mappings/request logs. Clone cleanup forcibly disconnects remaining sessions
after stopping its hosts; it never targets databases not owned by the harness.
Assembly disposal drops the template.
WireMock request-log cleanup is serialized per server within the test process
to avoid its shared journal's concurrent-deletion race; scenarios remain parallel.

On a fluent scenario failure, the test output includes a bounded, timestamped
timeline of API and worker logging metadata, worker message consumption, browser
failures and page state, and process resource usage. Résumé extraction attempts
include retry numbers, elapsed time and exception types; document conversion
processes include start/end times and elapsed time. Home and posting page wait
timeouts capture loading and locator visibility immediately, along with classified
pending-request ages and finished-request timing and failure summaries. Request URLs are
reduced to broad route classes; request bodies, document content, full paths,
query strings, arbitrary structured log values, and browser error text are not
captured. Diagnostics are per scenario and preserve the original timeout.

To compare a timing-sensitive failure with and without concurrency, run the
same test filter with `-- xUnit.MaxParallelThreads=1 xUnit.ParallelAlgorithm=conservative`
and then with `xUnit.MaxParallelThreads=8`.

WireMock forwards the full scenario-prefixed request path to the held
resume-analysis callback, so the callback must listen on that same path.

The configured test database supplies connection settings but is not truncated or used for
scenario data. The test role needs database-creation permissions and access to
the `postgres` maintenance database. Flyway must be on `PATH`, and PostgreSQL
13 or later must be reachable over TCP.

All acceptance and smoke scenarios use the harness; there is no collection
fixture or paused migration block. Each UI scenario gets an isolated browser
context; closing it does not close the assembly's shared browser. API-only
runs do not launch Playwright. xUnit uses `ParallelMode.All` with a four-test
concurrency cap, allowing methods and theory rows in the same class to overlap
without sharing application hosts, databases, browser state, or stub mappings.
Scheduling is configured in
[xunit.runner.json](src/tests/DialDen.RLS.Tests/xunit.runner.json).
Real-system coverage includes smoke scenarios and education comparison
acceptance scenarios. Run the latter separately with
`dotnet test src/tests/DialDen.RLS.Tests/DialDen.RLS.Tests.csproj --filter "FullyQualifiedName~RealOllamaComparisonTests"`.
It uses the configured real Ollama endpoint and model for both résumé extraction
and education comparison, with synthetic résumé data. It publishes only to the
application's public listing, not to an external job site. Ollama must be
reachable with the configured model available; inference can take several
minutes and results may vary by model. The regular commit gate excludes these
real-system acceptance scenarios.

Fixed synthetic résumés can be placed in
`src/tests/DialDen.RLS.Tests/SampleResumes/Pdf` or
`src/tests/DialDen.RLS.Tests/SampleResumes/Docx` and submitted with
`.WithResume("filename.pdf")` or `.WithResume("filename.docx")`. The filename
extension selects the fixture folder; files are submitted unchanged. Keep these
files free of real personal information.

For customizable résumés, `Resumes.SingleColumn()` uses the editable
`SampleResumes/Templates/single-column.docx` layout. The default header is
`Alex Example` and the default footer is `alex@example.com`; override them with
`WithHeader` and `WithFooter`. There are no default sections; append any number
with `AddSection(title, content)`. Select `ResumeFormat.Docx`
or `ResumeFormat.Pdf` using `As`. PDF output requires LibreOffice and is rendered
from a filled temporary copy; the master file is never modified. The template's
four placeholder paragraphs must remain separate, with the section title and
content paragraphs adjacent. Their formatting is reused for every added section.
Externally hosted environments are not supported by the harness yet.

#### Run Playwright tests with the browser inspector
The tracked runsettings file is
[`.vscode/default.runsettings`](.vscode/default.runsettings). To use it in VS
Code Test Explorer, set `dotnet.unitTests.runSettingsPath` to
`.vscode/default.runsettings` in VS Code's User or Workspace settings. To open
the Playwright Inspector and run the browser headed:

1. Open the runsettings file and change `<PWDEBUG>0</PWDEBUG>` to
   `<PWDEBUG>1</PWDEBUG>`.
2. In Test Explorer, select a UI-channel acceptance test and choose **Debug
   Test**. UI-channel tests launch the browser; API-channel tests do not.
3. Use the Playwright Inspector to step through browser actions. To debug C#
   test code, set breakpoints and use **Debug Test**.
4. Restore `PWDEBUG` to `0` when finished so normal test runs use headless
   browser behavior.

The same runsettings can be used from the repository root with:

```sh
dotnet test src/tests/DialDen.RLS.Tests/DialDen.RLS.Tests.csproj --settings .vscode/default.runsettings
```

For the browser inspector, set `PWDEBUG` to `1` in the runsettings before
running the command. Headed browser tests need the dev container's display
connection to be available. For more information about test hosting, see the
[development container guide](.devcontainer/README.md#test-hosting).
