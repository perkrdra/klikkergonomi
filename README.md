# Klikkergonomi

Norsk nettside om musevaner og en planlagt Windows-app. Ingen rammeverk eller avhengigheter kreves for nettsiden.

## Lokalt

Kjør `python3 -m http.server 3000 --directory public` og åpne http://localhost:3000.

## Hosting

Nettsidens filer ligger i `public/`. `cloudflare/worker.mjs` leverer de tre filene som tekstmoduler med sikkerhetsheadere, og `cloudflare/metadata.json` angir kompatibilitetsdato og observability. Ved API-publisering sendes Worker-filen som JavaScript-modul, og filene fra `public/` som `text/plain`-moduler med sine originale filnavn. Dette krever ingen pakkeavhengigheter.

Cloudflare Worker: `klikkergonomi`. Produksjonsadresse: https://klikkergonomi.perkrdra.workers.dev. GitHub Actions-oppsettet er inkludert; automatisk publisering aktiveres når variablene og tokenet beskrevet nedenfor er lagt inn.

## Demo

Demoen teller museknapptrykk og summerer avstand mellom musepekerens posisjoner i målefeltet. Den starter bare ved aktiv handling og sender eller lagrer ingen data. Avstand er CSS-skjermpiksler, ikke meter. Berøring teller ikke som museaktivitet.

## Windows-app (planlagt)

En separat app må bruke Windows-input for å måle på tvers av programmer. Fysisk avstand må anslås fra rå musedata med brukerens kalibrering; skjermpiksler gir ikke fysisk museavstand. Daglige summer, start/pause, datolagring lokalt og tydelig sletting bør inngå i første versjon. Appen er foreløpig ikke implementert. Nettsiden har derfor ingen nedlastingsknapp.

## Programoversikt

Nettsiden viser en sorterbar illustrasjon med fiktive klikk- og metertall per program. Reell Windows-registrering per aktivt program er planlagt, ikke implementert. Aktivitet er ingen helsescore. Helseinnholdet lenker til HSE og OSHA og beskriver mulige belastningsplager og generelle tiltak uten behandlingsløfter.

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
