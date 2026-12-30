<!--
Vorlage für jede PR-Beschreibung. Jeden Abschnitt ausfüllen; trifft er nicht zu, steht dort "keine" (nicht löschen),
damit man auf einen Blick sieht, dass daran gedacht wurde. Die Fakten für "Technische Änderungen" liefert
./scripts/pr-facts.sh; Hinweise stehen in .claude/skills/pr-description/SKILL.md.
Kommentare wie dieser werden nicht angezeigt und können stehen bleiben oder gelöscht werden.
-->

Gestapelt auf #<Nr> (nur bei gestapelten PRs, sonst Zeile löschen)

## Was und warum

<!-- Fachliche Beschreibung: Problem oder Anlass, Lösung, sichtbare Verhaltensänderung. Issue verlinken (Setzt #<Nr> um). -->

## Technische Änderungen

### Handler

<!-- Nur neue (und entfernte) Handler. CommandHandler mit den Domain Events, in denen sie enden. -->

| Handler | Art | Bounded Context | Ergebnis (Domain Events) |
|---|---|---|---|
| `…CommandHandler` | Command | … | `…Event` |
| `…QueryHandler` | Query | … | – |
| `…EventHandler` | Event | … | – (Projektion/Reaktion: …) |

### Domain Events

<!-- Neue Events, außerdem geänderte (neue Felder, umbenannt, entfernt). Wer reagiert darauf? -->

| Event | Aggregat / Stream | Neu oder geändert | Verarbeitet von |
|---|---|---|---|
| `…Event` | `…` | neu | `…EventHandler` |

### Integration Events

<!-- Neue, geänderte und entfernte Verträge zwischen den Bounded Contexts, je Event eine Zeile mit Version. Bricht es einen Consumer? -->

| Event (mit Version) | Publisher | Consumer | Änderung | Details |
|---|---|---|---|---|
| `….….v1` | … | … | neu | … |

### API

<!-- Konkrete Endpunkte: neu, geändert (was genau: Status, Parameter, Felder), entfernt. Bricht es bestehende Clients? -->

| Endpunkt | Änderung | Details |
|---|---|---|
| `POST /api/…` | neu | … |
| `GET /api/…` | geändert | … |

### Datenbank (MongoDB)

<!-- Collections, Indizes, Form gespeicherter Dokumente und Events. Muss bestehende Daten migriert werden? -->

| Collection | Änderung | Details |
|---|---|---|
| `…_events` | … | … |
| `…_readmodels` | … | … |

Migration bestehender Daten: <!-- nicht nötig / nötig: … --> 

## Bewusst nicht enthalten

<!-- Was nicht Teil dieser PR ist, und warum. -->

## Tests

<!-- Was wurde ausgeführt und mit welchem Ergebnis (dotnet build/test, Mutation Score, npm run lint/build, manuell). Nichts behaupten, was nicht gelaufen ist. -->
