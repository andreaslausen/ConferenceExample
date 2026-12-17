# Gap-Analyse: Vollständige Konferenzplanung

Stand: 16.12.2026 · ursprünglich geprüft auf `main` (kein Code geändert) per Durchklicken im Browser (Desktop, 1280 px)
und ergänzend per direktem API-Aufruf (`curl`) für Validierungen, die das UI nicht auslöst.
**Aktualisiert nach Umsetzung von G-01** (Zeitslots im Zeitplan-Editor), **G-02** (Inhalte der Einreichung für den Organizer), **G-03** (Entscheidung, Zeit und Raum für Owner und Co-Speaker, Hinweis auf Neuigkeiten in der Anwendung; ohne E-Mail-Versand), **G-04** (Programm erst nach der Veröffentlichung öffentlich), **G-05** (Validierung der Planung), **G-06** (Tag im öffentlichen Programm), **G-07** (Talk ausplanen), **G-08** (Sperre nach der Veröffentlichung), **G-09** (Organizer-Registrierung nur mit Einladungscode, teilweise), **G-10** (reichhaltigeres öffentliches Programm, teilweise), **G-11** (Einreichung nach Ende des Call for Speakers), **G-12** (Konferenz-Stammdaten und Call for Speakers, teilweise), **G-13** (Eingabevalidierung im Backend), **G-14** (Räume und Talk-Typen bearbeiten, teilweise), **G-15** (Konferenz bis zur Veröffentlichung korrigierbar), **G-16** (interne Bewertung und Warteliste, teilweise), **G-17** (Speaker-Daten minimal), **G-18** (deutsche Fehlertexte im UI), **G-19** (Rücksprung nach der Anmeldung), **G-20** (keine Konsolenfehler für Speaker ohne Profil), **G-21** (Rückfrage und Begründung bei Entscheidungen, teilweise) **und G-22** (einheitliche Datumsfelder); die übrigen Befunde sind unverändert.

## Ziel

Ein Organizer erstellt eine Konferenz inkl. allem Nötigen, Speaker reichen Vorträge ein, der Organizer nimmt sie an
oder lehnt sie ab, anschließend werden Zeit- und Raumplan erstellt und das Konferenzprogramm wird veröffentlicht.

## Gesamtergebnis

**Ursprünglich war das Ziel mit dem UI allein nicht erreichbar:** Im Zeitplan-Editor gab es keine Möglichkeit,
Zeitslots anzulegen (G-01), die ersten Slots mussten per API gesetzt werden. **Dieser Blocker ist behoben** (siehe G-01).
Damit ist der Ablauf von der Konferenzanlage bis zum veröffentlichten Programm im UI durchgängig bedienbar. Die nachfolgenden
Lücken bleiben aber bestehen. Der Gesamtablauf wurde nach der Umsetzung nicht komplett neu durchgespielt; geprüft wurden Anlegen,
Entfernen, Neuladen und Drag & Drop im Editor.

Neben dem früheren Blocker gibt es mehrere Lücken, die einen produktiven Ablauf gefährden. Das öffentliche Programm zeigt bei mehrtägigen Konferenzen seit G-06 den Tag (Reiter je Tag). Die Planung wird seit G-05 validiert, ein eingeplanter Talk
lässt sich seit G-07 wieder ausplanen, und ein veröffentlichtes Programm wird seit G-08 gegen Änderungen gesperrt, die es inkonsistent machen würden. Das öffentliche Programm zeigt seit G-10 Talk-Typ, Tags und Abstract, lässt sich filtern und als Kalender herunterladen. Beim Einreichen werden seit G-11 nur Konferenzen mit geöffnetem Call for Speakers angeboten, eine Ablehnung wird sofort und auf Deutsch gemeldet, und ein Speaker kann eine Einreichung zurückziehen. Seit G-12 hat eine Konferenz optional Beschreibung, Webseite, Hinweise für Speaker und eine Einreichungsfrist, und der Organizer erfährt vor dem Öffnen des Call for Speakers, was noch fehlt. Seit G-13 lehnt das Backend unsinnige Eingaben ab (Talk-Typ-Dauer, leerer Talk-Titel, Konferenzdatum und Einreichungsfrist in der Vergangenheit, doppelter Konferenzname, schwaches Passwort, ungültige E-Mail-Adresse), und das UI prüft dieselben Regeln vorab. Seit G-14 lassen sich Räume umbenennen und mit einer Kapazität versehen und Talk-Typen umbenennen und in der Dauer ändern; das UI zeigt, welche Räume in Benutzung sind. Seit G-15 lassen sich Name, Datum, Ort und die Angaben zum Call for Speakers auch nach dem Öffnen und Schließen des Call for Speakers korrigieren, bis das Programm veröffentlicht ist. Seit G-03 sehen auch Co-Speaker die Einreichungen ihres Talks, und eine Zahl neben „Meine Talks“ weist Speaker auf neue Entscheidungen und Zeitplan-Änderungen hin. Seit G-21 fragt das UI beim Ablehnen (und beim Wiederannehmen eines abgelehnten Talks) nach, und der Organizer kann beim Ablehnen eine Begründung angeben, die der Speaker sieht. Seit G-16 kann der Organizer Einreichungen intern mit 1 bis 5 Sternen und einem Kommentar bewerten (nur für Organizer sichtbar, in der Liste filter- und sortierbar) und eine Einreichung auf die Warteliste setzen, die der Speaker als „Warteliste“ sieht. Seit G-09 braucht die Registrierung als Organizer einen Einladungscode, den der Betreiber des Servers konfiguriert; Speaker registrieren sich weiterhin frei. Seit G-18 zeigt das UI Fehlermeldungen des Backends durchgehend auf Deutsch (zentrale Abbildung, stabile `errorCode`s für die Fälle, die das UI unterscheiden muss). Seit G-19 führt die Anmeldung (und die Registrierung) zur ursprünglich aufgerufenen Seite zurück, und die Seite „Kein Zugriff“ bietet einen Weg zur eigenen Startseite und zum Kontowechsel. Seit G-20 erzeugt ein Speaker ohne Profil keine Fehler mehr in der Browser-Konsole. Seit G-17 kann ein Speaker im Profil Firma, Website und bis zu drei weitere Links angeben, ein Talk hat optional Sprache, Level und Hinweise an den Organizer (der Organizer sieht alles im Detail-Sheet, das öffentliche Programm zeigt Sprache und Level, nie die Hinweise), und ein Co-Speaker wird nicht mehr eingetragen, sondern eingeladen und zählt erst, wenn er zugestimmt hat. Seit G-22 erfasst das UI Beginn und Ende einer Konferenz beim Anlegen und Bearbeiten gleich als Kalendertage und zeigt sie überall gleich an, unabhängig von der Zeitzone des Browsers.
Ein veröffentlichtes Programm lässt sich dadurch aber auch nicht mehr korrigieren; eine Rücknahme der Veröffentlichung gibt es bewusst nicht (siehe „Bewusst nicht Teil von G-08“).

## Status je Prozessschritt

| # | Schritt | Status | Kurzbefund |
|---|---------|--------|-----------|
| 1 | Registrieren / Anmelden (Organizer, Speaker) | ✅ mit Einschränkung | Registrierung als Organizer nur mit Einladungscode, eine Freigabe durch Administratoren oder einen Rollenwechsel gibt es nicht (G-09 teilweise behoben); E-Mail-Format und Passwortregeln werden geprüft (G-13 behoben) |
| 2 | Konferenz anlegen (Name, Datum, Ort, Adresse) | ✅ | Beginn und Ende sind beim Anlegen und Bearbeiten reine Datumsfelder, überall gleich angezeigt (G-22 behoben); Bis zur Veröffentlichung korrigierbar, auch nach dem Öffnen des Call for Speakers (G-15 behoben); Beschreibung, Webseite, Hinweise für Speaker und Einreichungsfrist optional (G-12 teilweise behoben); kein Logo; Datum in der Vergangenheit und doppelter Name werden abgelehnt (G-13 behoben) |
| 3 | Talk-Typen definieren | ✅ | Anlegen, ändern (Name, Dauer) und löschen, solange die Konferenz ein Entwurf ist (G-14 behoben); Dauer 1 bis 720 Minuten (G-13 behoben) |
| 4 | Räume anlegen | ✅ | Name und optionale Kapazität, bearbeitbar bis zur Veröffentlichung; Räume in Benutzung sind im UI gekennzeichnet (G-14 teilweise behoben) |
| 5 | Call for Speakers öffnen | ✅ | UI prüft vorab dieselben Voraussetzungen wie das Backend und nennt, was fehlt; optionale Einreichungsfrist (G-12 teilweise behoben) |
| 6 | Speaker: Profil anlegen | ✅ | Name und Biografie, optional Firma, Website und bis zu drei weitere Links; kein Foto (G-17 behoben) |
| 7 | Speaker: Talk anlegen, bei Konferenz einreichen | ✅ | Nur Konferenzen mit geöffnetem Call for Speakers wählbar, Ablehnung sofort und auf Deutsch, Einreichung zurückziehbar (G-11 behoben) |
| 8 | Speaker: Co-Speaker einladen | ✅ mit Einschränkung | Der Owner lädt ein, der Eingeladene nimmt in „Meine Talks“ an oder lehnt ab (G-17 behoben); erst wer zugestimmt hat, erscheint im Programm, wenn das vor dem Einreichen geschah; später Zugestimmte erreichen eine bestehende Einreichung nicht (G-10 teilweise behoben) |
| 9 | Organizer: Einreichungen prüfen | ✅ | Inhalte im Detail-Sheet sichtbar (G-02 behoben), interne Bewertung (1–5 Sterne) und Kommentar, Liste nach Bewertung filter- und sortierbar (G-16 teilweise behoben); ein Organizer pro Konferenz, kein Review-Team |
| 10 | Organizer: annehmen / ablehnen | ✅ mit Einschränkung | Ablehnen mit Rückfrage und optionaler Begründung (G-21 teilweise behoben), zusätzlich Warteliste (G-16 teilweise behoben); der Speaker sieht die Entscheidung als Neuigkeit in der Anwendung, eine Mail gibt es nicht (G-03 behoben) |
| 11 | Speaker sieht Entscheidung | ✅ mit Einschränkung | Status (auch „Warteliste“) in „Meine Talks“, Zeit, Raum und Begründung einer Ablehnung auf der Detailseite (G-03 behoben, G-21 und G-16 teilweise behoben); Owner und Co-Speaker sehen dasselbe, Zahl neben „Meine Talks“ bei Neuigkeiten, keine Mail |
| 12 | Zeitplan erstellen | ✅ mit Einschränkung | Slots anlegbar (G-01 behoben), Doppelbelegung, falsche Tage und zu kurze Slots werden abgelehnt (G-05 behoben), Talk lässt sich wieder ausplanen (G-07 behoben), Tag im Editor und im Programm sichtbar (G-06 behoben) |
| 13 | Programm veröffentlichen | ✅ | Statuswechsel korrekt abgesichert; das Programm wird erst mit der Veröffentlichung öffentlich (G-04 behoben) |
| 14 | Öffentliches Programm ansehen | ✅ mit Einschränkung | Talk-Typ, Tags, Abstract, Filter und Kalenderexport (.ics), Kopfzeile am Smartphone behoben (G-10 teilweise behoben); Sprache und Level des Talks (G-17); keine Speaker-Profile, Merkliste, PDF |
| 15 | Änderungen nach Veröffentlichung | ✅ mit Einschränkung | Entscheidungen, Zeitplan, Räume in Benutzung, angenommene Talks und die Stammdaten der Konferenz sind gesperrt (G-08, G-15 behoben); eine gezielte Korrektur des veröffentlichten Programms gibt es nicht |

## Lücken

Schweregrade: **Blocker** = Ziel nicht erreichbar · **Hoch** = Ablauf unvollständig oder fehleranfällig ·
**Mittel** = deutlich spürbare Lücke · **Niedrig** = Politur.

### Blocker

**G-01 · Zeitslots können im UI nicht angelegt werden — ✅ behoben (16.12.2026)**
Der Zeitplan-Editor (`OrganizerSchedulePage.tsx`, `buildTimeSlots`) leitet die Zeilen des Rasters ausschließlich aus
Talks ab, die bereits einen Slot haben. Bei einer neuen Konferenz ist das Raster daher leer: Es erscheint nur die Liste
„Nicht eingeplant“ (Screenshot `25-zeitplan-leer.png`). Weder Tage, Startzeiten, Slotlängen noch Pausen lassen sich
anlegen. Talks lassen sich nur zwischen bereits existierenden Zellen verschieben.
Workaround im Test: `PUT /api/Conferences/{id}/talks/{talkId}/schedule` mit `start`/`end`, dann `.../room`.
Empfehlung: Slot-Verwaltung im Zeitplan (Tage der Konferenz, Slot hinzufügen mit Beginn/Dauer, optional Raster aus
Talk-Typ-Dauer erzeugen, Pausen/Rahmenprogramm).

**Umsetzung:** Zeitslots sind jetzt ein eigenes Konzept der Konferenz (Domain: `TimeSlot`, Events `TimeSlotAddedEvent` /
`TimeSlotRemovedEvent`, Read Model `timeSlots`). Neue Endpunkte für Organizer: `GET`/`POST /api/Conferences/{id}/time-slots` und
`DELETE /api/Conferences/{conferenceId}/time-slots/{timeSlotId}`. Der Editor (`OrganizerSchedulePage.tsx`) hat das Formular
„Zeitslot hinzufügen“ (Tag, Von, Bis), schlägt den jeweils nächsten Slot gleicher Länge vor und bietet „Entfernen“ für Slots ohne
Talk. Das Raster besteht aus den definierten Slots plus den Slots, in die bereits Talks eingeplant sind (bestehende Daten
bleiben sichtbar). Regeln im Backend: Ende nach Beginn (sonst `409`), derselbe Zeitraum nur einmal (`409`), Slot mit eingeplantem
Talk nicht entfernbar (`409`), fremde Konferenzen `404`. Tests: Domain-Unit-Tests (Mutation-Score 100 %), 7 Gherkin-Szenarien
(`ConferenceTimeSlots.feature`).

**Bewusst nicht Teil von G-01** (bleibt bei den jeweiligen Findings): Prüfung gegen Konferenztage und Talk-Typ-Dauer (seit G-05 behoben), Tag im öffentlichen Programm (seit G-06 behoben), Sperre nach Veröffentlichung (seit G-08 behoben), Pausen und Rahmenprogramm,
Raster aus Talk-Typ-Dauer erzeugen, Umbenennen/Verschieben bestehender Slots.

### Hoch

**G-02 · Organizer sieht bei der Entscheidung keine Talk-Inhalte — ✅ behoben (16.12.2026)**
Die Einreichungsliste zeigt nur Titel, Hauptspeaker und Status (Screenshot `22-einreichungen-uebersicht.png`). Abstract,
Tags, gewählter Talk-Typ, Speaker-Biografie und Co-Speaker sind nicht erreichbar, der Titel ist nicht klickbar. Eine
inhaltliche Auswahl ist so nicht möglich. Außerdem erscheint der Status „Submitted“ englisch, während „Angenommen“ und
„Abgelehnt“ deutsch sind.

**Korrektur des Befunds:** Die Seite (`OrganizerProposalsPage.tsx`) hatte bereits ein Detail-Sheet mit Abstract, Tags und
Namen; es öffnete sich aber nur über einen Klick auf die Zeile, ohne sichtbaren Hinweis (der Titel war kein Link). Es fehlten
Talk-Typ und Biografien. Ursache für den englischen Status: Das Frontend kannte `Pending`, das Backend liefert `Submitted`.
Dadurch fand auch der Reiter „Ausstehend“ nie eine Einreichung.

