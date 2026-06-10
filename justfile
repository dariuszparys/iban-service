# Developer commands for the IBAN service

default: test

build:
    dotnet build IbanService.slnx

test:
    dotnet test IbanService.slnx

format:
    dotnet format IbanService.slnx

validate:
    dotnet build IbanService.slnx -c Release -warnaserror
    dotnet format IbanService.slnx --verify-no-changes
    dotnet test IbanService.slnx -c Release

run:
    dotnet run --project src/IbanService.Api

docker-build:
    docker build -t iban-service:latest .

docker-run: docker-build
    docker run --rm -p 8080:8080 iban-service:latest

# Refresh the embedded Bundesbank BLZ file (published quarterly: the file
# changes on the Monday after the first Saturday of Mar/Jun/Sep/Dec).
# Re-resolves the current download URL from the Bundesbank site, then runs tests.
update-blz-data:
    #!/usr/bin/env bash
    set -euo pipefail
    page="https://www.bundesbank.de/de/aufgaben/unbarer-zahlungsverkehr/serviceangebot/bankleitzahlen/download-bankleitzahlen-602592"
    path=$(curl -s "$page" | grep -oE 'href="[^"]*blob[^"]*blz-aktuell-txt-data\.txt"' | head -1 | sed 's/href="//;s/"$//')
    [ -n "$path" ] || { echo "Could not find BLZ TXT download link"; exit 1; }
    echo "Downloading https://www.bundesbank.de${path}"
    curl -sL "https://www.bundesbank.de${path}" -o src/IbanService.Api/data/blz.txt
    wc -c src/IbanService.Api/data/blz.txt
    dotnet test IbanService.slnx
