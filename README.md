# iban-service

Self-contained, dockerized IBAN validation and calculation service.
A C# / .NET 10 migration of [goiban-service](https://github.com/fourcube/goiban-service)
(openiban.com) with a drop-in compatible JSON API, cross-checked against the
[Deutsche Bundesbank IBAN rules](https://www.bundesbank.de/de/aufgaben/unbarer-zahlungsverkehr/serviceangebot/iban-regeln).

- Validates IBANs for 90+ countries (ISO 13616 length + ISO 7064 mod-97 checksum)
- Calculates IBANs from country code + bank code + account number
- German bank registry embedded from the official Bundesbank Bankleitzahlendatei
  (BIC lookup, bank name, bank-code validation) — no external dependencies at runtime
- Bundesbank IBAN-rule aware (see [IBAN rules](#bundesbank-iban-rules))

## Run it

```bash
docker build -t iban-service .
docker run --rm -p 8080:8080 iban-service
```

Or include it in any SaaS compose stack:

```yaml
services:
  iban-service:
    image: iban-service:latest
    ports: ["8080:8080"]
```

## API

OpenAPI document: `GET /openapi/v1.json`. In development the
[Scalar](https://github.com/scalar/scalar) interactive API reference is served
at `/scalar` (enable it in a container with `ASPNETCORE_ENVIRONMENT=Development`).
All responses are
`application/json; charset=utf-8` with permissive CORS, HTTP 200 for
business-level failures (Go-service parity).

### `GET /validate/{iban}`

Bank-code validation and BIC lookup (German bank codes) are **on by default**,
matching what the openiban.com UI shows; pass `validateBankCode=0` / `getBIC=0`
to disable. (The raw Go API defaulted both to off — this is the one deliberate
default change.)

```bash
curl "localhost:8080/validate/DE29100100100987654321"
```

```json
{
  "valid": true,
  "messages": ["Bank code valid: 10010010"],
  "iban": "DE29100100100987654321",
  "bankData": {
    "bankCode": "10010010",
    "name": "Postbank Ndl der Deutsche Bank",
    "zip": "10559",
    "city": "Berlin",
    "bic": "PBNKDEFFXXX"
  },
  "checkResults": { "bankCode": true }
}
```

### `GET /calculate/{countryCode}/{bankCode}/{accountNumber}`

```bash
curl "localhost:8080/calculate/DE/37040044/532013000"
# {"valid":true,"iban":"DE89370400440532013000"}
```

Account numbers are left-padded with zeros to the country's BBAN length; bank
codes are padded for DE/AT/BE/CH/LI/LU/NL. Errors return
`{"valid":false,"message":"..."}`.

### `GET /v2/calculate/{countryCode}/{bankCode}/{accountNumber}`

Calculates, then validates and enriches the result; same query parameters and
response shape as `/validate`, but `validateBankCode` and `getBIC` **default to
true** (Go-service parity) — pass `=0` to disable them.

### `GET /countries`

Country-name → ISO-code map. `GET /healthz` returns 200 when ready.

## Bundesbank IBAN rules

The standard German calculation (`DE` + check digits + 8-digit BLZ + zero-padded
10-digit account) is **Bundesbank rule 0000** and is wrong for ~60 institutions
that define their own mappings (account substitution, successor bank codes,
excluded ranges). This service handles what the original Go service ignored:

| Rule (field 14 of the BLZ file) | Behavior |
|---|---|
| `0000xx` (standard) | Standard calculation |
| `0001xx` (no IBAN allowed) | Calculation refused with an explicit message |
| `>= 0002` (institution-specific) | Lenient mode (default): standard calculation plus `"ibanRule"` and `"requiresInstitutionSpecificRule": true` in the response. Strict mode: refused |

Set `IbanRules__Mode=Strict` to refuse instead of flag.

**Data caveat:** the freely downloadable BLZ file does not carry field 14; the
extended file requires registration on the Bundesbank NExt platform
(routing@bundesbank.de). With the public file the service cannot see rule
assignments and behaves like rule 0000 for all bank codes — identical to the
original Go service, but the rule machinery activates automatically if you swap
in the extended file. The rule semantics for rules ≥ 0002 are intentionally not
implemented; implementing them requires the non-public NExt rule catalog (the
`IbanCalculator` rule handling is the extension seam).

**Commerzbank BIC (rule 0013):** like the Go original, BIC lookups for German
bank codes matching `xxx400xx` (Commerzbank) return the SEPA head-office BIC
`COBADEFFXXX` instead of the per-branch BIC recorded in the Bankleitzahlendatei,
per the BIC clause of Bundesbank IBAN rule 0013.

Also not ported: the Prüfziffernberechnungsmethoden (account-number check-digit
methods 00–E4, field 9) — same scope as the Go service, which never validated
account numbers either. The parsed `CheckDigitMethod` is available on every
`BankRecord` if you want to build on it.

## Data refresh

The Bundesbank publishes the Bankleitzahlendatei quarterly (effective the Monday
after the first Saturday of March/June/September/December). The embedded file is
valid 2026-06-08 → 2026-09-06; the next file is expected in August 2026.

```bash
just update-blz-data   # downloads the current file and runs the test suite
```

## Development

.NET 10 SDK required. TDD all the way down: 647 tests including the 279-IBAN
golden corpus migrated from the Go service, mutation tests (every corpus IBAN
with a flipped check digit must fail), the full 13,806-record Bundesbank file
parse, and exact-JSON contract tests against the Go response shapes.

```bash
just test        # run all tests
just validate    # release build -warnaserror + format check + tests
just run         # local API on http://localhost:5000
```

Layout: `src/IbanService.Core` (pure domain: parsing, mod-97, country registry,
BLZ file parser, calculator, validation pipeline), `src/IbanService.Api`
(minimal-API host + JSON contracts), `tests/` (unit + integration).