**Umsetzung:** `GET /api/Conferences/{id}/talks` liefert zusätzlich `speakerBiography`, `talkTypeName` und je Co-Speaker
`biography` (Stand zum Zeitpunkt der Einreichung, Talk-Typ-Name aus der Konferenz; leer, wenn der Talk-Typ inzwischen entfernt
wurde). Auf der Seite ist der Titel ein Button, der das Detail-Sheet öffnet; das Sheet zeigt Talk-Typ, Speaker und Co-Speaker mit
Biografie, Status, Tags und Abstract. Der Status „Submitted“ heißt jetzt „Ausstehend“, der gleichnamige Reiter filtert korrekt.
Test: Gherkin-Szenario „The organizer sees what the speaker submitted“ (`ConferenceQueries.feature`).

**Bewusst nicht Teil von G-02:** Bewertungen/Kommentare (seit G-16 für den Organizer behoben) und weitere Reviewer (G-16, bewusst nicht Teil), Begründung und Rückfrage bei Entscheidungen
(G-21, inzwischen teilweise behoben), Speaker-Daten wie Foto oder Firma (G-17, seit G-17 ist die Firma behoben, das Foto bewusst nicht).

**G-03 · Speaker werden nicht informiert — ✅ behoben (17.12.2026; ohne E-Mail)**
Es gibt keine E-Mail- oder sonstige Benachrichtigung bei Annahme oder Ablehnung (im Backend existiert kein Mailversand).
In „Meine Talks“ steht nur „1 Einreichung“ (Screenshot `31-meine-talks-nach-entscheidung.png`); die Entscheidung sieht man
erst auf der Detailseite des Talks (`33-talk-angenommen-speaker-sicht.png`). Zeit und Raum des eigenen Talks sieht der Speaker
nirgends außer im öffentlichen Programm.

**Umsetzung:** Das Talk-BC projiziert jetzt zusätzlich die Planungs-Events der Konferenz (`TalkScheduledEvent`,
`TalkAssignedToRoomEvent`) in sein Einreichungs-Read-Model (`TalkSubmissionDocument`: `SlotStart`, `SlotEnd`, `RoomName`; ein
Versionsstempel schützt vor doppelt oder verspätet zugestellten Events). `GET /api/Talks/{id}/submissions` liefert dazu
`slotStart`, `slotEnd` und `roomName`. `GET /api/Talks/my-talks` liefert je Talk die Liste `submissions` (Konferenzname, Status,
Zeit, Raum); sie ist, wie der Einreichungsverlauf, nur für den Owner gefüllt, nicht für Co-Speaker. „Meine Talks“ zeigt je
Konferenz ein Status-Badge, die Detailseite bei angenommenen, eingeplanten Talks Tag, Uhrzeit und Raum. Die Badge-Komponente
ist als `SubmissionStatusBadge` geteilt. Tests: Gherkin-Feature `TalkDecision.feature` (4 Szenarien, DB und API) und Domain-Unit-Test
für das Read Model.

**Umsetzung, zweiter Teil (17.12.2026):** *Co-Speaker.* `GET /api/Talks/my-talks` füllt `submissions` jetzt für Owner und Co-Speaker,
und `GET /api/Talks/{id}/submissions` liefert die Einreichungen auch dem Co-Speaker des Talks (bisher nur dem Owner; ein Speaker, der
weder Owner noch Co-Speaker ist, bekommt weiterhin `404`). Rückzug, Einreichen und Bearbeiten bleiben dem Owner vorbehalten (`403` für
den Co-Speaker, unverändert). Die Seiten „Meine Talks“ und die Talk-Detailseite brauchten dafür keine Änderung.
*Hinweis auf Neuigkeiten.* Das Einreichungs-Read-Model (`TalkSubmissionDocument`) merkt sich, wann die Entscheidung
(`DecisionChangedAt`, gesetzt vom Status-Updater bei Annahme und Ablehnung, die Begründung gehört zur Ablehnung) und wann der
Zeitplan (`ScheduleChangedAt`, gesetzt vom Zeitplan-Updater bei Einplanen, Raumzuweisung und Ausplanen) zuletzt beim Talk-BC
ankamen; gestempelt wird der Zeitpunkt der Projektion, nicht des Ereignisses, damit ein Speaker, der die Seite vor dem Nachziehen
der Projektion öffnet, die Änderung danach trotzdem als neu erhält. Pro Speaker und Talk hält das neue, kleine Read Model
`TalkSeenDocument` (`ITalkSeenStore` zum Schreiben, `ITalkSeenReadModelRepository` zum Lesen), wann der Speaker den Talk zuletzt
gesehen hat. Neu ist, was nach diesem Zeitpunkt (oder, ohne Eintrag, überhaupt) geändert wurde.
`GET /api/Talks/notifications` liefert die Zahl der neuen Einreichungen über alle Talks des Speakers (je Einreichung einmal, auch
wenn Entscheidung und Zeitplan neu sind), `POST /api/Talks/seen` (`talkIds`, höchstens 100, sonst `400`) markiert Talks als gesehen. Die
Einreichungen in `my-talks` und `submissions` tragen `hasNewDecision` und `hasNewSchedule`. Im UI zeigt die Kopfleiste neben „Meine
Talks“ die Zahl (Aktualisierung beim Seitenwechsel, nach dem Markieren und alle 30 Sekunden); „Meine Talks“ markiert die angezeigte
Seite, die Detailseite den Talk als gesehen, und die betroffene Einreichung trägt bis zum nächsten Laden die Markierung „Neu:
Entscheidung“ bzw. „Neu: Zeitplan“. Tests: Gherkin-Feature `TalkNotifications.feature` (10 Szenarien: Entscheidung, Ablehnung mit
Begründung, Zeitplan und Ausplanen, einmal je Einreichung, mehrere Talks, Owner und Co-Speaker getrennt, Fremde, nur Eingang der
Einreichung, Grenze von 100 Talks, nur Speaker) und drei Szenarien in `TalkDecision.feature` (Co-Speaker sieht Entscheidung, Zeit, Raum und
Begründung; Fremde bekommen `404`), jeweils mit Prüfung des Dokuments in der Datenbank und der API. Domain-Code ist unverändert.
Im Browser geprüft: Zahl in der Kopfleiste und Markierungen in „Meine Talks“ und auf der Detailseite aus Sicht eines Co-Speakers.

**Bewusst nicht Teil von G-03:** E-Mail oder andere Benachrichtigung außerhalb der Anwendung (das Backend hat keinen Mailversand
und bekommt auch keinen), Push oder Live-Aktualisierung (die Zahl wird abgefragt), Benachrichtigung über Änderungen von Name, Datum
oder Ort der Konferenz und über das Ende der Einreichungsfrist (G-12/G-15/G-21), eine Liste oder Übersicht der Neuigkeiten mit
Text je Ereignis (es gibt nur Zahl und Markierung), ein Verlauf früherer Neuigkeiten, Einstellungen zum Abschalten. Ein Co-Speaker,
der erst später eingetragen wird, sieht auch ältere Entscheidungen als neu; die Markierung wird nicht verfeinert, wenn nur ein Teil
der Seiten von „Meine Talks“ gesehen wurde (gesehen ist, was die Seite zeigte). Einreichungen, die sich seit der Einführung nicht
geändert haben, melden nichts; ein Nachfüllen alter Entscheidungen ist nicht nötig (und die Zeitplan-Slots der Einreichungen aus der Zeit vor dem ersten
Teil von G-03 bleiben leer, ein erneutes Einplanen genügt). Neue Screenshots sind nicht aufgenommen; die vorhandenen Bilder im
Handbuch bleiben richtig, zeigen die Markierung aber nicht.

**G-04 · Programm ist vor der Veröffentlichung öffentlich — ✅ behoben (16.12.2026)**
Die Seite `/conferences/{id}` und `GET /api/Conferences/{id}/program` liefern das Programm anonym schon im Status
„Call for Speakers“ (Screenshot `29-programm-nicht-veroeffentlicht.png`). „Veröffentlichen“ hat dadurch keine Wirkung auf die
Sichtbarkeit. Die API liefert zudem abgelehnte Talks aus, sobald sie einen Slot haben (im Test: „Flexbox für Fortgeschrittene“,
ohne Raum). Die Seite blendet sie nur zufällig aus, weil der Raum fehlt.

**Umsetzung:** `GET /api/Conferences/{id}/program` (`GetConferenceProgramQueryHandler`) liefert das Programm nur noch, wenn die
Konferenz den Status „Programm veröffentlicht“ hat. In allen früheren Status ist die Antwort eine leere Liste (`200`), bei einem
Entwurf `404` wie bei den Konferenzdetails. Die Liste enthält ausschließlich angenommene Talks mit Slot; abgelehnte Talks
erscheinen nie, auch nicht, wenn sie noch einen Slot haben. Die öffentliche Seite braucht keine Änderung: Sie zeigt bei leerem
Programm bereits „Für diese Konferenz ist noch kein Programm veröffentlicht.“ Tests: Gherkin-Szenarien in
`ConferenceProgram.feature` („stays empty until it is published“, „does not list a talk that was rejected“) und
`ConferenceQueries.feature` (Programm eines Entwurfs `404`); die bestehenden Programm-Szenarien veröffentlichen das Programm jetzt zuerst.

**Bewusst nicht Teil von G-04:** Vorschau des Programms für den Organizer vor der Veröffentlichung (er plant im Zeitplan-Editor),
Talks ohne Raum in einem bereits veröffentlichten Programm (seit G-08 nicht mehr möglich, weil nach der Veröffentlichung nichts mehr entschieden oder verschoben wird).

**G-05 · Keine Validierung bei der Planung (Backend) — ✅ behoben (16.12.2026)**
Alle Fälle wurden per API geprüft und mit `204 No Content` akzeptiert:
- Raum doppelt belegt (zwei Talks, Saal Elbe, 09:00)
- Slot außerhalb der Konferenztage (1. Juni bei einer Konferenz am 18./19. Mai)
- Slot-Länge passt nicht zum Talk-Typ (10 Minuten für einen 45-Minuten-Vortrag)
- abgelehnter Talk wird eingeplant
- Raum wird vergeben, bevor ein Slot existiert

Nur „Ende vor Beginn“ liefert `400`. (Seit G-01 gilt das auch für Zeitslots; dort ist zusätzlich `Ende = Beginn` und ein doppelter Zeitraum abgelehnt.) Das UI zeigt bei einer Doppelbelegung nur einen der beiden Talks, der andere
verschwindet aus der Ansicht (Screenshot `26-zeitplan-doppelbuchung.png`). Nicht geprüft: derselbe Speaker in zwei Räumen
zur selben Zeit.

**Umsetzung:** Die Regeln liegen im Conference-Aggregat (`Conference.ScheduleTalk`, `AssignTalkToRoom`, `AddTimeSlot`) und liefern
bei einem Verstoß `409` mit einer (englischen) Begründung:
- Nur angenommene Talks lassen sich einplanen oder einem Raum zuweisen (ein Talk, der nach dem Einplanen abgelehnt wurde, ebenfalls nicht mehr).
- Ein Raum nimmt zu einer Zeit nur einen Talk auf. Überschneidungen zählen als belegt, aneinandergrenzende Zeiten nicht. Nur angenommene
  Talks belegen einen Raum; ein abgelehnter Talk mit altem Slot blockiert ihn nicht.
- Ein Raum lässt sich erst zuweisen, wenn der Talk eine Zeit hat.
- Die Zeit (auch die eines neuen Zeitslots) muss auf den Konferenztagen liegen. Verglichen werden UTC-Kalendertage, so wie die Konferenzdaten
  gespeichert sind; ohne Konferenzdaten sind weder Slots noch Einplanung möglich.
- Der Slot darf nicht kürzer als die Dauer des Talk-Typs sein (länger ist erlaubt).

`PUT .../talks/{talkId}/schedule` nimmt zusätzlich ein optionales `roomId` an. Der Zeitplan-Editor sendet beim Verschieben auf eine
andere Zeit Zeit und Raum damit in einem Schritt, sonst würde ein Zug in einen Slot, den ein anderer Talk gerade verlässt, an dem
Zwischenzustand scheitern (neue Zeit, alter Raum). Der Editor zeigt die Begründung des Servers in der Fehlermeldung, der Talk springt
an seine alte Stelle zurück, und abgelehnte Talks sind nicht mehr ziehbar. Tests: Domain-Unit-Tests (Mutation-Score 100 %) und die
Gherkin-Szenarien in `ConferenceScheduling.feature` sowie ein Szenario in `ConferenceTimeSlots.feature`; die Testkonferenz liegt dafür
jetzt fest am 18./19.05.2027 statt relativ zum heutigen Datum.

**Bewusst nicht Teil von G-05:** Derselbe Speaker in zwei Räumen zur selben Zeit (der Speaker eines Talks steht nur im Read Model der
Einreichung, nicht im Conference-Aggregat), die Bindung der Einplanung an definierte Zeitslots (ein Talk kann weiterhin in einen
beliebigen Zeitraum auf den Konferenztagen gelegt werden), Zeitzonen der Konferenz (ein Slot am späten Abend kann in anderen Zeitzonen
als UTC auf einem anderen Kalendertag liegen), Sperre nach der Veröffentlichung (seit G-08 behoben), englische Fehlertexte (seit G-18 im UI deutsch).

**G-06 · Kein Tageskonzept bei mehrtägigen Konferenzen — ✅ behoben (16.12.2026)**
Ursprünglicher Befund: Raster und öffentliches Programm zeigten nur Uhrzeiten. Welcher Tag gemeint ist (18. oder 19.05.), ist nirgends sichtbar
oder auswählbar (`28-zeitplan-nach-drop.png`, `37-oeffentliches-programm.png`).
Schon seit G-01 zeigt die Zeitspalte im Editor den Wochentag mit Datum, und neue Slots werden pro Tag angelegt; die Detailseite des Talks nennt seit G-03
Wochentag, Datum, Uhrzeit und Raum. Offen war nur das öffentliche Programm.

**Umsetzung:** Nur Frontend, die Programm-API (`GET /api/Conferences/{id}/program`) liefert Beginn und Ende der Slots als Zeitpunkte und brauchte keine Änderung.
Die Seite `/conferences/{id}` (`ConferenceProgramPage.tsx`) gruppiert die Einträge nach Kalendertag (Ortszeit des Browsers, wie im Zeitplan-Editor). Liegt das
Programm auf mehreren Tagen, erscheint über dem Raster eine Tab-Leiste mit je einem Tag („Di., 18.05.“, `role="tablist"`), darunter die Überschrift mit
ausgeschriebenem Wochentag und Datum („Dienstag, 18.05.2027“) und das Raster dieses Tages mit den Räumen, in denen an dem Tag Talks stehen. Vorausgewählt ist der
erste Tag, während der Konferenz der heutige. Die Tab-Leiste scrollt bei schmalem Bildschirm seitlich, statt die Seite zu verbreitern. Bei einem Programm an nur einem
Tag bleibt die Seite unverändert schlicht (keine Tabs, keine Tagesüberschrift). Die Formatierung liegt in `conferenceFormat.ts` (`dayKey`, `formatDayLong`,
`formatDayShort`). Die Talk-Detailseite zeigte den Tag bereits (G-03), weitere Stellen mit reinen Uhrzeiten gibt es nicht mehr. Per Browser geprüft: dreitägige und
eintägige Konferenz, Tabwechsel, Smartphone-Breite (375 px). Es gibt keine Frontend-Tests im Projekt, die Programm-API und ihre Szenarien blieben unverändert.

