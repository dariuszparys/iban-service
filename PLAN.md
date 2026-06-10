# Migration Plan: goiban-service (Go) → iban-service (C# / .NET 10)

## 1. What we're migrating

`../goiban-service` is a thin HTTP wrapper (~1,100 LOC Go) around the external
`github.com/fourcube/goiban` library. The service exposes:

| Endpoint | Behavior |
|---|---|
| `GET /validate/{iban}?validateBankCode=&getBIC=` | Syntax check → mod-97 checksum → optional bank-code validation + BIC/bank-name lookup. Returns `ValidationResult` JSON |
| `GET /calculate/{cc}/{bankCode}/{accountNumber}` | Computes IBAN from parts, returns `{valid, iban}` |
| `GET /v2/calculate/...?validateBankCode=&getBIC=` | Calculate, then run full validation + enrichment |
| `GET /countries` | Map of country name → ISO code |
| `GET /metrics` | In-memory metrics |
| `GET /*` | Static web UI |

The actual algorithms (mod-97, country length/format registry, BBAN assembly,
Bundesbank BLZ data loading) live in `fourcube/goiban` + `fourcube/goiban-data-loader`
(public on GitHub — fetch as reference during implementation; not vendored locally).
Test corpus: `goiban-service/test/iban_test.txt` — 280 valid IBANs across 60+ countries.

## 2. Cross-check against Bundesbank IBAN-Regeln (done — findings)

Researched https://www.bundesbank.de/.../iban-regeln + Merkblatt Bankleitzahlendatei
(Stand 2022-12-20) + Prüfzifferberechnungsmethoden (Stand Juni 2018). Findings that
change the design:

1. **The Go service implements only the *naive* German IBAN calculation**
   (`DE` + mod-97 check digits + 8-digit BLZ + left-zero-padded 10-digit account).
   Per Bundesbank this is **Rule 0000** and is wrong for ~60 institutions that carry
   an institution-specific IBAN rule.
2. **Rule 0001 ("Keine IBAN-Ermittlung")**: for BLZs flagged `0001xx` in field 14 of
   the BLZ file, generating an IBAN is *forbidden*. The Go service does not check this.
3. **Rules ≥ 0002** are institution-specific (account-number substitution e.g.
   Spendenkonten, BLZ replacement after mergers via successor BLZ in field 13,
   account-range exclusions). The full catalog is only published via the Bundesbank
   NExt platform (registration required). The public BLZ download carries the rule
   *code* per BLZ, but not the rule *semantics* for ≥ 0002.
4. **Prüfzifferberechnungsmethoden** (141 account-number check-digit methods, field 9)
   are a separate, pre-IBAN validation step. The Go service does not implement them.
5. **BLZ file** is public, free (TXT/CSV/XML), refreshed quarterly (Monday after first
   Saturday of Mar/Jun/Sep/Dec; current file valid 2026-06-08 → 2026-09-06).
6. The IBAN rules never change the mod-97 step — they change *which* BLZ/account
   digits feed into the BBAN.

**Consequences adopted in this plan** (improving on the Go original, staying honest
about limits):

- Implement Rule **0000** (standard) and Rule **0001** (refuse) from BLZ-file field 14.
- For rules **≥ 0002**: never silently emit a possibly-wrong IBAN. Default behavior is
  to return the standard-calculated IBAN **plus an explicit warning flag**
  (`ibanRuleApplied`, `requiresInstitutionSpecificRule: true`); a `Strict` config mode
  refuses instead. Architecture leaves a strategy-pattern seam (`IIbanRule`) so
  individual rules can be added later without touching the engine.
- Prüfziffer methods (00–E4) are **out of scope for v1** (parity with Go), but the
  pipeline has a named, pluggable validation stage for them.
- Bank registry data (BIC, bank name, rule code): **Germany only in v1**, loaded from
  the embedded Bundesbank BLZ TXT file. (Go also loaded AT/BE/CH/LI/LU/NL via
  non-public loader paths — deferred; validation still works for all countries.)
