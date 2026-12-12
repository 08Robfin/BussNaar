<p align="center"><img src="assets/bus.svg" width="108" alt="En gul buss på skrå"></p>
<h1 align="center">BussNår?</h1>
<p align="center"><strong>Rekker du en kaffe til?</strong><br>
Se hvor mange minutter det er til bussen, rett ved klokka i Windows.</p>

![BussNår? med den gule bussen, ett minutt til avgang ved klokka og avgangslista i mørk modus](docs/bussnaar-cover.png)

## Kom i gang

![Oppsettet i BussNår? med lyst og mørkt utseende og seks aksentfarger](docs/bussnaar-onboarding.png)

Velg én utgave for Windows x64.

- [Liten utgave](https://github.com/08Robfin/BussNaar/releases/latest/download/BussNaar-lightweight-win-x64.exe) krever .NET 9 Desktop Runtime.
- [Frittstående utgave](https://github.com/08Robfin/BussNaar/releases/latest/download/BussNaar-standalone-win-x64.exe) har kjøremiljøet inkludert.

1. Legg EXE-filen i en fast mappe og åpne den. Hvis du har brukt Python-utgaven, avslutt den først.
2. Velg lyst eller mørkt utseende og en aksentfarge. Har du en lagret rute, kan du beholde den.
3. Søk etter stoppestedet ditt og velg linje **og retning**.
4. Gi ruten et navn, for eksempel «Hjem». Velg om appen skal starte med Windows, og trykk **Lagre**.

Lukk vinduet når du er ferdig. BussNår? fortsetter å kjøre i bakgrunnen.

## Ved klokka

![Illustrasjon av Windows-oppgavelinjen med et lilla ikon som viser fire minutter til avgang](docs/bussnaar-tray.png)

Systemstatusfeltet er området på oppgavelinjen ved siden av klokka, der du ser ikoner for blant annet nettverk og batteri. Tallet i BussNår?-ikonet viser hvor mange hele minutter det er til neste avgang for linja og retningen du har valgt. Det oppdateres også når vinduet er lukket.

Ikonet har avrundede hjørner og følger utseendet du har lagret i BussNår?. Aksentfargen gir ikonet en lys bakgrunn i lys modus og en mørkere bakgrunn i mørk modus. Høyreklikk på ikonet og velg **Rute og utseende** for å bytte farge.

### Slik får du ikonet fram ved klokka

1. Klikk på pilen **˄** ved klokka for å vise skjulte ikoner.
2. Finn **BussNår?**-ikonet med tallet på. Hold musepekeren over ikonet for å se linje og retning.
3. Hold venstre museknapp nede på ikonet, dra det ut av menyen til området ved klokka og slipp det der.

Hvis ikonet allerede ligger ved klokka, kan du klikke på det med én gang.

| Du ser | Det betyr |
| --- | --- |
| 4 | Mellom fire og fem minutter til avgang |
| 0 | Under ett minutt igjen |
| Klokkesymbol ◷ | Minst 100 minutter igjen. Hold musepekeren over ikonet eller åpne avgangslista for å se nøyaktig ventetid. |
| – | Ingen matchende avganger i svaret fra Entur |
| ! | Kunne ikke hente data. Appen prøver igjen om to minutter. |

**Klikk** for å se opptil fem avganger, oppdatere manuelt eller åpne stoppestedet på kartet. **Høyreklikk** for å endre rute og utseende eller avslutte appen helt.

**Sanntid** betyr at Entur har en oppdatert prognose. **Rutetid** er planlagt avgang. Tidene vises i PC-ens lokale tidssone. Appen ber om inntil 150 avganger i løpet av neste døgn og filtrerer på linje og destinasjon. På travle stopp kan senere avganger falle utenfor utvalget.

## Hva skjer i bakgrunnen?

Appen henter avganger fra [Entur](https://entur.no/) omtrent én gang i minuttet og teller ned lokalt. Søk og stoppested-ID sendes til Entur. Du trenger ingen konto eller API-nøkkel.

Rute og utseende lagres i `%USERPROFILE%\BussNaar\config.json`. Første gang du lagrer, oppdateres filen fra den gamle utgaven. Valget om automatisk oppstart lagres i Windows for brukeren din. Flytter du programmet, lagrer du innstillingene på nytt for å oppdatere filbanen.

## Bygg selv

Bruk Windows x64 og .NET 9 SDK. Grensesnittet er skrevet i C# med WPF. Ikonet ved klokka bruker Windows Forms NotifyIcon.

```powershell
# Liten utgave
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o dist/lite

# Frittstående utgave
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o dist

# Test gammel konfigurasjon, avgangsfilter og vinduer med eksempeldata
Set-Location dist/lite
./BussNaar.exe --check | Out-Null
$LASTEXITCODE
```

Testen skriver fire PNG-filer i gjeldende mappe og returnerer 0 ved suksess. Avslutt appen før du kjører `./BussNaar.exe --benchmark | Out-Null` for en kort måling med et offentlig teststopp i Kristiansand. Resultatet lagres i `benchmark.txt`.

Bussen kommer fra [Homepage](https://github.com/08Robfin/Homepage/blob/2266ac40e0eefcaeba0cb7f09392b46e24272fcb/public/index.html#L103). Kjør `./assets/Icon.ps1` i PowerShell på Windows for å lage ikonfilen på nytt fra SVG-en.