**Bewusst nicht Teil von G-06:** Tage ohne Talks (es gibt Tabs nur für Tage, an denen Talks im Programm stehen, auch wenn die Konferenz länger dauert), ein Link,
der einen bestimmten Tag öffnet (die Auswahl steckt nicht in der URL), Zeitzonen der Konferenz (Tage und Uhrzeiten richten sich nach der Zeitzone des Betrachters),
Pausen und Rahmenprogramm sowie die übrige Darstellung des Programms am Smartphone, etwa die überlaufende Kopfzeile der Seite (seit G-10 behoben).

**G-07 · Talk lässt sich nicht ausplanen — ✅ behoben (16.12.2026)**
Es gibt keinen Endpunkt und keine Aktion, um einen Talk wieder auf „nicht eingeplant“ zu setzen. Ein einmal eingeplanter
Talk (auch ein später abgelehnter) behält seinen Slot.

**Umsetzung:** `DELETE /api/Conferences/{conferenceId}/talks/{talkId}/schedule` (nur Organizer der Konferenz) ruft
`Conference.UnscheduleTalk` auf und liefert `204`. Das Aggregat raised ein neues Event `TalkUnscheduledEvent`; der Talk verliert damit
Zeit **und** Raum (ein Raum ohne Zeit ist nicht erlaubt), sein Status bleibt unverändert. Regeln: nur Talks mit Slot (sonst `409`), ein
Talk, der nicht zur Konferenz gehört, und eine fremde Konferenz liefern `404`. Auch ein nach dem Einplanen abgelehnter Talk lässt sich
ausplanen; ein ausgeplanter Talk gibt seinen Raum sofort wieder frei und lässt sich erneut einplanen. Je ein neuer Event-Handler
(`TalkUnscheduledEventHandler`) setzt Slot und Raum auf `null` im Read Model der Konferenz (Zeitplan und Programm lesen daraus) und im
Einreichungs-Read-Model des Talk-BC (Speaker-Sicht aus G-03, mit demselben Versionsschutz wie die Einplanungs-Events). Im
Zeitplan-Editor hat jeder eingeplante Talk die Aktion „Ausplanen“; alternativ lässt er sich in die Spalte „Nicht eingeplant“ ziehen
(sie erscheint jetzt auch, solange Talks eingeplant sind). Dadurch werden auch abgelehnte Talks mit Slot sichtbar und ausplanbar.
Tests: Domain-Unit-Tests (Mutation-Score 100 %) und sechs Gherkin-Szenarien in `ConferenceScheduling.feature` (Ausplanen mit Prüfung
von Schedule-Read-Model, Einreichung des Speakers in DB und API, Raum wieder frei, abgelehnter Talk, nicht eingeplanter Talk `409`,
unbekannter Talk und fremder Organizer `404`).

**Bewusst nicht Teil von G-07:** Sperre des Ausplanens nach der Veröffentlichung des Programms (seit G-08 behoben), Talks mit Slot, aber ohne Raum, sind im Editor weiterhin nicht sichtbar (über die API
ausplanbar), Rückfrage vor dem Ausplanen; den Speaker meldet seit G-03 die Zahl neben „Meine Talks“.

**G-08 · Programm wird nach der Veröffentlichung inkonsistent — ✅ behoben (16.12.2026)**
Der Status lässt sich nach der Veröffentlichung nicht zurücksetzen, die Inhalte aber weiterhin ändern. Im Test:
- Ein im Programm stehender Talk wird abgelehnt → ~~bleibt im öffentlichen Programm~~ (seit G-04 erscheinen nur angenommene Talks im Programm; die Ablehnung nach der Veröffentlichung selbst war weiterhin möglich).
- Ein abgelehnter Talk wird nach der Veröffentlichung wieder angenommen (`204`), ohne Raum zu haben → der Talk steht
  ohne Raum in der Programm-API, und das Programm stimmt nicht mehr mit der Veröffentlichungsprüfung überein.
- Ein Raum mit eingeplanten Talks wird gelöscht (`204`) → der Raumname bleibt im Programm.
- Der Speaker löscht seinen angenommenen und eingeplanten Talk (`204`) → er bleibt im Programm.
- Der Speaker ändert den Titel eines angenommenen Talks (`204`) → das Programm zeigt weiter den alten Titel.

Empfehlung: nach der Veröffentlichung Änderungen sperren oder gezielt ermöglichen (mit Programmaktualisierung und
Benachrichtigung), Löschen/Bearbeiten angenommener Talks einschränken, Räume und Talk-Typen in Benutzung nicht löschbar machen.

**Umsetzung:** Es wurde die Variante „sperren“ gewählt. Je nachdem, welcher Kontext die Information hat, greift die Sperre an anderer Stelle:
- **Conference-BC:** Das Aggregat `Conference` verweigert in `AcceptTalk`, `RejectTalk`, `ScheduleTalk`, `AssignTalkToRoom` und `UnscheduleTalk`
  alles, sobald der Status „Programm veröffentlicht“ ist (`409`, Begründung „The program has been published and can no longer be changed. …“).
  Dazu gehört auch das erneute Annehmen eines abgelehnten Talks. `RemoveRoom` verweigert (`409`) jeden Raum, den ein Talk der Konferenz als Raum hat,
  unabhängig vom Status (die Meldung nennt den Raum); auch ein abgelehnter Talk mit altem Raum zählt, bis er ausgeplant ist. Talk-Typen waren bereits
  nur im Status „Entwurf“ löschbar (`EnsureIsEditable`), also nie, wenn Einreichungen existieren können; dort war nichts zu ändern.
- **Talk-BC:** Das Talk-BC kennt weder die Veröffentlichung noch die Entscheidung der Konferenz, also projiziert es beides in seine Read Models,
  wie bei G-03: Neu ist ein Event-Handler `ConferenceStatusChangedEventHandler`, der `ProgramPublished` im Konferenz-Replikat
  (`talk_conference_replica`, Feld `programPublished`, versionsgeschützt) vermerkt. Die Entscheidung (Angenommen) steht bereits in der
  Einreichung. Das neue `IPublishedProgramReplica` (Domain-Interface, Mongo-Implementierung `MongoDbPublishedProgramReplica`) verknüpft beides erst beim
  Lesen („wurde der Talk von einer Konferenz mit veröffentlichtem Programm angenommen?“) und ist damit unabhängig von der Reihenfolge der Events.
  `EditTalkCommandHandler` und `DeleteTalkCommandHandler` fragen es nach der Besitzprüfung ab und liefern bei einem Treffer das neue `Error.Conflict`
  (`409`, „The talk cannot be changed/deleted: it is part of a published conference program.“). Gesperrt ist das ganze Bearbeiten (Titel, Abstract, Tags),
  nicht nur der Titel; abgelehnte Talks und Talks bei Konferenzen ohne veröffentlichtes Programm bleiben frei.
- **Korrektur der Entscheidungs-Projektion:** Beim Prüfen fiel auf, dass das Talk-BC einen späteren Wechsel der Entscheidung nie übernommen hat
  (`TalkSubmissionStatusUpdater` bewegte den Status nur „vorwärts“, Annehmen und Ablehnen galten als gleiche Stufe). Wer erst abgelehnt und dann
  angenommen wurde, blieb für den Speaker „Abgelehnt“, und die Sperre hätte ihn weiter löschen lassen. Entscheidungen werden jetzt über die
  Stream-Version (`decisionVersion` an der Einreichung) übernommen, wenn sie neuer sind als die letzte.
- **UI:** Zeitplan-Editor: Hinweis „Das Programm ist veröffentlicht …“, Talks nicht mehr ziehbar, „Ausplanen“ entfällt. Einreichungen: Hinweis, „Annehmen“ und
  „Ablehnen“ sind deaktiviert. Raum löschen, Talk bearbeiten und Talk löschen zeigen bei einer Ablehnung die Begründung des Servers in der Meldung.
- **Tests:** Domain-Unit-Tests (Mutation-Score 100 %), neue Gherkin-Features `ConferencePublishedProgram.feature` (6 Szenarien: ablehnen, annehmen,
  verschieben/Raum, ausplanen, Raum löschen mit und ohne Talks) und `TalkPublishedProgram.feature` (5 Szenarien: der Speaker kann einen Talk im veröffentlichten Programm
  weder löschen noch ändern, wohl aber vor der Veröffentlichung ändern sowie einen abgelehnten oder zwischenzeitlich abgelehnten Talk löschen), zwei Szenarien in
  `ConferenceRooms.feature` und „The speaker sees the organizer's changed mind“ in `TalkDecision.feature`.

**Bewusst nicht Teil von G-08:** Eine gezielte Möglichkeit, das Programm nach der Veröffentlichung doch noch zu ändern (Rücknahme der Veröffentlichung oder
Änderungen mit Programmaktualisierung und Benachrichtigung): Die Veröffentlichung bleibt endgültig, ein Tippfehler im Programm lässt sich danach nicht mehr beheben.
Außerdem nicht enthalten: eine Sperre der Co-Speaker-Verwaltung (das Programm zeigt nur die Co-Speaker, die bei der Einreichung eingetragen waren, G-10), Deaktivieren von „Bearbeiten“ und „Löschen“ im
Speaker-UI schon vor dem Klick (das UI zeigt die Begründung erst nach der Ablehnung durch den Server), ein Hinweis im Raum-UI, welche Räume in Benutzung sind (seit G-14 behoben),
englische Fehlertexte (seit G-18 im UI deutsch) und Konferenzen, die vor dieser Umsetzung veröffentlicht wurden: Das Talk-BC kennt deren Veröffentlichung nicht, weil nur neue Events
projiziert werden. Die Sperre im Conference-BC gilt dort sofort, die für Speaker greift bei solchen Konferenzen nicht (dafür müsste die Veröffentlichung im Talk-BC nachprojiziert werden).

**G-09 · Organizer-Rolle ist frei wählbar — ✅ teilweise behoben (16.12.2026)**
Bei der Registrierung wählt jede Person selbst „Organizer“ (Screenshot `02-registrierung-organizer.png`). Es gibt keine
Freigabe. Fremde Konferenzen sind geschützt (Zugriffe anderer Organizer liefern `404`, Speaker erhalten `403`).

**Umsetzung:** Die kleinste sinnvolle Sperre: Wer sich als Organizer registriert, muss einen Einladungscode nennen, den der Betreiber des Servers vorgibt.
- **Konfiguration:** Der Schlüssel `Registration:OrganizerInvitationCode` (Umgebungsvariable `Registration__OrganizerInvitationCode`, `RegistrationSettings` im Authentication-Projekt, gelesen über `IOptionsMonitor`) enthält den Code. Ist keiner konfiguriert (fehlt oder leer), ist die Registrierung als Organizer abgeschaltet. Es gibt bewusst **keinen Standardwert**:
  `appsettings.json` enthält den Schlüssel nicht. Nur `appsettings.Development.json` setzt den reinen Entwicklungswert `dev-organizer-code`, damit die Startprofile und `start-local.sh` ohne weiteres Zutun funktionieren; die Akzeptanztests konfigurieren ihren eigenen Testcode.
  Echte Geheimnisse sind nicht eingecheckt; den Code für eine Installation setzt der Betreiber selbst (z. B. als Umgebungsvariable oder Secret).
- **API:** `POST /api/Auth/register` nimmt das neue optionale Feld `invitationCode` an (rückwärtskompatibel; für Speaker und Attendee wird es ignoriert). Für `Organizer` prüft `AuthenticationService.Register` den Code **vor** den übrigen Regeln aus G-13 und legt im Fehlerfall kein Konto an.
  Ein fehlender oder falscher Code liefert `403` mit `ErrorResponseDto` („An invitation code is required …“ beziehungsweise „The invitation code is not valid.“), ein nicht konfigurierter Code `403` („Registering as an organizer is not possible: no invitation code is configured.“); `AuthenticationResult` hat dafür das neue Kennzeichen `Forbidden`.
  Der Vergleich ist zeitkonstant (beide Seiten werden mit SHA-256 auf gleiche Länge gebracht, dann `CryptographicOperations.FixedTimeEquals`), und ein leerer Code stimmt nie mit einer fehlenden Konfiguration überein.
- **UI:** Das Registrierungsformular zeigt das Feld **Einladungscode** nur, wenn die Rolle **Organizer** gewählt ist, und verlangt es vorab (`invitationCodeError`). Ein vom Server abgelehnter Code erscheint als „Der Einladungscode ist nicht gültig.“ am Feld, ein abgeschalteter Organizer-Zugang als „Die Registrierung als Organizer ist auf diesem Server nicht freigeschaltet.“ über der Schaltfläche.
  Für die zweite Meldung erkannte das UI zunächst die englische Backend-Meldung an dem Wort „configured“; seit G-18 liest es dafür den `errorCode` `organizer-registration-disabled` (die Meldungen des Backends bleiben englisch).
- **Dokumentation und Skripte:** `README.md` und `.agents/infrastructure.md` nennen den Entwicklungswert ausdrücklich nur als solchen; `AuthController.http` zeigt die Anfrage mit Code. Die Skripte unter `scripts/` und `start-local.sh` registrieren keine Konten; sie laufen im Development-Profil und brauchen keine Änderung.
- **Tests:** Gherkin-Szenarien in `Registration.feature` (Organizer mit richtigem Code erfolgreich; fehlender, leerer, falscher und anders geschriebener Code `403`; ein abgelehnter Versuch legt kein Konto an; Speaker ohne Code und mit beliebigem Code erfolgreich; ohne konfigurierten Code `403` für Organizer, auch mit leerem Code, Speaker weiter erfolgreich).
  **Bestehende Testdaten angepasst:** `Given an organizer is registered` und `Given another organizer is registered` senden den Testcode (`AcceptanceTestWebApplicationFactory.TestOrganizerInvitationCode`); `Given no invitation code is configured for organizers` schaltet die Konfiguration des laufenden Hosts für ein Szenario ab und wird vor jedem Szenario zurückgesetzt.

**Bewusst nicht Teil von G-09:** Eine Freigabe der Organizer durch Administratoren (es gibt keine Administratorrolle und keine Verwaltungsoberfläche für Konten). Ein Rollenwechsel für bestehende Konten und das Entziehen der Rolle. Ein Passwort-Reset und die E-Mail-Bestätigung. Ein Code je Person, mit Ablauf oder Einmalcode: es gibt einen gemeinsamen Code je Server, den der Betreiber weitergibt und durch Ändern der Konfiguration ersetzt (bestehende Organizer-Konten bleiben dabei bestehen).
Eine Begrenzung wiederholter Versuche (Rate Limiting) am Registrierungs-Endpunkt. Die Rolle `Attendee` bleibt per API ohne Code registrierbar (das UI bietet sie nicht an). Bestehende Organizer-Konten bleiben unberührt (keine Migration). Neue Screenshots sind nicht aufgenommen; `02-registrierung-organizer.png` zeigt das Feld **Einladungscode** noch nicht.

### Mittel

**G-10 · Öffentliches Programm ist sehr knapp — ✅ teilweise behoben (16.12.2026)**
Ursprünglicher Befund: Es zeigte nur Titel und Speakername in einer Raum-Zeit-Tabelle. Es gab keine Abstracts, keine Talk-Detailseite, keine
Speaker-Profile, keinen Talk-Typ, keine Tags/Filter, keine Merkliste, keinen Export (PDF, iCal). Ein nachträglich
hinzugefügter Co-Speaker (Sophie beim Workshop) erschien nicht (`coSpeakerNames` leer). Auf dem Smartphone lief die
Kopfzeile über, und das Raster war eng (`44-programm-mobil.png`).

