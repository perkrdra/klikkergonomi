# Design

All design på klikkergonomi.no følger Googles Material Design 3 (M3), https://m3.material.io.
Er noe ikke dekket her, gjelder M3s egne retningslinjer.

Alle verdier ligger som M3-navngitte variabler (`--md-sys-…`) øverst i `public/style.css`.
Bruk variablene. Skriv ikke inn farger, skriftstørrelser eller hjørneradier direkte i reglene.

## Prinsipper

- Én overskrift per del, og én hovedhandling per skjermbilde.
- Ingen kursiv, ingen dekor og ingenting som konkurrerer med teksten om oppmerksomheten.
- Innholdet skal kunne leses og brukes med tastatur, og siden skal ikke hente noe fra andre nettsteder.

## Farger

Fargerollene er regnet ut med Googles `material-color-utilities` fra nettstedets fire farger.

| Nettstedets farge | M3-rolle | Brukes til |
|---|---|---|
| `#3368A0` | `primary` | Fylte knapper, lenker, tekstknapper |
| `#66A3BF` | Kilde for `secondary` (`#22657F`) og `secondary-container` (`#BEE9FF`) | Tonede knapper, fokusmarkering |
| `#C8DFDB` | `tertiary-container` | Fremhevede tall i kort |
| `#F2EFE7` | `surface-container` | Sidens bakgrunn |

- Kort ligger på `surface` (`#FCF9F1`), som er lysere enn bakgrunnen.
- Tekst er `on-surface`. Sekundær tekst er `on-surface-variant`.
- Skillelinjer og rammer er `outline-variant`.
- Tekst på en farget flate bruker alltid flatens `on-`farge, for eksempel `on-primary` på `primary`.
- `#66A3BF` er for lys til tekst og brukes ikke direkte.

## Skrift

Roboto, lagret på siden selv i `public/fonts/`. Bare størrelsene i M3s skala brukes.

| Rolle | Størrelse/linjehøyde | Brukes til |
|---|---|---|
| `display-large`, `-medium`, `-small` | 57/64, 45/52, 36/44 | Sidens hovedoverskrift (fra 840, fra 600, under 600) |
| `headline-medium`, `-small` | 28/36, 24/32 | Overskriften i hver del |
| `title-large` | 22/28 | Ingress og logo |
| `title-medium` | 16/24, halvfet | Ledetekster i lister |
| `body-large` | 16/24 | Brødtekst |
| `body-medium` | 14/20 | Liten tekst og bunnlinje |
| `label-large` | 14/20, halvfet | Knapper og menylenker |

Brødtekst skal ikke være bredere enn 600 px.

## Form, avstand og oppsett

- Hjørner: 12 på kort (`medium`), 4 på små merker (`extra-small`), helt runde knapper (`full`).
- Avstander går i trinn på 8 (4 for små justeringer).
- Marg: 16 under 600 px, 24 fra 600 px. Fra 840 px brukes to kolonner.
- Alt som kan trykkes, har en treffflate på minst 48 × 48.

## Komponenter

- **Topplinje:** 64 høy og festet øverst. Den får flaten `surface-container-highest` når siden er scrollet. Logoen er klikkikonet fra `public/favicon.svg` i 32 × 32 foran navnet.
- **Knapper:** 40 høye. Fylt knapp for hovedhandlingen, tonet knapp for den sekundære og tekstknapper i menyen.
- **Kort:** kort med ramme (`outline-variant`) uten skygge.
- **Lister:** rader på minst 48, skilt med skillelinjer.
- **Skillelinjer:** 1 tykke, i `outline-variant`.

## Tilstander og bevegelse

- Pekeren over: et lag på 8 % av innholdets farge. Trykk: 10 %.
- Fokus: 3 tykk ring i `secondary`, 2 utenfor elementet.
- Overganger varer 200 ms med M3s standardkurve og slås av for dem som har bedt om mindre bevegelse.