- Mod-97 validation + length/format registry: **all 60+ ISO 13616 countries**, same as Go.

## 3. Target architecture

```
iban-service/
├── global.json                      # pin .NET 10 SDK
├── Directory.Build.props            # nullable, implicit usings, analyzers, TreatWarningsAsErrors
├── Directory.Packages.props         # central package management
├── IbanService.sln
├── src/
│   ├── IbanService.Core/            # pure domain library, zero ASP.NET deps
│   │   ├── Iban.cs                  # readonly record struct; Parse/TryParse
│   │   ├── Mod97.cs                 # span-based ISO 7064 mod-97-10 (no BigInteger)
│   │   ├── CountryRegistry.cs       # ISO 13616: length + BBAN structure per country
│   │   ├── Validation/              # pipeline: syntax → length → mod-97 → bank code
│   │   ├── Calculation/             # BBAN assembly + check-digit computation
│   │   │   └── GermanIbanRules/     # Rule0000, Rule0001, IIbanRule seam
│   │   └── BankData/                # IBankDataRepository, BlzFileParser, BankRecord
│   └── IbanService.Api/             # ASP.NET Core minimal API host
│       ├── Endpoints/               # Validate, Calculate, CalculateV2, Countries
│       ├── Contracts/               # response DTOs matching Go JSON shape
│       ├── data/blz.txt             # embedded Bundesbank BLZ file (quarterly refresh)
│       └── Program.cs
├── tests/
│   ├── IbanService.Core.Tests/      # xUnit v3 unit tests (TDD inner loop)
│   │   └── TestData/iban_corpus.txt # copied 280-IBAN golden corpus from Go repo
│   └── IbanService.Api.Tests/       # WebApplicationFactory integration tests
├── Dockerfile                       # multi-stage, non-root, HEALTHCHECK
├── compose.yaml                     # one-line inclusion in any SaaS stack
└── justfile                         # build/test/run/update-blz-data tasks
```

**C# 14 / .NET 10 features used deliberately:** `readonly record struct` for `Iban`
and results; primary constructors; collection expressions; `ReadOnlySpan<char>`
parsing with `SearchValues<char>`; streaming mod-97 over spans (digit-wise remainder,
no allocation); `JsonSerializerContext` source-gen for the API contracts;
`field` keyword where it clarifies; frozen dictionaries for the country registry;
minimal APIs with typed results (`Results<Ok<T>, BadRequest<T>>`); built-in OpenAPI
(`AddOpenApi`); `dotnet publish /t:PublishContainer`-compatible Dockerfile.