**Umsetzung:**
- **Co-Speaker:** Ein Fehler im Read Model war es nicht. `coSpeakerNames` wird aus dem Co-Speaker-Snapshot der Einreichung befüllt
  (`ConferenceTalkDocument.CoSpeakers`, ADR-5), und das funktioniert: Wer beim Einreichen als Co-Speaker eingetragen ist, steht im
  Programm (Szenario „The program shows the co-speakers of a scheduled talk“ bestand bereits). Im Befund wurde Sophie erst **nach** der
  Einreichung hinzugefügt; das Conference-BC übernimmt spätere Änderungen am Talk bewusst nicht (Snapshots synchronisieren nicht nach, damit
  ein Programm nicht unter den Händen des Organizers wechselt). Daran wurde nichts geändert; das Verhalten ist jetzt als Szenario festgehalten
  („A co-speaker added after the submission is not part of the program“) und im Benutzerhandbuch (Abschnitt 4.4) beschrieben. Neu ist nur, dass
  Co-Speaker ohne bekannten Namen (Profil unbekannt) nicht mehr als leerer Eintrag erscheinen.
- **Programm-API:** `GET /api/Conferences/{id}/program` liefert je Eintrag zusätzlich `abstract`, `talkTypeId`, `talkTypeName` und `tags`
  (rückwärtskompatibel angehängt). Der Talk-Typ-Name kommt aus den Talk-Typen der Konferenz (nach der Veröffentlichung kann keiner mehr gelöscht
  werden). Weiterhin nur angenommene, eingeplante Talks einer veröffentlichten Konferenz; die Auswahl liegt in `ProgramTalks`, damit Programm
  und Kalender dieselben Talks zeigen.
- **Kalender-Export:** `GET /api/Conferences/{id}/program.ics` (öffentlich, ohne Anmeldung) liefert das gesamte Programm als iCalendar
  (`text/calendar`, Dateiname `program.ics`): ein `VEVENT` je Talk mit Beginn und Ende in UTC, Raum als `LOCATION`, Talk-Typ, Speakern und Abstract als
  `DESCRIPTION`, Tags als `CATEGORIES` und stabiler `UID` (Talk und Konferenz), sodass ein erneuter Import Termine nicht verdoppelt. Vor der
  Veröffentlichung (und bei Entwürfen) antwortet der Endpunkt mit `404`. Neuer Query-Handler `GetConferenceProgramCalendarQueryHandler`, der Schreiber
  `ICalendarWriter` maskiert Sonderzeichen und faltet Zeilen bei 75 Byte nach RFC 5545.
- **UI (`/conferences/{id}`):** Jeder Eintrag zeigt zusätzlich den Talk-Typ und ist anklickbar; die Details (Tag, Uhrzeit, Raum, Talk-Typ, Speaker und
  Co-Speaker, Tags, Abstract) öffnen sich in einem Seitenfenster. Über dem Raster stehen die Filter **Talk-Typ** und **Tag** (nur wenn es mehr als einen Talk-Typ bzw.
  Tags gibt), die Tage ohne passende Talks ausblenden; ohne Treffer steht „Keine Talks für diese Auswahl.“ Neben der Überschrift lädt **Kalender (.ics)** die Datei herunter.
  Die Kopfzeile der Anwendung (`Header.tsx`) bricht bei schmaler Breite um, statt die Seite zu verbreitern; bei 375 px ist die Seite nicht breiter als das Fenster, das
  Raster scrollt bei vielen Räumen innerhalb seines Bereichs. Per Browser geprüft: Details, Filter (auch ohne Treffer), Smartphone-Breite mit und ohne Anmeldung, Download.
- **Tests:** Gherkin-Szenarien in `ConferenceProgram.feature` (Talk-Typ, Tags und Abstract im Programm; nachträglicher Co-Speaker) und das neue Feature
  `ConferenceProgramCalendar.feature` (Download mit Zeit, Raum und Beschreibung, `404` vor der Veröffentlichung, abgelehnter Talk fehlt, Maskierung und Faltung bei Sonderzeichen
  und langen Texten). Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-10:** Speaker-Profile und eine eigene Talk-Detailseite (die Details öffnen sich im Seitenfenster, ohne eigene URL), eine Merkliste, ein
PDF-Export, ein Kalenderfeed je Talk oder je Tag (der Export enthält immer das gesamte Programm), Zeitzonen der Konferenz (Zeiten im Kalender in UTC, im UI in der Zeitzone des Betrachters),
die Übernahme von Co-Speakern, die erst nach der Einreichung hinzugefügt oder entfernt wurden (Snapshot-Prinzip, ADR-5), ein Filter, der in der URL steht, und das
Schließen des Seitenfensters mit der Escape-Taste (wie bei den übrigen Seitenfenstern der Anwendung).

**G-11 · Einreichung nach Ende des Call for Speakers wird unklar behandelt — ✅ behoben (16.12.2026)**
Das UI bestätigt zuerst „Talk eingereicht — die Konferenz prüft die Einreichung“. Erst Sekunden später steht an der
Einreichung „Nicht möglich“ mit englischem Text („Conference is not accepting talk submissions. Current status:
CallForSpeakersClosed.“, Screenshot `32-einreichen-nach-cfs-ende.png`). Das Auswahlfeld listet auch Konferenzen, die keine
Einreichungen mehr annehmen. Eine Einreichung lässt sich nicht zurückziehen (nur den ganzen Talk löschen).

**Umsetzung:**
- **Auswahlfeld:** `GET /api/Conferences` hat einen optionalen Parameter `status` (rückwärtskompatibel; ohne ihn bleibt die Liste, wie sie war). Der Filter
  greift in der Datenbankabfrage, vor der Paginierung (`IConferenceReadModelRepository.GetAll(pageRequest, status)`). Die Seite „Talk einreichen“ fragt
  mit `status=CallForSpeakers`; ohne eine solche Konferenz steht dort „Zurzeit nimmt keine Konferenz Einreichungen an.“ statt des Formulars. Ein Replikat im
  Talk-BC war dafür nicht nötig, weil die öffentliche Konferenzliste den Status bereits liefert.
- **Sofortige Ablehnung:** Das Talk-BC kennt jetzt den Status der Konferenz. `ConferenceDocument` (`talk_conference_replica`) hat ein Feld `status`, das
  `ConferenceCreatedEventHandler` und `ConferenceStatusChangedEventHandler` pflegen (versionsgeschützt, wie der Name). Das neue Domain-Interface
  `ISubmissionWindowReplica` (Mongo-Implementierung im bestehenden `MongoDbConferenceReplica`) antwortet nur auf „ist bekannt, dass der Call vorbei ist?“
  (Status `CallForSpeakersClosed` oder veröffentlichtes Programm). `SubmitTalkToConferenceCommandHandler` fragt es nach der Besitzprüfung ab und liefert `409`,
  bevor ein Event entsteht. Eine unbekannte oder noch im Entwurf stehende Konferenz geht weiter an das Conference-BC, damit ein Replikat, das einen Moment
  hinterherhinkt, nie eine gültige Einreichung abweist. Das Conference-Aggregat bleibt die Autorität und lehnt wie bisher asynchron ab.
- **Deutscher, verständlicher Text:** `TalkSubmissionRejectedEvent` trägt neben dem englischen `Reason` einen `ReasonCode` (`SubmissionRejectionReason`:
  `ConferenceNotFound`, `NotAcceptingSubmissions`, `TalkTypeNotOffered`, `AlreadySubmitted`; Altereignisse ohne Code lesen sich als `null`). Das Talk-BC speichert ihn
  an der Einreichung und liefert ihn in `GET /api/Talks/{id}/submissions` (`reasonCode`). Das UI zeigt statt des Rohtextes einen deutschen Satz je Code
  (`submissionReason.ts`) und für Altdaten ohne Code einen allgemeinen Satz.
- **Kein falsches „eingereicht“:** Nach dem Absenden wartet die Seite bis zu fünf Sekunden auf die Antwort der Konferenz (Abfrage der Einreichungsliste alle 0,5 s).
  Lehnt die Konferenz ab, erscheint eine rote Meldung mit der Begründung; „Talk eingereicht“ erscheint nur bei angenommener Einreichung, und bleibt die Antwort
  aus, steht dort „Die Konferenz hat die Einreichung noch nicht bestätigt.“ Die `409`-Antwort des Servers wird als deutsche Meldung gezeigt.
- **Zurückziehen:** `DELETE /api/Talks/{id}/submissions/{conferenceId}` (`WithdrawTalkSubmissionCommandHandler`, nur der Owner; Co-Speaker `403`, fremde Speaker `404`).
  `Talk.WithdrawFromConference` löst `TalkWithdrawnFromConferenceEvent` aus und vergisst die Einreichung (der Talk lässt sich dort erneut einreichen). Zurückziehbar sind
  `Submitted`, `Rejected` und `Failed`; verweigert (`409`) wird `Accepted` (auch vor der Veröffentlichung; nach ihr mit der Meldung aus G-08, die Sperre gilt also auch hier)
  und `Pending` (die Konferenz hat den Eingang noch nicht bestätigt; ein Zurückziehen könnte sich mit ihrer Antwort überkreuzen). Das Conference-BC erfährt es
  über das Event: `TalkWithdrawnFromConferenceEventHandler` ruft `Conference.WithdrawTalk` (neues Event `TalkSubmissionWithdrawnEvent`; für einen Talk, den die Konferenz nie
  registriert hat, ein No-op; ein angenommener Talk im veröffentlichten Programm bleibt, falls die Veröffentlichung dem Zurückziehen zuvorkam) und löscht im selben Schritt den
  `ConferenceTalkDocument`, sodass der Talk aus der Einreichungsliste des Organizers und aus dem Programm verschwindet und ein sofortiges erneutes Einreichen nach dem Aufräumen
  registriert wird. Im Talk-BC bleibt das Dokument der Einreichung als Markierung `withdrawn` stehen (wird nicht mehr gelistet, `submissionCount` sinkt), damit Events der Konferenz, die noch
  unterwegs sind, verworfen statt endlos wiederholt werden; ein erneutes Einreichen bei derselben Konferenz ersetzt die Markierung. Im UI steht in der Talk-Detailseite bei
  Einreichungen mit diesen Status **Zurückziehen** (nur für den Owner, mit Rückfrage).
- **Tests:** Domain-Unit-Tests (Mutation-Score 100 %), neu `TalkSubmissionWithdrawal.feature` (9 Szenarien: zurückziehen, erneut einreichen, fehlgeschlagene Einreichung zurückziehen und später
  erneut einreichen, abgelehnte zurückziehen, angenommene und veröffentlichte `409`, fremder Speaker `404`, Co-Speaker `403`, unbekannte Einreichung `404`), in `TalkSubmission.feature` die
  sofortige Ablehnung nach Ende des Call und die Reason-Codes der asynchronen Ablehnungen, in `ConferenceQueries.feature` der Statusfilter der Konferenzliste. Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-11:** Eine Einreichungsfrist mit Datum (seit G-12 umgesetzt). Das erneute Einreichen unmittelbar nach dem Wiedereröffnen des Call: Das Talk-BC erfährt den neuen Status
asynchron, in dieser kurzen Zeit wird noch abgelehnt. Das Zurückziehen einer angenommenen Einreichung (auch vor der Veröffentlichung; das bräuchte eine Absprache mit dem Organizer) und einer
Einreichung mit dem Status „Wird geprüft“ (erst nach der Bestätigung durch die Konferenz). Ein Zurückziehen, das sich genau mit der Entscheidung des Organizers überkreuzt: Hat die Konferenz den
Talk in diesem Augenblick angenommen, nimmt sie ihn auf den Rückzug hin trotzdem heraus, solange das Programm nicht veröffentlicht ist. Eine Benachrichtigung des Organizers über den Rückzug (Benachrichtigungen
gibt es allgemein nicht, siehe G-03) und die englischen Fehlertexte der API (bleiben englisch, das UI zeigt sie seit G-18 auf Deutsch); die Texte im UI zu dieser Einreichung sind deutsch. Der Screenshot `32-einreichen-nach-cfs-ende.png` zeigt das alte Verhalten
und wird im Handbuch nicht mehr verwendet.

**G-12 · Konferenz-Stammdaten und Call for Speakers unvollständig — ✅ teilweise behoben (16.12.2026)**
Es gibt keine Konferenzbeschreibung, keine Webseite/Logo, keine Einreichungsfrist und keine Hinweise für Speaker.
Das Öffnen des Call for Speakers verlangt im Backend Datum, Veranstaltungsort und vollständige Adresse (`409`,
englische Meldung); das UI prüft vorab nur die Talk-Typen.

**Umsetzung:**
- **Neue optionale Stammdaten:** Das Conference-Aggregat kennt `Description`, `Website` (Value Object `Website`: absolute `http`/`https`-Adresse, sonst `400`), `SpeakerNotes` (Hinweise für
  Speaker, Freitext) und `SubmissionDeadline`. Sie stehen als neue, optionale Felder in `ConferenceCreatedEvent` und `ConferenceDetailsUpdatedEvent` (Altereignisse lesen sich als „nicht gesetzt“),
  im Lesemodell der Konferenz und in `GET /api/Conferences/{id}`. `POST /api/Conferences` und `PUT /api/Conferences/{id}/details` nehmen sie an (Beschreibung und Hinweise höchstens 4000, Webseite höchstens 2048 Zeichen,
  sonst `400`; leere Texte zählen als „nicht angegeben“). Wie die übrigen Stammdaten werden sie als Ganzes ersetzt (was ein Aufruf weglässt, wird entfernt) und lassen sich nur im Status
  `Draft` ändern (seit G-15 bis zur Veröffentlichung des Programms).
- **Sichtbarkeit im UI:** Die Seite „Konferenz bearbeiten“ hat die Felder Beschreibung, Webseite, Einreichungsfrist (Datum und Uhrzeit) und Hinweise für Speaker. Die öffentliche Konferenzseite zeigt Webseite
  (als Link) und Beschreibung; solange der Call for Speakers geöffnet ist, außerdem Einreichungsfrist und Hinweise. Beim Einreichen erscheinen nach der Wahl der Konferenz Beschreibung, Webseite, Frist
  und Hinweise unter der Auswahl.
- **Einreichungsfrist:** Das Conference-Aggregat lehnt eine Einreichung ab, die nach der Frist erfolgte (`SubmitTalk(talkId, talkTypeId, submittedAt)`; maßgeblich ist der Zeitpunkt der Einreichung, das `OccurredAt` des
  Talk-Events, nicht der der Verarbeitung; zum Zeitpunkt der Frist selbst wird noch angenommen), auch wenn der Call for Speakers noch geöffnet ist: Er endet weiterhin nur manuell. Die Ablehnung trägt den neuen
  `ReasonCode` `SubmissionDeadlinePassed` (UI: „Die Einreichungsfrist der Konferenz ist abgelaufen.“). Wie in G-11 fragt das Talk-BC vorab: `ISubmissionWindowReplica.IsClosedForSubmissions` kennt jetzt auch die Frist
  (`talk_conference_replica.submissionDeadline`, gepflegt von den Handlern für `ConferenceCreatedEvent` und `ConferenceDetailsUpdatedEvent`, versionsgeschützt) und bekommt „jetzt“ vom
  `TimeProvider`, den der `SubmitTalkToConferenceCommandHandler` nutzt; so antwortet `POST /api/Talks/{id}/submissions` nach Fristende sofort mit `409`, ohne dass ein Event entsteht. Das Aggregat bleibt die Autorität und
  lehnt asynchron ab, falls das Replikat die Frist noch nicht kannte. Einen Zeitgeber gab es bisher nicht; `TimeProvider.System` wird in `Program.cs` registriert, die Akzeptanztests ersetzen ihn durch einen
  verstellbaren (`AdjustableTimeProvider`).
