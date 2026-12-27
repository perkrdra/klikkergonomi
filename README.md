# Klikkergonomi

Norsk nettside om musevaner og en planlagt Windows-app. Ingen rammeverk eller avhengigheter kreves for nettsiden.

## Design

Designet følger Googles Material Design 3. Reglene står i [DESIGN.md](DESIGN.md).

## Lokalt

Kjør `python3 -m http.server 3000 --directory public` og åpne http://localhost:3000.

## Hosting

Nettsidens filer ligger i `public/`. `cloudflare/worker.mjs` leverer sidens filer som tekstmoduler og skriften som datamodul, med sikkerhetsheadere, og `cloudflare/metadata.json` angir kompatibilitetsdato og observability. Ved API-publisering sendes Worker-filen som JavaScript-modul, og filene fra `public/` som `text/plain`-moduler med sine originale filnavn. Dette krever ingen pakkeavhengigheter.

Cloudflare Worker: `klikkergonomi`. Produksjonsadresse: https://klikkergonomi.perkrdra.workers.dev. GitHub Actions-oppsettet er inkludert; automatisk publisering aktiveres når variablene og tokenet beskrevet nedenfor er lagt inn.

## Windows-appen

Kildekoden ligger i `app/Klikkergonomi.cs`, én C#-fil for .NET Framework 4.8 (innebygd i Windows).

- Teller museklikk, hvor langt musepekeren beveger seg (i meter) og klikk per program.
- Minner om pause etter 50 minutter med sammenhengende musebruk.
- Leser musen med Windows Raw Input. Ingen hooks, ingen tastatur, ingen nettverk.
- Lagrer bare lokalt, én liten tekstfil per dag. Brukeren kan slette alt fra menyen.

Bygg exe: `./app/build.ps1`. Bygg Store-pakke (MSIX): `./app/package.ps1`, som krever Windows SDK.
GitHub Actions (`.github/workflows/app.yml`) bygger MSIX-pakken ved hver endring i `app/`.

Til Microsoft Store: legg Partner Center-verdiene under Product identity inn som repo-variablene
`MSIX_IDENTITY_NAME`, `MSIX_PUBLISHER` og `MSIX_PUBLISHER_DISPLAY_NAME`, og last opp pakken fra Actions.
Personvernerklæring: https://klikkergonomi.no/personvern.html. Teknisk side for IT: https://klikkergonomi.no/it.html.
Tekstene til butikkoppføringen og Microsofts gjennomgang ligger i [app/STORE.md](app/STORE.md).

Usignerte exe-filer kan bli stoppet av Windows (Smart App Control). Store-pakken signeres av Microsoft.
## Kontroll og automatisk publisering

Kjør `npm test` med Node.js 22 eller nyere. Ingen npm-installasjon er nødvendig.
GitHub Actions kjører kontrollene ved pull requests og endringer på `main`.
Etter bestått kontroll kan hovedgrenen publiseres med `scripts/deploy.mjs`.

Automatisk publisering krever følgende i GitHub → Settings → Secrets and variables → Actions:

- Variabel `CLOUDFLARE_ACCOUNT_ID`: Cloudflare-kontoens ID.
- Hemmelighet `CLOUDFLARE_API_TOKEN`: et token med Workers Scripts Write for riktig konto.
- Variabel `CLOUDFLARE_DEPLOY_ENABLED`: sett til `true` når tokenet er lagt inn.

Inntil dette er satt opp, kjører kontrollene, mens publisering hoppes over. Tokenet skal aldri legges i kode eller sendes i chat. Workflowen endrer ikke DNS eller domenekoblinger.

## GitHub Pages og eget domene

GitHub Pages publiserer fra `main` → `/`, med custom domain `klikkergonomi.no`.
Rotfilen `index.html` genereres fra `public/index.html` med `npm run build:pages` og sjekkes inn. Kjør dette etter endringer i HTML. `npm test` kontrollerer at filene er synkronisert. `.nojekyll` gjør at Pages leverer filene direkte.

Domenet bruker fire A-poster til GitHub Pages og `www` → `perkrdra.github.io`, alle DNS only. Den eksisterende Cloudflare Worker-adressen er et separat alternativ; Cloudflare-publisering oppdaterer ikke GitHub Pages.