**Dropped from Go version (deliberate):** MySQL backend, Keen.io analytics, PID files,
static web UI, 5-min response cache (a stateless compute service doesn't need it).
Replaced metrics endpoint with `/healthz` + optional OpenTelemetry wiring.

## 4. API contract (parity with Go, drop-in compatible)

JSON property names and shapes match the Go service so existing consumers keep working:

```jsonc
// GET /validate/DE89370400440532013000?getBIC=true&validateBankCode=true
{ "valid": true, "messages": [], "iban": "DE89370400440532013000",
  "bankData": { "bankCode": "37040044", "name": "Commerzbank", "bic": "COBADEFFXXX" },
  "checkResults": { "bankCode": true } }

// GET /calculate/DE/37040044/532013000
{ "valid": true, "iban": "DE89370400440532013000" }
// failure: { "valid": false, "message": "..." }
```

New (additive, non-breaking): German calculate responses gain `ibanRule` (the 6-char
field-14 token) and `requiresInstitutionSpecificRule` when rule ≥ 0002.

## 5. TDD execution plan (red → green → refactor per step)

**Phase 0 — Scaffolding (no logic)**
1. `dotnet new` solution + projects per layout above; xUnit v3; CPM; analyzers.
2. One walking-skeleton test: `GET /healthz` returns 200 via `WebApplicationFactory`. Watch it fail, make it pass.

**Phase 1 — Core validation (pure functions first)**
3. Tests for `Mod97`: known remainders, the `DE89...` golden example, lowercase, max-length IBAN, non-alphanumeric rejection. Then implement span-based mod-97.
4. Tests for `CountryRegistry`: DE=22, BE=16, IT=27, unknown country, casing. Implement registry (data table generated from ISO 13616 registry).
5. Tests for `Iban.TryParse` + `Validate`: too short (`IT96...` case from Go tests), wrong checksum, whitespace/formatting tolerance, error-message semantics matching Go (`"Cannot parse as IBAN: ..."`).
6. **Golden corpus test**: all 280 IBANs from `iban_corpus.txt` validate as true; mutation test — flipping any check digit invalidates.

**Phase 2 — German bank data + IBAN rules**
7. Tests for `BlzFileParser` against a small fixture cut from the real Merkblatt fixed-width format (fields 1, 2, 5–8 BIC/name, 9 check-digit method, 11–13 deletion/successor, 14 IBAN rule). Implement parser.
8. Tests for repository lookups: BIC by BLZ, bank name, unknown BLZ, deleted BLZ (`D` flag).
9. Tests for German calculation:
   - Rule `000000`: `DE/37040044/532013000` → `DE89370400440532013000` (left-pad to 10).
   - Rule `0001xx`: calculation refused with message.
   - Rule ≥ `0002`: warning flag set (default mode) / refused (strict mode).
   - Successor-BLZ field present → surfaced in response.
10. Generic calculation for non-DE countries (BBAN assembly per registry, e.g. the `BE/539/007547034` case and case-insensitive country code from Go tests).

**Phase 3 — HTTP API**
11. Integration tests per endpoint asserting exact JSON contract (§4), content type `application/json; charset=utf-8` (Go test parity), CORS headers, query-param toggles (`true|1`), 404/400 semantics.
12. Implement minimal API endpoints + source-gen serializer context. `GET /countries` from registry.
13. OpenAPI document generated at build; smoke test it exists.

**Phase 4 — Containerization**
14. Multi-stage Dockerfile (`sdk:10.0` build → `aspnet:10.0-noble-chiseled` runtime), non-root, embedded `blz.txt`, `HEALTHCHECK` hitting `/healthz`, port 8080. `compose.yaml` example.
15. Verification: `docker build` + `docker run` + curl the §4 examples; corpus spot-check inside container.

**Phase 5 — Data refresh + docs**
16. `just update-blz-data` task: download current public BLZ TXT from Bundesbank, replace embedded file, run tests. Document the quarterly cadence (next file: effective 2026-09-07) and the NExt-platform limitation for rules ≥ 0002 in README.
17. README: API docs, SaaS-inclusion snippet (compose + standalone), architecture notes, what is/isn't Bundesbank-rule-complete.

## 6. Verification / definition of done

- `dotnet test` green; 280-IBAN corpus passes; mutation/negative suites pass.
- `docker build && docker run` → all §4 curl examples return Go-compatible JSON.
- German calculate refuses rule-0001 BLZs and flags rule-≥0002 BLZs (verifiable with real entries from the embedded BLZ file).
- No external dependencies at runtime (self-contained: data embedded in image).

## 7. Risks & open items

- **Rules ≥ 0002 semantics are not public** without NExt registration — v1 flags, doesn't implement. If full correctness for all German banks is required later, register at routing@bundesbank.de and implement rules behind the `IIbanRule` seam.
- The public BLZ download variant must be checked for field 14 presence; if absent, fall back to TXT variant that includes it or treat all BLZs as rule-unknown (flagged), never silently wrong.
- `fourcube/goiban` upstream will be fetched during Phase 1 to cross-check error-message texts and edge-case behavior for drop-in compatibility.