- **Auswahlfeld beim Einreichen:** `GET /api/Conferences` hat den neuen optionalen Parameter `acceptingSubmissions` (rückwärtskompatibel; `status` bleibt unverändert): nur Konferenzen im Status `CallForSpeakers`, deren Frist
  (falls vorhanden) noch nicht abgelaufen ist; die Prüfung läuft in der Datenbankabfrage vor der Paginierung (`GetAll(pageRequest, status, openForSubmissionsAt)`). Die Seite „Talk einreichen“ nutzt ihn.
- **Voraussetzungen vor dem Öffnen:** Die Übersichtsseite der Konferenz (Entwurf) prüft vor **Weiter zu „Call for Speakers“** dieselben Voraussetzungen wie das Backend (Datum, Veranstaltungsort, vollständige Adresse, Talk-Typen) und nennt konkret, was fehlt,
  zum Beispiel „Zum Öffnen des Call for Speakers fehlen noch: Veranstaltungsort, Adresse (Stadt, Bundesland, PLZ, Land), mindestens ein Talk-Typ.“ Die Schaltfläche bleibt dann deaktiviert; die englische `409`-Meldung des Backends erscheint nicht mehr.
- **Tests:** Domain-Unit-Tests (`ConferenceCallDetailsTests`, `WebsiteTests`; Mutation-Score 100 %), neues Feature `ConferenceCallForSpeakers.feature` (Stammdaten anlegen, ersetzen und entfernen, ungültige Webseite und zu lange Beschreibung `400`,
  Sperre nach dem Öffnen `409`, öffentliche Sicht, Einreichung vor der Frist, sofortige Ablehnung nach der Frist `409`, asynchrone Ablehnung durch das Aggregat mit `SubmissionDeadlinePassed` bei zurückgestelltem Zeitgeber, Konferenzliste
  mit und ohne Fristablauf). Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-12:** Ein Logo (Datei-Upload gibt es im Projekt nicht). Die Eingabe der neuen Felder schon beim Anlegen im UI (die API nimmt sie an, das Formular „Konferenz erstellen“ bleibt unverändert; sie werden unter „Bearbeiten“ ergänzt).
Das Ändern von Beschreibung, Webseite, Hinweisen oder Frist nach dem Öffnen des Call for Speakers (seit G-15 behoben). Eine Prüfung der Frist gegen
heute oder gegen den Konferenzbeginn (seit G-13 behoben) und ein automatisches Schließen des Call for Speakers nach der Frist. Die Fristzeit gibt der Organizer in der Zeitzone seines Browsers ein, gespeichert wird sie als UTC-Zeitpunkt (Zeitzonen der Konferenz, vgl. G-10). Eine Erinnerung oder
Benachrichtigung vor Fristende (G-21; die Neuigkeiten aus G-03 betreffen nur Entscheidung und Zeitplan). Markdown oder Formatierung in Beschreibung und Hinweisen (reiner Text mit Zeilenumbrüchen).

**G-13 · Eingabevalidierung im Backend zu lax — ✅ behoben (16.12.2026)**
Per API akzeptiert: Talk-Typ mit Dauer `0`, `-5` und `100000` Minuten; Talk mit leerem Titel; Konferenz mit Datum in der
Vergangenheit; doppelter Konferenzname; Passwort `1` und die E-Mail `keine-mail` bei der Registrierung. Das UI fängt manches
(Pflichtfelder, Ende vor Beginn) ab, die API selbst nicht durchgängig.

**Umsetzung:** Formatfehler und unsinnige Werte antworten mit `400` (wie bisher alle `ArgumentException`s der Value Objects), Widersprüche zum Zustand mit `409`.
- **Talk-Typ-Dauer:** `Conference.DefineTalkType` verlangt 1 bis 720 Minuten (12 Stunden, `TalkType.MinDurationInMinutes` / `MaxDurationInMinutes`), sonst `400`. Das Ereignis-Replay prüft nichts, bestehende Talk-Typen bleiben lesbar.
- **Talk-Titel:** `Talk.Create` und `Talk.EditTitle` lehnen einen leeren oder nur aus Leerzeichen bestehenden Titel mit `400` ab. Die Prüfung sitzt bewusst im Aggregat und nicht im Konstruktor von `TalkTitle`:
  Ereignisse werden über diesen Konstruktor wiedergegeben, ein früher gespeicherter leerer Titel soll den Talk nicht unlesbar machen.
- **Konferenzdatum:** `Conference.Create` und `UpdateDetails` bekommen „jetzt“ übergeben (die Handler lesen es vom `TimeProvider`) und lehnen einen Beginn vor dem heutigen Tag (UTC-Kalendertag, wie die übrigen Tagesvergleiche des Aggregats) mit `400` ab.
  Beim Ändern gilt die Prüfung nur, wenn sich der Zeitraum ändert: eine Konferenz, deren Datum inzwischen verstrichen ist, lässt sich weiter in den übrigen Details korrigieren; sie lässt sich nur nicht auf ein anderes Datum in der Vergangenheit legen. Ohne Datum gibt es nichts zu prüfen.
- **Einreichungsfrist (aus G-12):** Die Frist darf nicht in der Vergangenheit liegen (beim Ändern nur, wenn sie geändert wird) und nicht nach dem Beginn der Konferenz (gleich dem Beginn ist erlaubt; geprüft, sobald beides gesetzt ist), sonst `400`.
- **Doppelter Konferenzname:** Der Name ist je Organizer eindeutig (ohne Beachtung von Groß-/Kleinschreibung und Leerzeichen am Rand); zwei Organizer dürfen denselben Namen verwenden. „Je Organizer“, damit ein Organizer weder erfährt, welche Entwürfe
  andere angelegt haben (vgl. ADR-7), noch einen Namen blockieren kann. Weil das Aggregat seine Geschwister nicht kennt, fragen `CreateConferenceCommandHandler`, `RenameConferenceCommandHandler` und `UpdateConferenceDetailsCommandHandler` den neuen `IConferenceNameLookup`
  (Domain; ein `*Lookup`, kein `*ReadModelRepository`; von `MongoDbConferenceReadModelRepository` über das Lesemodell der Konferenzen umgesetzt, gelöschte Konferenzen geben ihren Namen frei). Ein Treffer ist ein erwartbarer Ausgang und kein Verstoß einer Invariante:
  `Error.Conflict` (neu im Conference-BC, Antwort `409`), `CreateConferenceCommandHandler` liefert dafür jetzt ein `Result<ConferenceCreatedDto>`. Das Lesemodell hinkt dem Event Store um die Zustellzeit des Outbox-Dispatchers hinterher
  (Millisekunden): zwei Anfragen mit demselben Namen innerhalb dieses Moments können beide durchkommen (siehe „Bewusst nicht Teil“).
- **Registrierung:** `RegistrationRules` (Authentication) prüft vor dem Anlegen des Kontos die E-Mail-Adresse (eine Adresse der Form `name@domain.tld`, ohne Anzeigenamen und Leerzeichen, Domain mit Punkt, höchstens 254 Zeichen) und das Passwort
  (mindestens 8, höchstens 128 Zeichen, mindestens ein Buchstabe und eine Ziffer); sonst `400` mit `ErrorResponseDto` (wie die bestehende Meldung „User already exists“). Es gibt kein ASP.NET Identity; die Regeln sind bewusst einfach.
- **UI:** Registrierung, „Konferenz erstellen“, „Konferenz bearbeiten“ (Beginn und Frist; eine unveränderte, inzwischen verstrichene Angabe blockiert das Speichern nicht), Talk-Typen und Talk anlegen/bearbeiten prüfen dieselben Regeln vorab und zeigen die Meldung am Feld.
  Antwortet das Backend trotzdem mit einem Fehler, zeigt das UI dessen Meldung (`ProblemDetails.detail`, ohne den „(Parameter …)“-Zusatz von .NET) beziehungsweise bei `409` auf einen Konferenznamen „Du hast bereits eine Konferenz mit diesem Namen.“ Die Regeln stehen in `shared/lib/validation.ts`.
- **Tests:** Domain-Unit-Tests (`ConferenceInputValidationTests`, Ergänzungen in `TalkTests`, `ResultTests`; Mutation-Score 100 % für Conference und Talk), neue Features `ConferenceInputValidation.feature` (Dauer 0, -5, 721, 100000 `400`, 1 und 720 `201`; Datum gestern `400`, heute `201`;
  verstrichenes Datum bleibt bei übrigen Änderungen bearbeitbar; Frist in der Vergangenheit und nach dem Beginn `400`; doppelter Name `409`, Schreibweise, anderer Organizer, Umbenennen, Stammdaten) und `Registration.feature` (schwache Passwörter, ungültige E-Mail-Adressen) sowie
  Szenarien für leere Titel in `TalkManagement.feature`. **Bestehende Testdaten angepasst:** Konferenzen der Akzeptanztests liegen jetzt im Jahr 2099 statt 2027, damit sie nicht in die Vergangenheit rutschen; ein Szenario mit zwei gleichnamigen Konferenzen desselben Organizers benennt die zweite;
  Konferenzen mit abgelaufener Frist entstehen bei zurückgestelltem Zeitgeber (`AdjustableTimeProvider`).

**Bewusst nicht Teil von G-13:** Eine eindeutige Sperre über Prozesse oder gleichzeitige Anfragen hinweg (Name-Reservierung mit eindeutigem Index in der Datenbank); das Lesemodell genügt für den Normalfall, bestehende Konferenzen mit gleichem Namen bleiben unberührt (keine Migration).
Eine globale Eindeutigkeit der Namen. Eine Prüfung gegen die Zeitzone des Organizers (maßgeblich ist der UTC-Kalendertag; wer abends in einer westlichen Zeitzone „heute“ eintippt, kann vom UTC-Tag abweichen). Prüfungen weiterer Felder (Abstract, Tags, Raumnamen, Slots in der Vergangenheit),
eine Rolle der Registrierung (G-09, inzwischen teilweise behoben), E-Mail-Bestätigung, Passwort-Hashing mit Salt und Sperre häufiger Passwörter, Passwortprüfung bei der Anmeldung. Deutsche Fehlertexte aus dem Backend (seit G-18 behoben: die Meldungen der API bleiben englisch, das UI zeigt sie auf Deutsch).

**G-14 · Räume und Talk-Typen sind nur anlegen/löschen — ✅ teilweise behoben (16.12.2026)**
Kein Umbenennen oder Ändern der Dauer, keine Kapazität am Raum. Ein Raum, in dem Talks eingeplant sind, lässt sich seit G-08 nicht mehr löschen; einen Hinweis vorab gibt es nicht, nur die Meldung beim Löschen. Ein Talk-Typ lässt sich nur im Status „Entwurf“ löschen, wenn noch keine Einreichung existieren kann.

**Umsetzung:**
- **Raum bearbeiten:** `PUT /api/Conferences/{conferenceId}/rooms/{roomId}` (nur Organizer der Konferenz, `204`) ersetzt Name und Kapazität als Ganzes (`Conference.UpdateRoom`, neues Event `RoomUpdatedEvent`; eine fehlende Kapazität entfernt sie). Die Kapazität ist optional und gehört zum Raum (`Room.Capacity`, `RoomAddedEvent.Capacity` als neuer optionaler Parameter, Altereignisse lesen sich als „keine Angabe“); `POST .../rooms` nimmt sie ebenfalls an. Sie muss zwischen 1 und 10 000 Plätzen liegen (`Room.MinCapacity`/`MaxCapacity`), sonst `400` wie bei den übrigen Eingaben aus G-13. Der neue Name muss unter den Räumen der Konferenz eindeutig sein (ohne Beachtung von Groß-/Kleinschreibung, `409`). Unbekannter Raum und fremde Konferenz liefern `404`.
- **Gesperrt nach der Veröffentlichung (G-08):** Bei veröffentlichtem Programm lehnt das Aggregat jede Änderung am Raum ab (`409`, „The program has been published and can no longer be changed. Rooms can no longer be edited.“). In den übrigen Status gilt, wie beim Anlegen und Löschen von Räumen, keine weitere Statusbeschränkung.
- **Raum in Benutzung:** Ein Raum, in dem ein Talk eingeplant ist (auch ein abgelehnter mit altem Raum, wie beim Löschen), lässt sich nicht umbenennen (`409`), weil Zeitplan, Programm und die Sicht der Speaker den Raumnamen aus dem Zeitpunkt des Einplanens tragen; die Kapazität lässt sich weiter ändern. Nach dem Ausplanen geht das Umbenennen wieder.
- **Talk-Typ bearbeiten:** `PUT /api/Conferences/{conferenceId}/talk-types/{talkTypeId}` (`204`) ersetzt Name und Dauer (`Conference.UpdateTalkType`, neues Event `TalkTypeUpdatedEvent`). Dauer 1 bis 720 Minuten (`400`, wie G-13), Name je Konferenz eindeutig (`409`), wie beim Anlegen und Löschen nur im Status „Entwurf“ (`409`), unbekannter Talk-Typ `404`. Zusätzlich verweigert das Aggregat (`409`) eine Dauer, die länger ist als ein Slot, in dem schon ein Talk dieses Typs steht (Regel aus G-05, Slot nicht kürzer als der Talk-Typ). Im Status „Entwurf“ kann es noch keine Einreichungen geben; die Prüfung ist eine zweite Sicherung und nur über einen aus Ereignissen aufgebauten Zustand auslösbar (Domain-Unit-Test), nicht über die API.
- **Talk-Typ in Benutzung nicht löschbar:** Auch das war über die Statusregel („Entwurf“) schon ausgeschlossen. `RemoveTalkType` prüft jetzt zusätzlich ausdrücklich, ob ein eingereichter Talk den Typ verwendet (`409`).
- **Lesemodell:** `GET /api/Conferences/{id}/rooms` liefert zusätzlich `capacity`; zwei neue Event-Handler (`RoomUpdatedEventHandler`, `TalkTypeUpdatedEventHandler`) pflegen `conference_readmodels`.
- **UI:** Die Seite „Räume“ zeigt die Kapazität hinter dem Namen („Saal Elbe · 120 Plätze“), hat das Feld „Plätze“ beim Anlegen und die Aktion **Bearbeiten** (Name und Kapazität, mit Prüfung vorab). Bei Räumen mit eingeplanten Talks steht darunter, wie viele es sind; **Löschen** ist deaktiviert, und der Name ist im Bearbeiten-Formular gesperrt. Nach der Veröffentlichung ist **Bearbeiten** deaktiviert, und ein Hinweis sagt es. Die Seite „Talk-Typen“ hat **Bearbeiten** (Name und Dauer); die Schaltflächen bleiben außerhalb des Entwurfs deaktiviert und nennen den Grund. Der Zeitplan-Editor zeigt die Kapazität am Raumnamen in der Kopfzeile des Rasters. Fehlermeldungen des Servers erscheinen im Hinweis.
- **Tests:** Domain-Unit-Tests (`ConferenceRoomAndTalkTypeEditingTests`, Ergänzungen in `RoomTests`; Mutation-Score 100 %), Gherkin-Szenarien in `ConferenceRooms.feature` (Kapazität beim Anlegen, Grenzwerte, Umbenennen, Kapazität ändern und entfernen, doppelter Name, `404`, Raum in Benutzung, nach dem Ausplanen), neues `ConferenceTalkTypes.feature` (Umbenennen, Dauer, Grenzwerte, doppelter Name, nach dem Öffnen des Call `409`, `404`) und ein Szenario in `ConferencePublishedProgram.feature`. Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-14:** Das Umbenennen eines Raums mit eingeplanten Talks (dafür müsste der neue Name in die Sicht der Konferenz auf die Talks und in die Einreichungen der Speaker nachgezogen werden; bis dahin hilft Ausplanen, Umbenennen, Neu-Einplanen). Das Ändern von Talk-Typen nach dem Öffnen des Call for Speakers (die Regel „nur im Entwurf“ bleibt unverändert, ein Hinweis auf Talk-Typen in Benutzung im UI entfällt deshalb, weil im Entwurf keine Einreichungen existieren). Kapazitätsprüfung gegen Zuhörerzahl oder Anmeldungen (es gibt keine Anmeldungen) und Anzeige der Kapazität im öffentlichen Programm. Weitere Raumdetails (Ausstattung, Stockwerk) und eine Reihenfolge der Räume. Englische Fehlertexte aus dem Backend (seit G-18 im UI deutsch). Die Screenshots `06-talk-typen.png` und `07-raeume.png` im Handbuch zeigen noch die Oberfläche vor G-14.

