# Tekster til Microsoft Store

Tekstene limes inn i Partner Center når appen sendes inn. Butikkteksten er på norsk bokmål.
Begrunnelsen og notatene til Microsofts gjennomgang er på engelsk, fordi de leses av Microsoft.

## Butikkoppføring (norsk bokmål)

**Produktnavn**

Klikkergonomi

**Kort beskrivelse**

Se hvor mange ganger du klikker, og hvor langt musen flytter seg gjennom arbeidsdagen. Tallene blir på PC-en din.

**Beskrivelse**

```text
Hvor mange ganger har du klikket i dag? De fleste vet ikke svaret.

Klikkergonomi teller museklikkene dine og måler hvor langt musepekeren flytter seg. Du ser hvilke programmer som krever flest klikk. Da vet du hvor det lønner seg å lære en hurtigtast, endre en arbeidsmåte eller ta en pause.

SLIK VIRKER DEN
• Appen legger seg som et lite ikon ved klokka og teller i bakgrunnen.
• Klikk på ikonet for å se dagens klikk, hvor mange meter musepekeren har flyttet seg, og de fem programmene med flest klikk.
• Etter 50 minutter med sammenhengende musebruk minner appen deg om en pause.

TALLENE ER BARE DINE
• Alt lagres bare på din egen PC.
• Appen leser ikke tastaturet og ser ikke hva du skriver eller klikker på.
• Appen har ingen konto og sender ingenting over internett.
• Du kan slette alle tallene fra menyen når du vil.

Appen har åpen kildekode. Den skal gjøre deg bevisst på musebruken din og er ikke medisinsk utstyr.
```

**Funksjoner**

- Teller museklikk gjennom arbeidsdagen
- Måler i meter hvor langt musepekeren flytter seg
- Viser de fem programmene med flest klikk
- Minner om pause etter 50 minutter med sammenhengende musebruk
- Lagrer alt lokalt, uten konto og uten nettverk
- Leser aldri tastaturet

**Søkeord**

ergonomi, museklikk, klikkteller, musearm, pause, arbeidshelse, mus

**Skjermbilder**

Minst ett skjermbilde av appen i bruk. Forslag:

1. Vinduet «I dag» etter en vanlig arbeidsdag, med klikk, meter og programlisten.
2. Menyen som kommer når du høyreklikker på ikonet ved klokka.
3. Pausevarselet.

**Øvrige felt**

| Felt | Verdi |
|---|---|
| Kategori | Produktivitet |
| Pris | Gratis |
| Nettsted | https://klikkergonomi.no |
| Personvernerklæring | https://klikkergonomi.no/personvern.html |
| Brukerstøtte | https://github.com/perkrdra/klikkergonomi/issues |

## Begrunnelse for runFullTrust (engelsk)

```text
Klikkergonomi is a classic Windows desktop app (.NET Framework 4.8, Windows Forms) packaged as MSIX. It needs runFullTrust because it runs as a full-trust desktop process that:

1. shows an icon in the notification area and keeps counting while its window is closed,
2. receives mouse input in the background through the Raw Input API (RegisterRawInputDevices, mouse usage only: usage page 0x01, usage 0x02),
3. reads the process name of the foreground window, so that it can show which programs received the most clicks.

The app does not read the keyboard, does not use global hooks or code injection, makes no network connections, declares no internet capability and does not need administrator rights.
```

## Notater til gjennomgangen (engelsk)

```text
Klikkergonomi counts mouse clicks and measures how far the mouse pointer travels during the working day. The user interface is in Norwegian.

How to test
1. Start the app. It has no main window at launch. It adds an icon to the notification area (a white mouse pointer on a blue square) and shows a short notification.
2. Click and move the mouse in any program for a minute.
3. Left-click the icon to open the window "I dag" (Today). It shows the number of clicks, the pointer distance in metres and the five programs with the most clicks.
4. Right-click the icon for the menu: "Vis dagen min" (show my day), "Pause måling" (pause counting), "Oppstart med Windows" (opens the Windows startup settings), "Slett alle mine data" (delete all my data) and "Avslutt" (exit).
5. After 50 minutes of continuous mouse use the app shows a notification that suggests a break.

Privacy and security
- No account, no sign-in and no network traffic.
- Stored per day, on the device only: number of clicks, pointer distance and number of clicks per program (process name only).
- Never stored or read: keystrokes, window titles, document content, web addresses, screenshots or what the user clicks on.
- The mouse is read with the Raw Input API. No global hooks.
- The app registers a startup task. The user can turn it off under Settings > Apps > Startup.
- The source code is open: https://github.com/perkrdra/klikkergonomi/tree/main/app
- Technical description: https://klikkergonomi.no/it.html
```