**G-15 · Konferenz nach Öffnen des Call for Speakers nicht mehr korrigierbar — ✅ behoben (16.12.2026)**
Ab diesem Status steht „Nicht bearbeitbar“ (Screenshot `08-call-for-speakers-geoeffnet.png`). Tippfehler in Name, Datum oder Ort
lassen sich dann nicht mehr beheben, auch nicht für die Veröffentlichung. Das gilt seit G-12 auch für Beschreibung, Webseite, Hinweise für Speaker und Einreichungsfrist; die Frist muss also vor dem Öffnen feststehen.

**Umsetzung:**
- **Bis zur Veröffentlichung korrigierbar:** `Conference.Rename` (`PUT /api/Conferences/{id}/name`) und `Conference.UpdateDetails` (`PUT /api/Conferences/{id}/details`) prüfen nicht mehr „nur im Status `Draft`“, sondern lehnen erst nach der Veröffentlichung des Programms
  mit `409` ab (`EnsureDetailsAreEditable`; die Meldung nennt weiter „cannot be edited“ und dass das Programm veröffentlicht ist). Das gilt für Name, Datum, Veranstaltungsort, Adresse, Beschreibung, Webseite, Hinweise für Speaker und Einreichungsfrist, im Status
  `CallForSpeakers`, `CallForSpeakersClosed` und weiter `Draft`. Talk-Typen und Räume folgen unverändert den Regeln aus G-14 (Talk-Typen nur im Entwurf, Räume bis zur Veröffentlichung).
- **Datum verschieben:** Ändert sich der Zeitraum, prüft das Aggregat (`EnsureScheduleFitsConferenceDays`), ob jeder Zeitslot und jeder eingeplante Talk (auch ein abgelehnter mit altem Slot) noch an einem Tag der Konferenz liegt (UTC-Kalendertage, dieselbe Regel wie in G-05);
  sonst `409` („time slots or scheduled talks lie outside“). Wer die Tage verlegen will, muss die Slots entfernen und die Talks ausplanen oder neu einplanen. Das gilt auch im Entwurf (dort gab es die Prüfung bisher nicht, Zeitslots können aber schon im Entwurf angelegt werden); eine Konferenz,
  die ihren Zeitraum behält, wird nie dadurch blockiert. Die Prüfung „Beginn nicht in der Vergangenheit“ und die Fristprüfung aus G-13 gelten unverändert und nur bei Änderung (`400`); der doppelte Konferenzname bleibt `409`.
- **Daten und Adresse bleiben vollständig:** Das Öffnen des Call for Speakers verlangt Datum, Veranstaltungsort und vollständige Adresse. Damit eine Korrektur das nicht wieder aushöhlt, lehnt `UpdateDetails` außerhalb des Entwurfs mit `409` ab, wenn eine bisher vollständige Konferenz
  Datum, Ort oder einen Teil der Adresse verlöre („cannot be removed“). Eine Konferenz, die den Entwurf noch vor dieser Regel verlassen hat und unvollständig ist, darf alles ergänzen und wird nicht blockiert.
- **Andere Kontexte:** Das war bereits ereignisgesteuert und musste nicht ergänzt werden: `ConferenceRenamedEvent` und `ConferenceDetailsUpdatedEvent` pflegen das Lesemodell der Konferenz (Programm, öffentliche Konferenzliste, Kalenderexport lesen es) und das Replikat des Talk-BC
  (`talk_conference_replica`: Name für die Einreichungsliste der Speaker, Einreichungsfrist für die sofortige Ablehnung, versionsgeschützt). Weitere Kopien von Name, Datum oder Ort gibt es nicht; Zeit und Raum eines Talks in den Lesemodellen ändern sich durch eine Datumsänderung nie, weil das Datum nur
  verschoben werden darf, solange sie auf den Konferenztagen liegen. Neu abgesichert ist das durch Akzeptanztests: Umbenennen über beide Endpunkte erscheint in der Einreichungsliste des Speakers, und eine nach hinten verlegte Frist lässt eine Einreichung wieder zu (das Talk-BC kennt die neue Frist).
- **UI:** Auf der Übersichtsseite der Konferenz stehen **Bearbeiten** und der Stift zum Umbenennen jetzt bis zur Veröffentlichung zur Verfügung; danach steht dort weiter „Nicht bearbeitbar“. Die Seite „Konferenz bearbeiten“ zeigt nach der Veröffentlichung den gesperrten Zustand mit Begründung. Ist der Call for Speakers geöffnet oder
  geschlossen, sind Datum, Ort und Adresse Pflichtfelder im Formular (die Regel aus der vorigen Aufzählung). Antworten des Backends (zum Beispiel Slots außerhalb der neuen Tage) erscheinen im Hinweis; „Du hast bereits eine Konferenz mit diesem Namen.“ nur noch bei einem doppelten Namen und nicht mehr bei jedem `409`.
- **Tests:** Domain-Unit-Tests (`ConferenceCorrectionTests`, Anpassungen in `ConferenceTests`; Mutation-Score 100 %), neues Feature `ConferenceCorrection.feature` (Name, Datum und Ort nach dem Öffnen und Schließen, Call-Angaben, Weitergabe an das Talk-BC, Fristverlängerung, Datum mit Slot und mit eingeplantem Talk, Daten nicht entfernbar,
  Vergangenheit `400`, doppelter Name), ein Szenario in `ConferencePublishedProgram.feature` (nach der Veröffentlichung `409`); das Szenario „nach dem Öffnen nicht änderbar“ in `ConferenceCallForSpeakers.feature` entfällt. Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-15:** Die Konferenz nach der Veröffentlichung zu korrigieren (Name, Datum, Ort bleiben dann gesperrt, siehe G-08; es gäbe keine Benachrichtigung der Besucher, die das Programm schon kennen). Das automatische Verschieben von Zeitslots und eingeplanten Talks, wenn das Datum der Konferenz
wandert (bisher müssen sie vorher entfernt oder ausgeplant werden). Ein Hinweis im Formular, wie viele Slots und Talks ein neues Datum blockieren, und eine Benachrichtigung der Speaker über Änderungen von Name, Datum oder Ort (G-03 meldet nur Entscheidung und Zeitplan). Das Ändern von Talk-Typen nach dem Öffnen (G-14). Der Screenshot
`08-call-for-speakers-geoeffnet.png` ist neu aufgenommen und zeigt eine andere Konferenz („DevConf Ost 2027“) als die übrigen Bilder des Handbuchs.

**G-16 · Review-Prozess minimal — ✅ teilweise behoben (16.12.2026)**
Ein Organizer pro Konferenz (kein Team), keine Bewertungen/Kommentare, keine Warteliste, keine Mehrfach-Reviewer.

**Umsetzung:**
- **Interne Bewertung:** Der Organizer kann je Einreichung eine Bewertung von 1 bis 5 Sternen und einen Kommentar speichern (`PUT /api/Conferences/{conferenceId}/talks/{talkId}/review`, Body `{ "rating": 4, "comment": "…" }`, beide Felder optional). Eine Bewertung ersetzt die vorherige als Ganzes; ohne Bewertung und Kommentar ist sie zurückgenommen. Neue Value Objects `ReviewRating` (1 bis 5, sonst `400`) und `ReviewComment` (höchstens 2000 Zeichen, Leerraum an den Rändern entfällt, leer zählt als kein Kommentar). `Conference.ReviewTalk` erzeugt `TalkReviewedEvent` (Rating, Comment); unbekannte Einreichung `404`, fremde Konferenz `404`, Speaker `403`. Eine Sperre nach der Veröffentlichung gibt es bewusst nicht, die Bewertung ist eine Arbeitsnotiz des Organizers und ändert weder Entscheidung noch Programm.
- **Nur für Organizer:** Die Bewertung steht ausschließlich im Lesemodell des Conference-BC (`ConferenceTalkDocument.Rating`/`ReviewComment`, Mongo `rating`/`reviewComment`, gepflegt vom neuen `TalkReviewedEventHandler`) und in `GET /api/Conferences/{id}/talks` (nur Organizer, `rating`, `reviewComment`). Sie wird nie ins Talk-BC projiziert und steht weder in den Einreichungen des Speakers, in „Meine Talks“, im Programm noch im Zeitplan; die Akzeptanztests prüfen das an den JSON-Antworten und am Submission-Dokument in der Datenbank.
- **Filtern und Sortieren:** `GET /api/Conferences/{id}/talks` nimmt die optionalen Parameter `status` (`Submitted`, `Accepted`, `Rejected`, `Waitlisted`), `minRating` (1 bis 5) und `sort=rating` (beste Bewertung zuerst, unbewertete zuletzt; sonst Reihenfolge der Einreichung) entgegen; unbekannte Werte `400`. Gefiltert wird in der Datenbankabfrage vor dem Seitenschnitt (`ConferenceTalkFilter`), `totalCount` zählt nur die Treffer. Damit filtert der Reiter-Filter der Seite jetzt serverseitig über alle Seiten statt nur über die geladene Seite.
- **Warteliste:** Neue Entscheidung `Waitlisted` (`PUT /api/Conferences/{conferenceId}/talks/{talkId}/waitlist`, `Conference.WaitlistTalk`, `TalkWaitlistedEvent`, `TalkStatus.Waitlisted`). Sie ist wie Annehmen und Ablehnen jederzeit bis zur Veröffentlichung änderbar (Warteliste → Annehmen/Ablehnen und zurück) und danach gesperrt (`409`, `EnsureProgramIsNotPublished`). Eine Einreichung auf der Warteliste gehört nicht zum Programm, lässt sich nicht einplanen (`409`, „Only accepted talks can be scheduled“), belegt keinen Raum, zählt nicht für die Veröffentlichungsprüfung und lässt sich vom Speaker zurückziehen. Eine Begründung der Ablehnung entfällt, wenn eine Einreichung auf die Warteliste gesetzt wird.
- **Projektion Talk-BC:** `SubmissionStatus.Waitlisted`, neuer `TalkWaitlistedEventHandler` über den gemeinsamen `TalkSubmissionStatusUpdater` (versionsgeschützt wie die anderen Entscheidungen, setzt `DecisionChangedAt`; die Warteliste erscheint damit als Neuigkeit aus G-03 und in der Zahl neben „Meine Talks“). Die Stellen, die den Status auswerten, wurden einzeln geprüft: Programm und Kalenderexport (nur `Accepted` mit Zeit), Zeitplan (nur `Accepted` ziehbar, Anzeige „Warteliste“), Veröffentlichungsprüfung und Zähler der Konferenz (nur `Accepted`), Replikat „ist im veröffentlichten Programm“ (nur `Accepted`), Zurückziehen (alles außer `Accepted` und `Pending`), Benachrichtigungen aus G-03.
- **UI:** In der Einreichungsliste (`OrganizerProposalsPage.tsx`) gibt es den Reiter **Warteliste**, die Spalte **Bewertung** (z. B. „4 ★“), die Auswahlfelder **Bewertung** (Alle, ab 1 bis ab 5 Sterne) und **Sortierung** („Einreichung“, „Beste Bewertung zuerst“) und die Schaltfläche **Warteliste** in Tabelle und Detail-Sheet. Das Detail-Sheet hat den Abschnitt **Interne Bewertung** mit fünf Sternen, **Interner Kommentar** (Zähler bis 2000) und **Bewertung speichern**. Die Statusanzeige für Speaker heißt „Warteliste“ (`SubmissionStatusBadge`), eine Einreichung auf der Warteliste ist von ihnen zurückziehbar.
- **Tests:** Domain-Unit-Tests (`ConferenceWaitlistTests`, `ConferenceReviewTests`, `ReviewRatingTests`, `ReviewCommentTests`; Mutation-Score 100 %), Gherkin-Szenarien in `TalkWaitlist.feature` (Speaker und Co-Speaker sehen die Warteliste, später annehmen und ablehnen, Begründung entfällt, Neuigkeit, nicht einplanbar, nicht im veröffentlichten Programm, nur Wartelisten-Talks blockieren die Veröffentlichung, Sperre nach Veröffentlichung, Zurückziehen, fremder Organizer `404`, Speaker `403`, Filter) und `ConferenceTalkReview.feature` (Bewertung und Kommentar, ersetzen, zurücknehmen, Leerraum, 2000 und 2001 Zeichen, Sterne außerhalb 1 bis 5, Entscheidung unberührt, Speaker und Co-Speaker sehen nichts, nicht im Programm, nach Veröffentlichung weiter möglich, fremder Organizer `404`, Speaker `403`, Sortieren und Filtern, ungültige Filterwerte `400`). Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-16:** Mehrere Reviewer und eine Team-Verwaltung (je Konferenz bleibt es ein Organizer; es gibt weder Bewertungen mehrerer Personen noch einen Durchschnitt, Rollen oder Zuweisungen), ein Verlauf früherer Bewertungen (sichtbar ist nur die letzte; die Ereignisse im Event Store bleiben erhalten), Bewertungskriterien oder Vorlagen, eine Pflicht zur Bewertung vor der Entscheidung, die Sortierung der Liste nach weiteren Feldern, eine Sperre der Bewertung nach der Veröffentlichung, eine Reihenfolge oder Nachrückregel der Warteliste (sie ist eine ungeordnete Menge; es gibt kein automatisches Nachrücken und keine Wartelisten-Position), eine Begründung oder Rückfrage beim Setzen auf die Warteliste und eine Mail an den Speaker (G-03, bewusst nicht Teil). Neue Screenshots sind nicht aufgenommen; die vorhandenen Bilder im Handbuch bleiben richtig, zeigen die neuen Elemente (Spalte „Bewertung“, Reiter „Warteliste“, Abschnitt „Interne Bewertung“) aber nicht.

**G-17 · Speaker-Daten minimal — ✅ behoben (16.12.2026)**
Profil nur aus Vor-/Nachname und Biografie (kein Foto, keine Firma, keine Links). Talk nur aus Titel, Abstract und Tags
(keine Sprache, kein Level, keine Hinweise an den Organizer). Co-Speaker werden ohne Zustimmung eingetragen.

**Umsetzung:**
- **Speaker-Profil:** `POST`/`PUT /api/Speakers/profile` nehmen die optionalen Felder `company`, `website` und `links` entgegen; `GET /api/Speakers/profile` und `GET /api/Speakers/{id}` liefern sie. Neue Value Objects `SpeakerCompany` (höchstens 100 Zeichen), `SpeakerLink` (absolute `http`- oder `https`-URL, höchstens 200 Zeichen; `javascript:` und relative Pfade werden abgelehnt) und `SpeakerLinks` (die Website plus höchstens drei weitere Links); Leerraum an den Rändern entfällt, leer zählt als nicht angegeben, ein Verstoß ist `400`. Ein Update ersetzt die Angaben als Ganzes. `SpeakerProfileCreatedEvent` und `SpeakerProfileUpdatedEvent` tragen `Company`, `Website` und `Links` als optionale Felder mit Vorgabewert, alte Ereignisse lesen sich als „nicht angegeben“.
- **Talk-Angaben:** `POST /api/Talks` und `PUT /api/Talks/{id}` nehmen die optionalen Felder `language` (`German` oder `English`), `level` (`Beginner`, `Intermediate` oder `Expert`) und `organizerNotes` (höchstens 2000 Zeichen) entgegen; unbekannte Werte und zu lange Hinweise sind `400`. Sprache und Level werden als Namen geprüft, nicht als Zahlen (`TalkLanguage`, `TalkLevel`, `OrganizerNotes`, zusammengefasst im Value Object `TalkDetails`); `german` oder `2` gelten nicht. Das Bearbeiten ersetzt die drei Angaben als Ganzes (`TalkDetailsEditedEvent`). `TalkCreatedEvent` und `TalkSubmittedToConferenceEvent` tragen sie als optionale Felder.
- **Anzeige für den Organizer:** Die Einreichung friert Sprache, Level und Hinweise zusammen mit Firma und Links des Speakers und der Co-Speaker ein (Snapshot beim Einreichen, ADR-5; es gibt keine Subscription auf spätere Änderungen, eine spätere Profiländerung erreicht eine bestehende Einreichung nicht). `GET /api/Conferences/{id}/talks` liefert dafür `language`, `level`, `organizerNotes`, `speakerCompany`, `speakerLinks` und je Co-Speaker `company` und `links` (die Website steht in der Linkliste vorn). Das Detail-Sheet in `OrganizerProposalsPage.tsx` zeigt sie.
- **Öffentliches Programm:** `GET /api/Conferences/{id}/program` liefert zusätzlich `language` und `level`, das Detail im Programm zeigt „Sprache und Level“. Die Hinweise an den Organizer sowie Firma und Links stehen nie im Programm und nicht in den Einreichungen des Speakers; die Akzeptanztests prüfen das an den JSON-Antworten.
- **Co-Speaker nur mit Zustimmung:** `POST /api/Talks/{id}/co-speakers` lädt ein (der Pfad bleibt, `204`) und trägt nicht mehr ein. Neue Ereignisse `CoSpeakerInvitedEvent`, `CoSpeakerInvitationDeclinedEvent` und `CoSpeakerInvitationWithdrawnEvent`; die Zustimmung erzeugt das bisherige `CoSpeakerAddedEvent`, deshalb zählen bestehende Co-Speaker als zugestimmt und alte Ereignisse bleiben gültig. `POST /api/Talks/{id}/invitation/accept` und `/decline` beantwortet nur der Eingeladene, jeder andere (auch der Owner) und ein gelöschter Talk liefern `404` (ADR-7); eine beantwortete oder zurückgezogene Einladung lässt sich nicht noch einmal beantworten. `GET /api/Talks/invitations` listet die offenen Einladungen des Speakers. `DELETE /api/Talks/{id}/co-speakers/{speakerId}` zieht eine offene Einladung zurück oder entfernt einen Co-Speaker. Offene Einladungen zählen zum Maximum von drei Co-Speakern; eine abgelehnte oder zurückgezogene gibt den Platz frei und lässt sich erneuern. Ein Eingeladener sieht den Talk erst nach der Zustimmung (nicht in „Meine Talks“, `GET /api/Talks/{id}` liefert `404`), erscheint nirgends im Programm und beim Organizer und gehört nicht zur Einreichung; wer erst nach dem Einreichen zustimmt, erreicht eine bestehende Einreichung nicht (G-10, unverändert).
- **Hinweis in der Anwendung:** `GET /api/Talks/notifications` liefert zusätzlich `invitationCount`; die Zahl neben „Meine Talks“ ist die Summe aus Neuigkeiten (G-03) und offenen Einladungen. „Meine Talks“ zeigt oben den Abschnitt **Einladungen** mit **Annehmen** und **Ablehnen**.
- **UI:** `SpeakerProfilePage.tsx` hat die Felder **Firma / Organisation**, **Website** und **Weitere Links** (bis zu drei, mit **Link hinzufügen** und **Entfernen**); `NewTalkPage.tsx` und `EditTalkPage.tsx` die Auswahlfelder **Sprache** (Deutsch, Englisch) und **Level** (Einsteiger, Fortgeschritten, Experte) und **Hinweise an den Organizer** mit Zähler bis 2000. Die Prüfregeln stehen in `validation.ts` neben denen des Backends. Auf der Talk-Detailseite heißt es **Co-Speaker einladen** (Schaltfläche **Einladen**), ein Eingeladener steht mit **Einladung offen** und **Zurückziehen** in der Liste.
- **Tests:** Domain-Unit-Tests (`SpeakerCompanyTests`, `SpeakerLinkTests`, `SpeakerLinksTests`, `OrganizerNotesTests`, `TalkDetailsTests`, `TalkCoSpeakerInvitationTests`, Anpassungen in `SpeakerTests` und `TalkTests`; Mutation-Score 100 %); Gherkin-Szenarien in `TalkCoSpeakers.feature` (neu geschrieben für den Einladungsablauf: einladen, annehmen, ablehnen, zurückziehen, nur der Eingeladene antwortet, doppelt beantworten, Maximum samt offener Einladungen, Platz freigeben, Snapshot beim Einreichen und spätere Zustimmung), `SpeakerProfileDetails.feature` (anlegen, ersetzen, Leerraum, ungültige URL, Länge, Anzahl, Snapshot, Co-Speaker beim Organizer) und `TalkDetails.feature` (Sprache, Level und Hinweise anlegen und bearbeiten, ungültige Werte `400`, Snapshot, Programm zeigt Sprache und Level, nie die Hinweise); die übrigen Features laden nun ein und lassen zustimmen. Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-17:** Ein Foto des Speakers (Upload, Speicherung und Größenbegrenzung wären ein eigenes Thema; das Profil bleibt textuell). Das Speaker-Profil im öffentlichen Programm (Firma und Links sieht nur der Organizer). Links nach Art (Twitter, LinkedIn, GitHub): es gibt eine Website und bis zu drei weitere Links ohne Typ. Weitere Felder wie Land, Pronomen oder Reisekosten. Eine Mail zur Einladung (G-03, bewusst nicht Teil; die Einladung zeigt sich als Zahl neben „Meine Talks“ und im Abschnitt „Einladungen“). Dass ein Co-Speaker den Talk von sich aus verlässt (nur der Owner entfernt). Eine erneute Einladung, die eine bestehende Einreichung nachträglich ergänzt (Snapshot-Regel, ADR-5; wer nach dem Einreichen zustimmt, erreicht die Einreichung nicht). Ein Ablauf der Einladungen nach einer Frist. Dass sich die Hinweise an den Organizer pro Konferenz unterscheiden (sie gehören zum Talk und werden mit jeder Einreichung eingefroren). Neue Screenshots sind nicht aufgenommen; die Bilder zum Profil und zum Talk zeigen die neuen Felder nicht, und die beiden Bilder zu den Co-Speakern (`20-co-speaker-suche.png`, `21-co-speaker-hinzugefuegt.png`) zeigen noch die frühere Beschriftung („Co-Speaker hinzufügen“, „Hinzufügen“) ohne Einladungsablauf.

### Niedrig

**G-18 · Sprache und Fehlertexte — ✅ behoben (17.12.2026)**
Einzelne API-Fehlertexte erschienen im UI englisch, vor allem die `409`-Meldungen der Planung, der Sperren nach der Veröffentlichung und der Statuswechsel (rohes `detail` des ProblemDetails als Toast, zum Beispiel „The room 'Saal Elbe' is already taken by another talk at this time.“, Screenshot `26-zeitplan-doppelbelegung-abgelehnt.png`).
Der Status `Submitted` in der Einreichungsliste des Organizers ist seit G-02 deutsch („Ausstehend“).

**Umsetzung:** Die Meldungen der API bleiben englisch (für API-Clients und Logs, die Gherkin-Tests prüfen sie weiter); das UI zeigt sie nie roh an, sondern immer einen deutschen Text aus **einer** Stelle.
- **Zentrale Abbildung im Frontend:** `shared/lib/apiError.ts` mit `apiErrorText(error)`; jede Seite, die einen fehlgeschlagenen Aufruf meldet, nutzt sie (Konferenz anlegen, umbenennen, bearbeiten, löschen und Status ändern, Räume, Talk-Typen, Zeitslots, Einplanen und Ausplanen, Annehmen/Ablehnen/Warteliste/Bewertung, Talk anlegen, bearbeiten und löschen, Einreichen, Zurückziehen, Registrieren). Die Reihenfolge: (1) der stabile `errorCode`, (2) ein Muster auf dem englischen `detail` für die Regeln der Domäne (ihre Meldungen nennen Räume, Status oder Zahlen, die der deutsche Text wiederholt; rund 80 Meldungen abgedeckt), (3) ein allgemeiner deutscher Text je HTTP-Status (`400`, `401`, `403`, `404`, `409`, `5xx`, sonst allgemein). Was kein Muster trifft (zum Beispiel eine künftig umformulierte Meldung), erscheint dadurch als allgemeiner deutscher Text und nie auf Englisch. Das ersetzt die Hilfsfunktionen `problemDetail` und `conferenceSaveError` aus `validation.ts` und die Einzelfälle in den Seiten.
- **Stabile Fehlercodes im Backend (rückwärtskompatibel):** `ProblemDetails` bekommt, wo das UI Fälle unterscheiden muss, die Erweiterung `errorCode` (`ProblemDetailsExtensions.ErrorCode`); `ErrorResponseDto` der Registrierung hat das neue optionale Feld `errorCode`. `Error` (Conference- und Talk-BC) trägt dafür den optionalen `Code`, `ResultExtensions` reicht ihn weiter. Codes: `conference-name-taken`, `speaker-profile-required`, `talk-in-published-program`, `conference-not-accepting-submissions`, `submission-accepted`, `submission-not-confirmed`, `co-speaker-profile-not-found` (je BC in `ErrorCodes.cs` der Application-Projekte) sowie für Registrierung und Anmeldung `organizer-registration-disabled`, `invitation-code-required`, `invitation-code-invalid`, `email-required`, `email-invalid`, `password-too-weak`, `password-too-long`, `email-already-registered`, `invalid-credentials` (`AuthenticationErrorCodes`; `RegistrationRules` liefert dafür `RegistrationRefusal` mit Code und Meldung). Die Domänenregeln (`DomainException` und die Wertobjekte) tragen bewusst keinen Code, siehe unten.
- **UI-Folgen:** Die fragile Erkennung des Wortes „configured“ bei der Organizer-Registrierung (G-09) liest nun den Code. Eine bereits registrierte E-Mail-Adresse meldet das Registrierformular jetzt („Diese E-Mail-Adresse ist bereits registriert.“) statt der allgemeinen Meldung. Einreichen und Zurückziehen nennen den konkreten Grund (Call for Speakers geschlossen, Talk bereits eingereicht, von der Konferenz angenommen, Eingang noch nicht bestätigt, Teil des veröffentlichten Programms) statt eines Sammeltextes. Löschen einer Konferenz und Entfernen eines Zeitslots, die bisher ohne Grund scheiterten, nennen ihn. Die Fehlerseite (`ErrorBoundary`) zeigt einen festen deutschen Text statt der technischen Meldung (sie steht in der Konsole). Eine Prüfung aller Meldungen der Backend-Quellen (Domäne, Application, Wertobjekte) gegen die Abbildung ergab für jede entweder einen deutschen Text oder einen Code.
- **Tests:** Domain-Unit-Tests für `Error.Code` (`ResultTests` in Conference und Talk, Mutation-Score 100 %); neue Gherkin-Assertion `Then the refusal carries the error code "…"` (`ErrorCodeSteps`) in den bestehenden Szenarien zu Registrierung (schwaches Passwort, ungültige und leere E-Mail-Adresse, doppelte Adresse, fehlender, falscher und abgeschalteter Einladungscode), doppeltem Konferenznamen (Anlegen und Umbenennen), Talk ohne Speaker-Profil, Einreichen nach Ende des Call for Speakers, Zurückziehen eines angenommenen Talks und eines Talks im veröffentlichten Programm, Ändern und Löschen eines Talks im veröffentlichten Programm und Einladen eines Speakers ohne Profil. Das Frontend hat keine Tests (kein Framework im Projekt); die Abbildung wurde einmalig gegen alle Meldungen des Backends geprüft und im Browser an Registrierung, Räumen und dem Zeitplan-Editor.

**Bewusst nicht Teil von G-18:** Mehrsprachigkeit des UI oder der API (die Antwort richtet sich nicht nach `Accept-Language`; die API bleibt englisch). Codes für alle Domänenregeln (`DomainException`, Wertobjekte): sie hätten jede Wurfstelle der Domäne und deren 100-%-Mutationstests berührt; die Regeln sind über Muster abgebildet, und eine umformulierte Meldung fällt auf den allgemeinen deutschen Text des Status zurück, bis die Abbildung nachgezogen wird (Hinweis dazu in `.agents/frontend.md`). Parameter in den Meldungen, die nur ein Code liefern könnte (zum Beispiel die Namen in Räumen). Eine automatische Prüfung der Abbildung gegen das Backend (es gibt keine Frontend-Tests). Netzwerkfehler (Server nicht erreichbar) haben keine eigene Meldung. Die Meldungen von ASP.NET bei formal ungültigen Anfragen (`400` ohne `detail`) erscheinen als „Die Eingaben sind ungültig.“. Der Screenshot `26-zeitplan-doppelbelegung-abgelehnt.png` ist neu aufgenommen; die übrigen Bilder zeigen keine englischen Fehlertexte.

**G-19 · Rücksprung nach Login — ✅ behoben (17.12.2026)**
Wer als Speaker eine Organizer-URL aufrief, wurde zum Login geleitet und landete danach auf „Kein Zugriff“ (`/forbidden`, Screenshot `39-kein-zugriff.png`), einer Sackgasse mit nur einem Link zur Startseite. Das Rücksprungziel steckte außerdem nur im Router-Zustand: Es ging beim Neuladen des Logins verloren, enthielt keine Query-Parameter und wurde auf dem Weg über „Registrieren“ nicht weitergegeben.

**Umsetzung (nur Frontend):**
- **Rücksprungziel in der URL:** `ProtectedRoute` leitet nach `/login?next=<Pfad>` (Pfad mit Query und Fragment, URL-kodiert); `shared/lib/returnPath.ts` bündelt das Lesen und Schreiben. Die Anmeldung führt danach zu `next`, die Registrierung ebenso (Anmelden und Registrieren reichen das Ziel aneinander weiter). Auch die Weiterleitung bei einem abgelaufenen Token (`401`, `shared/api/client.ts`) merkt sich die aufgerufene Seite.
- **Nur interne Pfade:** `safeReturnPath` akzeptiert nur Werte, die mit `/` beginnen, nicht mit `//`, ohne Backslash und ohne Steuerzeichen, die beim Auflösen gegen den eigenen Ursprung dort bleiben und nicht `/login` oder `/register` sind. Absolute URLs (`https://…`), `//host`, `/\host` und `javascript:` ergeben kein Ziel (Rückfall auf die Startseite), es gibt keinen Open Redirect. Die Prüfung gilt beim Lesen (`LoginPage`, `RegisterPage`, `ForbiddenPage`) und beim Schreiben.
- **„Kein Zugriff“ ohne Sackgasse:** `RoleGuard` übergibt die gewünschte Seite an `/forbidden`. Die Seite heißt jetzt „Kein Zugriff“ (statt „403“) und bietet für Angemeldete einen Link zur eigenen Startseite („Zu Meine Talks“ beim Speaker, „Zur Verwaltung“ beim Organizer), **Mit anderem Konto anmelden** (meldet ab und führt zum Login mit der gewünschten Seite als Ziel) und „Zur Startseite“.
- **Tests:** Das Frontend hat keine Tests (kein Framework im Projekt); geprüft im Browser: geschützte URL mit Query ohne Anmeldung, Anmeldung als Organizer führt zur Seite zurück (mit Query), Registrierung als Organizer ebenso, Speaker auf einer Organizer-URL landet auf „Kein Zugriff“, „Mit anderem Konto anmelden“ führt zum Login mit dem Ziel; die Prüffunktion wurde zusätzlich mit Angriffswerten (`https://evil.example`, `//evil.example`, `/\evil.example`, `javascript:…`, `/login`) ausgeführt. Der Screenshot `39-kein-zugriff.png` ist neu aufgenommen.

**Bewusst nicht Teil von G-19:** Eine Weiterleitung eines Speakers auf die passende Speaker-Seite oder ein Hinweis, mit welcher Rolle die Seite erreichbar wäre (die Seite „Kein Zugriff“ nennt keine Rolle). Eine Startseite je Rolle direkt nach der Anmeldung ohne Rücksprungziel (es bleibt die öffentliche Startseite). Ein Hinweistext auf der Anmeldeseite, dass die Anmeldung zu einer bestimmten Seite zurückführt. Das Abmelden auf einer geschützten Seite führt weiter zur Anmeldung (mit dieser Seite als Ziel) statt zur Startseite; das war schon vorher so.

**G-20 · Konsolenfehler — ✅ behoben (17.12.2026)**
`GET /api/Speakers/profile` lieferte `404`, solange es noch kein Profil gab. Das war erwartetes Verhalten, aber der Browser meldet jede `4xx`-Antwort als Fehler in der Konsole, bei jedem Aufruf der Profilseite. Dasselbe passierte bei einem Speaker ohne Profil mit `GET /api/Talks/notifications` (die Zahl neben „Meine Talks“, bei jedem Seitenwechsel und alle 30 Sekunden) sowie mit `GET /api/Talks/my-talks` und `GET /api/Talks/invitations` auf der Seite „Meine Talks“.

**Umsetzung (nur Backend, das Frontend blieb unverändert):**
- **Eigenes Profil:** `GET /api/Speakers/profile` antwortet ohne Profil mit `204 No Content` statt `404` (`SpeakersController`; der Query-Handler bleibt bei `Error.NotFound`, das der Controller für diesen einen Endpunkt als „noch kein Profil“ wertet). Das Profil ist die einzige Ressource, die jeder Speaker anfangs nicht hat. Das Frontend wertet ein fehlendes `data` ohnehin als „kein Profil“ (`SpeakerProfilePage`, `TalkDetailPage`); der generierte Client kennt `204` nun in `openapi.json`/`openapi.d.ts`.
- **Neuigkeiten, Talks und Einladungen:** Ein Speaker ohne Profil hat keine Talks und keine Einladungen. `GET /api/Talks/notifications` liefert `0`/`0`, `GET /api/Talks/my-talks` eine leere Seite (`totalCount` 0) und `GET /api/Talks/invitations` eine leere Liste, jeweils mit `200` (`GetTalkNotificationsQueryHandler`, `GetMyTalksQueryHandler`, `GetCoSpeakerInvitationsQueryHandler`; nur der Fehler `speaker-profile-required` wird so beantwortet). Schreibende Aufrufe (zum Beispiel einen Talk anlegen) melden ohne Profil weiterhin `404` mit „Lege zuerst dein Speaker-Profil an.“, denn dort hat der Speaker etwas Unzulässiges versucht.
- **Rückwärtskompatibilität:** Nur Clients, die auf `404` ohne Profil prüfen, müssen auf `204` umstellen; die Antwortformen mit Profil und alle übrigen Endpunkte sind unverändert.
- **Tests:** Neues Gherkin-Szenario „A speaker without a profile asks for their own profile“ (`SpeakerProfile.feature`, `204` ohne Inhalt), Szenario „A speaker without a profile has nothing new“ (`TalkNotifications.feature`: Neuigkeiten, Talks und Einladungen leer, jeweils `200`); der Schritt „the speaker cannot read their profile yet“ in `ReliableEventDelivery.feature` erwartet nun `204`. Geprüft im Browser mit einem frisch registrierten Speaker ohne Profil (Startseite, Profilseite, „Meine Talks“): keine Fehler in der Konsole (`read_console_messages`), alle genannten Aufrufe `200`/`204`.

**Bewusst nicht Teil von G-20:** Weitere erwartete `4xx`-Antworten, die nicht im normalen Ablauf auftreten, bleiben: ein ungültiger Link zu einer fremden oder gelöschten Seite (`404`), abgelaufene Anmeldung (`401`, führt zur Anmeldung) und fachliche Ablehnungen auf Benutzeraktionen (`409`, `400`), die das UI ohnehin als Meldung anzeigt. Eine Umstellung aller Lese-Endpunkte auf „leer statt 404“ (nur die vier Aufrufe, die jeder Speaker ohne Profil im normalen Ablauf auslöst, sind umgestellt). Eine `Accept`-abhängige Antwort oder eine Versionierung der API für Clients, die `404` erwarten.

**G-21 · Entscheidungen ohne Rückfrage — ✅ teilweise behoben (16.12.2026)**
„Ablehnen“ wirkt sofort ohne Bestätigung und ohne Begründung; ein abgelehnter Talk lässt sich (bis zur Veröffentlichung) mit
einem Klick wieder annehmen.

**Umsetzung:**
- **Rückfrage im UI:** „Ablehnen“ (Tabelle und Detail-Sheet auf `OrganizerProposalsPage.tsx`) öffnet einen Dialog „… ablehnen?“ mit dem optionalen Feld „Begründung“ (bis 1000 Zeichen, Zähler) und den Schaltflächen **Abbrechen**/**Ablehnen**. Das Wiederannehmen eines abgelehnten Talks fragt ebenfalls nach („… doch annehmen?“). Annehmen eines noch nicht entschiedenen Talks bleibt ohne Dialog. `ConfirmDialog` nimmt dafür optionalen Inhalt (`children`) zwischen Beschreibung und Schaltflächen entgegen.
- **Begründung im Backend:** `PUT /api/Conferences/{conferenceId}/talks/{talkId}/reject` nimmt einen optionalen Body `{ "reason": "…" }` (`RejectTalkDto`) entgegen; ohne Body wie bisher. Die Begründung ist der neue `DecisionReason` (Value Object, höchstens 1000 Zeichen, sonst `400` wie bei den Eingaben aus G-13); Leerraum an den Rändern wird entfernt, ein leerer Text zählt als keine Begründung (`DecisionReason.FromOptional`). `Conference.RejectTalk(talkId, reason)` legt sie als neuen optionalen Parameter `Reason` an `TalkRejectedEvent`; ältere Ereignisse lesen sich als „keine Begründung“.
- **Projektion Conference-BC:** `ConferenceTalkDocument.DecisionReason` (Mongo `decisionReason`) wird vom `TalkRejectedEventHandler` gesetzt und vom `TalkAcceptedEventHandler` gelöscht; `GET /api/Conferences/{id}/talks` liefert `decisionReason`, das Detail-Sheet des Organizers zeigt es unter „Begründung der Ablehnung“.
- **Projektion Talk-BC:** `TalkSubmissionDocument.DecisionReason` wird im `TalkRejectedEventHandler` über den `TalkSubmissionStatusUpdater` gesetzt (jede andere Entscheidung setzt es zurück; die Versionsprüfung für Entscheidungen gilt unverändert, eine spätere Entscheidung ersetzt also die Begründung). `GET /api/Talks/{id}/submissions` liefert `decisionReason`; die Detailseite des Talks zeigt es bei einer abgelehnten Einreichung unter „Begründung des Organizers“. Das Feld ist bewusst getrennt von `reason`/`reasonCode` (technische Gründe, warum eine Einreichung abgewiesen wurde).
- **Sperre nach der Veröffentlichung (G-08):** unverändert, auch mit Begründung `409`.
- **Tests:** Domain-Unit-Tests (`DecisionReasonTests`, `ConferenceRejectionReasonTests`; Mutation-Score 100 %), neun Gherkin-Szenarien in `TalkDecision.feature` (Begründung bei Speaker und Organizer, ohne Begründung, Wiederannehmen löscht sie, zweite Ablehnung ersetzt sie, Leerraum, 1000 und 1001 Zeichen, fremder Organizer `404`). Es gibt keine Frontend-Tests im Projekt.

**Bewusst nicht Teil von G-21:** Benachrichtigung des Speakers per Mail (G-03, bewusst nicht Teil), Warteliste (seit G-16 behoben), eine Begründung oder Rückfrage beim Annehmen, Vorlagen für Begründungen, Pflicht zur Begründung, die Begründung für Co-Speaker in der Liste (auf der Detailseite sehen sie seit G-03 dieselbe Begründung wie der Owner), die Begründung in der Liste „Meine Talks“ (nur auf der Detailseite), ein Verlauf früherer Begründungen (sichtbar ist nur die zuletzt gegebene; die Ereignisse im Event Store bleiben erhalten). Neue Screenshots des Dialogs und der Begründung sind nicht aufgenommen; die vorhandenen Bilder im Handbuch bleiben richtig, zeigen den Dialog aber nicht.

**G-22 · Datumsfelder uneinheitlich — ✅ behoben (16.12.2026)**
Beim Anlegen nur Datum, beim Bearbeiten Datum mit Uhrzeit (`datetime-local`, Anzeige in Ortszeit).

**Umsetzung (nur Frontend, das Backend blieb unverändert):**
- **Konferenztage sind Kalendertage:** Das Backend beurteilt Beginn und Ende einer Konferenz nach dem UTC-Kalendertag (G-05, G-13, G-15). „Konferenz erstellen“ und „Konferenz bearbeiten“ haben deshalb für **Beginn**/**Startdatum** und **Ende**/**Enddatum** beide ein reines Datumsfeld (`type="date"`) ohne Uhrzeit. Vorher zeigte das Bearbeiten ein `datetime-local`-Feld in Ortszeit, sodass ein gespeichertes `…T00:00Z` bei Zeitzonen westlich von UTC als Vortag erschien.
- **Gesendet wird einheitlich Mitternacht UTC:** Beide Formulare senden den gewählten Tag als `YYYY-MM-DDT00:00:00.000Z` (`conferenceDayToIso` in `conferenceFormat.ts`), und die Formulare lesen den Tag aus dem UTC-Kalendertag der gespeicherten Zeit (`toConferenceDay`). Es gibt keine Umrechnung über die Zeitzone des Browsers, der Tag verschiebt sich also nie. Das Bearbeiten sendet vorher nur `YYYY-MM-DDTHH:MM` ohne Zeitzone, was der Server nach seiner eigenen Zeitzone auslegte.
- **Anzeige:** `formatDateRange` (`conferenceFormat.ts`) formatiert den Zeitraum in UTC. Alle Stellen, die den Zeitraum zeigen (Konferenzliste, Programmseite, Organizer-Liste und -Übersicht), nutzen sie schon; der Tag im Zeitplan-Editor (Vorbelegung und Grenzen der Tagesauswahl) nutzt nun ebenfalls den UTC-Kalendertag der Konferenz. Anzeige und Formular nennen damit in jeder Zeitzone dasselbe Datum.
- **Schon gespeicherte Werte mit Uhrzeit bleiben lesbar:** Eine ältere Konferenz kann Beginn oder Ende mit Uhrzeitanteil haben. Sie wird mit dem UTC-Kalendertag angezeigt und im Formular als Datum vorbelegt. Ändert der Organizer den Tag nicht, sendet das Formular den gespeicherten Wert unverändert zurück (`conferenceDayToIso(day, current)`), die Uhrzeit geht durch Speichern nicht verloren.
- **Einreichungsfrist bleibt ein Zeitpunkt:** Datum und Uhrzeit (`datetime-local`), im Formular und in der Anzeige (`formatDateTime`, „01.03.2027, 12:00“) in der Ortszeit des Browsers; die Umrechnung von und nach ISO liegt wie die Anzeige in `conferenceFormat.ts` (`toDateTimeInputValue`, `dateTimeInputToIso`). Die Prüfung „Frist nicht nach dem Beginn“ im Formular vergleicht mit dem Beginn als Mitternacht UTC (wie das Backend).
- **Tests:** Es gibt keine Frontend-Tests im Projekt. Rundreise Anlegen, Bearbeiten, Anzeige mit `TZ=` America/Los_Angeles, Pacific/Auckland, Europe/Berlin, UTC und Pacific/Kiritimati im Node-Check der Hilfsfunktionen und im Browser (Playwright mit Zeitzone Los Angeles bzw. Auckland): `18.05.2027`–`20.05.2027` blieb im Anlegen-Formular, im Bearbeiten-Formular, nach dem Speichern und in der Liste unverändert, die Frist `01.05.2027 12:00` ebenfalls. Backend und `openapi.json` sind unverändert.

**Bewusst nicht Teil von G-22:** Eine Änderung der Backend-Schnittstelle (etwa `DateOnly` statt `DateTimeOffset` für Beginn und Ende; die Schnittstelle bleibt rückwärtskompatibel), eine Zeitzone je Konferenz (Zeitslots, Programm und Frist werden weiter in der Ortszeit des Browsers gezeigt; ein Wechsel der Zeitzone zwischen Organizer und Besucher verschiebt dort die Uhrzeit), ein einheitliches Aussehen des Datumsfelds (Format und Kalender-Popup bestimmt der Browser), das Umschreiben schon gespeicherter Werte mit Uhrzeitanteil.

## Nicht geprüft

- Sicht eines Co-Speakers auf den gemeinsamen Talk (der Test-Workshop wurde im Zuge von G-08 gelöscht)
- Derselbe Talk mehrfach bei derselben Konferenz; Speaker-Überschneidungen im Zeitplan
- Löschen eines verwendeten Talk-Typs (im Code gelesen: nur im Status „Entwurf“ möglich, dort kann es keine Einreichung geben; seit G-14 zusätzlich ausdrücklich geprüft, per Domain-Unit-Test abgedeckt)
- Sperre der Veröffentlichung bei nicht eingeplanten Talks oder ohne angenommene Talks (nur im Code gelesen, nicht ausgelöst)
- Talk anlegen ohne Speaker-Profil
- Ablauf der Anmeldung (Token), Browser-Vielfalt, Tastaturbedienung/Barrierefreiheit, Performance, Mehrbenutzer-Last
- Drag & Drop per Touch oder Tastatur

## Testdaten in der lokalen Datenbank

Es wurden bewusst keine Daten zurückgesetzt. Angelegt sind: Organizer `olivia.organizer@example.com` und
`oskar.organizer@example.com`, Speaker `sven.speaker@example.com` und `sophie.speaker@example.com`, zwei weitere Konten mit
schwachem Passwort/ungültiger E-Mail (`schwach@example.com`, `keine-mail`), die Konferenzen „DevConf Nord 2027“ und „DevConf Süd 2027“ (mit fünf entschiedenen Einreichungen, Screenshots 22–24) sowie Talks.
Alle Passwörter lauten `Test1234!`. Zurücksetzen mit `./scripts/dev-reset.sh`.
Beim Prüfen von G-03 (Browser) kamen je ein Organizer, ein Owner und ein Co-Speaker (`org-…`, `owner-…`, `co-…@test.com`, Passwort `Passw0rd!1`) und die Konferenz „Demo Conf …“ mit zwei Talks hinzu.
