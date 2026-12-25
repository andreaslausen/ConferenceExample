# Gap-Analyse: Vollständige Konferenzplanung

Stand: 25.12.2026 · kompletter Neudurchlauf im Browser (Chromium, 1280 px, Programm zusätzlich am Smartphone) mit leerer
Datenbank und auf unverändertem Code, ergänzt um direkte API-Aufrufe für Fälle, die die Oberfläche nicht auslöst.
Backend-Tests (1242, davon 391 Gherkin-Akzeptanztests), Frontend-Lint und -Build sind auf diesem Stand grün; der Fehler aus
G-23 ist durch keinen Test abgedeckt.
Diese Fassung beschreibt den heutigen Stand. Die Umsetzungsberichte zu den erledigten Befunden G-01 bis G-22 stehen in der
Git-Historie dieser Datei.

## Ziel

Ein Organizer erstellt eine Konferenz inkl. allem Nötigen, Speaker reichen Vorträge ein, der Organizer nimmt sie an
oder lehnt sie ab, anschließend werden Zeit- und Raumplan erstellt und das Konferenzprogramm wird veröffentlicht.

## Gesamtergebnis

**Das Ziel ist erreichbar:** Der gesamte Ablauf lässt sich von der Registrierung bis zum öffentlichen Programm allein in der
Oberfläche durchklicken.

**Es ist aber noch nicht alles erledigt.** Der Durchlauf hat einen schweren Fehler gefunden: Ein abgelehnter oder auf die
Warteliste gesetzter Talk, der schon eingeplant war, lässt sich wieder annehmen, obwohl sein Raum inzwischen vergeben ist.
Dann liegen zwei Talks zur selben Zeit im selben Raum, einer davon ist im Zeitplan **und im öffentlichen Programm
unsichtbar**, und die Konferenz lässt sich trotzdem veröffentlichen. Danach ist nichts mehr korrigierbar
([G-23](#g-23)). Dazu kommen einige Lücken mittlerer Schwere, vor allem rund um die unwiderrufliche Veröffentlichung
(G-24 bis G-28).

## Status je Prozessschritt

| # | Schritt | Status | Kurzbefund |
|---|---------|--------|-----------|
| 1 | Registrieren / Anmelden | ✅ | Eingaben werden geprüft, Rücksprung nach der Anmeldung, „Kein Zugriff“ ohne Sackgasse |
| 2 | Konferenz anlegen und korrigieren | ✅ | Bis zur Veröffentlichung korrigierbar, auch nach dem Öffnen des Call for Speakers |
| 3 | Talk-Typen definieren | ✅ | Nur im Entwurf änderbar |
| 4 | Räume anlegen | ✅ | Mit optionaler Kapazität; Räume in Benutzung sind geschützt |
| 5 | Call for Speakers öffnen und schließen | ✅ | Fehlende Voraussetzungen werden genannt; zurück in den Entwurf geht nicht, sobald Einreichungen vorliegen |
| 6 | Speaker: Profil | ✅ | Ohne Profil lässt sich kein Talk anlegen, die Meldung sagt das |
| 7 | Speaker: Talk anlegen und einreichen | ✅ | Doppelte und zu späte Einreichungen werden abgefangen; Rücknahme funktioniert |
| 8 | Speaker: Co-Speaker einladen | ✅ | Einladen, annehmen, ablehnen, zurückziehen |
| 9 | Organizer: Einreichungen prüfen | ✅ | Details, Bewertung, Kommentar, Filter, Sortierung |
| 10 | Organizer: annehmen / ablehnen / Warteliste | ⚠️ | Wiederannehmen eines eingeplanten Talks kann eine Doppelbelegung erzeugen (G-23) |
| 11 | Speaker sieht Entscheidung, Zeit, Raum | ✅ | Zahl neben „Meine Talks“, Markierungen, Begründung der Ablehnung; keine E-Mail |
| 12 | Zeit- und Raumplan erstellen | ⚠️ | Funktioniert; verdeckte Talks (G-23), Speaker-Überschneidungen (G-25), wenig Information auf den Karten (G-26) |
| 13 | Programm veröffentlichen | ⚠️ | Unwiderruflich, aber ohne Rückfrage (G-24); offene Einreichungen bleiben liegen (G-27) |
| 14 | Öffentliches Programm ansehen | ✅ mit Einschränkung | Tage, Details, Filter, Kalenderexport, Smartphone; bei Doppelbelegung fehlt ein Talk (G-23) |

## Offene Befunde

Schweregrade: **Blocker** = Ziel nicht erreichbar · **Hoch** = Ablauf unvollständig oder fehleranfällig ·
**Mittel** = deutlich spürbare Lücke · **Niedrig** = Politur. Es gibt keinen Blocker.

### Hoch

<a id="g-23"></a>
**G-23 · Wiederannehmen erzeugt eine Doppelbelegung, die niemand sieht**

Nachgestellt im Browser:

1. „Barrierefreie Formulare“ ist angenommen und liegt am 18.05. um 10:00 in Saal Elbe.
2. Der Talk wird abgelehnt. Er behält Zeit und Raum und steht als „Abgelehnt“ weiter im Raster.
3. „Outbox statt Hoffnung“ wird in dieselbe Zelle gezogen. Das wird angenommen (abgelehnte Talks belegen keinen Raum),
   die Karte erscheint aber **nirgends**: nicht im Raster und nicht unter „Nicht eingeplant“.
4. Der erste Talk wird wieder angenommen („… doch annehmen?“). Die Rückfrage sagt nichts über den Zeitplan.
5. Beide Talks sind jetzt angenommen, gleiche Zeit, gleicher Raum (per API bestätigt). Das Raster zeigt nur einen,
   **Veröffentlichen ist aktiv**.

![Zeitplan nach dem Wiederannehmen: „Outbox statt Hoffnung“ fehlt](screenshots/gap-doppelbelegung-zeitplan.png)

An einer zweiten Konferenz per API bis zum Ende gespielt (mit Warteliste statt Ablehnung): Die Veröffentlichung wird
angenommen (`204`), die Programm-API liefert beide Talks, die öffentliche Seite zeigt **nur einen** („Talk Alpha“ fehlt).
Danach ist nichts mehr änderbar.

![Veröffentlichtes Programm: Von zwei Talks ist nur einer sichtbar](screenshots/gap-doppelbelegung-programm.png)

Ursachen (im Code gelesen):
- `Conference.AcceptTalk` prüft nur, dass das Programm nicht veröffentlicht ist, nicht die Raumbelegung
  (`EnsureRoomIsFree` läuft nur bei `ScheduleTalk` und `AssignTalkToRoom`).
- Die Prüfung beim Veröffentlichen verlangt nur Zeit und Raum je angenommenem Talk, keine Konfliktfreiheit.
- Zeitplan-Editor und öffentliche Seite legen je Zelle (Zeit, Raum) nur einen Talk ab (`Map`), der letzte gewinnt.

Empfehlung: Beim Wiederannehmen eines eingeplanten Talks die Belegung prüfen und ablehnen (`409`) oder den Talk dabei
ausplanen; beim Veröffentlichen zusätzlich auf Konflikte prüfen; im Raster mehrere Talks je Zelle anzeigen, damit nie
einer verschwindet.

### Mittel

**G-24 · Veröffentlichen ohne Rückfrage und ohne Vorschau**
„Weiter zu ‚Programm veröffentlicht‘“ wirkt mit einem Klick und lässt sich nicht zurücknehmen. Ablehnen und Löschen
fragen dagegen nach. Eine Vorschau des öffentlichen Programms gibt es vorher nicht; das Raster des Editors zeigt weder
Speaker noch Talk-Typ. Ein Tippfehler im Programm oder ein abgesagter Vortrag bleibt für immer stehen.
Empfehlung: Rückfrage mit Zusammenfassung (Zahl der Talks, offene Einreichungen), dazu eine Vorschau.

**G-25 · Derselbe Speaker gleichzeitig in zwei Räumen**
Zwei Talks desselben Speakers ließen sich am 18.05. um 09:00 in Saal Elbe und Saal Alster einplanen („Talk eingeplant.“),
ohne Hinweis. Bei G-05 wurde das bewusst zurückgestellt; beim Planen ist es der wahrscheinlichste Fehler, der unbemerkt
bleibt.

**G-26 · Karten im Zeitplan-Editor zeigen nur Titel und Status**
Speaker, Talk-Typ und Dauer fehlen. Welchen Slot ein Talk braucht, erfährt der Organizer erst durch die Fehlermeldung
nach dem Ziehen („Der Zeitslot dauert 60 Minuten, der Talk-Typ ‚Workshop‘ braucht aber 120 Minuten.“), und
Überschneidungen nach G-25 sind nicht erkennbar. Auch die Hinweise des Speakers („bin am 19.05. nur bis 15 Uhr da“) sieht
man nur bei den Einreichungen.

**G-27 · Unentschiedene Einreichungen bleiben nach der Veröffentlichung für immer offen**
Veröffentlicht werden kann, solange noch Einreichungen „Ausstehend“ oder auf der Warteliste sind, ohne Warnung. Danach
antwortet Annehmen und Ablehnen mit `409`; der Speaker sieht dauerhaft „Eingereicht“ bzw. „Warteliste“ und bekommt nie
eine Antwort (per API geprüft).
Empfehlung: Vor der Veröffentlichung Entscheidungen verlangen oder die offenen Einreichungen dabei abschließen.

**G-28 · Zeitplan nur mit der Maus bedienbar**
Der Editor registriert für Drag & Drop nur den Zeiger-Sensor (`PointerSensor`), es gibt keine Tastaturbedienung und keine
Alternative wie eine Auswahl „Zeit und Raum“. Bildschirmleser bekommen zudem die englischen Standardansagen der Bibliothek
mit internen Kennungen („Draggable item 01a2… was dropped over droppable area …“). Bedienung per Touch wurde nicht geprüft.

### Niedrig

**G-29 · Kleinigkeiten**
- Die Fehlermeldung beim Einplanen steht in dunkler Schrift auf Rot und ist schwer lesbar.
- Ein fremder Organizer, der die Verwaltungs-URL einer Konferenz aufruft, sieht deren Übersicht (nur öffentliche Angaben)
  und unter „Einreichungen“ den Text „Keine Einreichungen in dieser Kategorie.“ statt eines Fehlers. Lesen und Ändern sind
  gesperrt (`404`, Speaker `403`; per API geprüft).
- Direkt nach „Konferenz erstellen“ antwortet der erste Abruf mit `404` (Lesemodell hinkt nach); die Seite erholt sich
  selbst, die Konsole zeigt einen Fehler.
- Nach der Veröffentlichung steht unter belegten Räumen weiter, Löschen und Umbenennen gingen „erst, wenn sie ausgeplant
  sind“, obwohl Ausplanen gesperrt ist.
- Die API erlaubt, den Call for Speakers beim Veröffentlichen zu überspringen (direkt von „Call for Speakers“ auf
  „Programm veröffentlicht“, `204`); die Oberfläche bietet das nicht an.

## Bewusst nicht enthalten

Diese Punkte wurden früher ausgeklammert und zählen nicht gegen „vollständig“. Keiner davon hat den Durchlauf blockiert.

| Thema | Anmerkung aus diesem Durchlauf |
|---|---|
| Pausen und Rahmenprogramm, Programmpunkte ohne Einreichung (z. B. eingeladene Keynote) | Für ein echtes Programm vermutlich am ehesten vermisst |
| Korrektur oder Rücknahme eines veröffentlichten Programms | Verschärft G-23, G-24 und G-27 |
| Zeitzone je Konferenz | Zeiten erscheinen ohne Angabe in der Zeitzone des Betrachters: In New York zeigt das Programm der Hamburger Konferenz 09:00 als 03:00 |
| E-Mail-Benachrichtigungen | |
| Review-Team, mehrere Organizer, Bewertungen mehrerer Personen | |
| Freigabe der Organizer-Rolle (G-09) | Jede Person kann sich als Organizer registrieren |
| Speaker-Foto, Speaker-Seiten im Programm, Konferenzlogo | |
| Merkliste, PDF-Export, eigene URL je Talk | Das Detailfenster im Programm schließt auch nicht mit Escape |
| Nachträgliche Co-Speaker oder Profiländerungen in bestehenden Einreichungen | |
| Umbenennen eines Raums mit eingeplanten Talks | |

## Erledigte Befunde aus früheren Durchläufen

In diesem Durchlauf erneut bestätigt, sofern nicht anders vermerkt:

- **G-01** Zeitslots im Editor anlegen und entfernen
- **G-02** Organizer sieht die Inhalte der Einreichung
- **G-03** Speaker und Co-Speaker sehen Entscheidung, Zeit, Raum und Neuigkeiten
- **G-04** Programm erst nach der Veröffentlichung öffentlich
- **G-05** Prüfung bei der Planung: zu kurzer Slot und belegter Raum werden abgelehnt (Lücke beim Wiederannehmen siehe G-23)
- **G-06** Tage im öffentlichen Programm
- **G-07** Talk ausplanen
- **G-08** Sperren nach der Veröffentlichung
- **G-10** Reicheres öffentliches Programm (Details, Filter, Kalenderexport, Smartphone)
- **G-11** Einreichen nach Ende des Call, Rücknahme einer Einreichung
- **G-12** Konferenzbeschreibung, Webseite, Hinweise, Einreichungsfrist (Ablauf der Frist nicht nachgestellt, durch Gherkin-Tests abgedeckt)
- **G-13** Eingabeprüfungen
- **G-14** Räume bearbeiten, Talk-Typen im Entwurf
- **G-15** Konferenz bis zur Veröffentlichung korrigieren
- **G-16** Bewertung, Kommentar, Warteliste
- **G-17** Speaker-Profil, Talk-Angaben, Co-Speaker mit Zustimmung
- **G-18** Deutsche Fehlertexte (keine englische Meldung der Anwendung gesehen, außer den Ansagen aus G-28)
- **G-19** Rücksprung nach der Anmeldung
- **G-20** Keine Konsolenfehler für Speaker ohne Profil
- **G-21** Rückfrage und Begründung beim Ablehnen
- **G-22** Einheitliche Datumsfelder

## Nicht geprüft

- Ablauf der Einreichungsfrist, abgelehnte Rücknahme (der Talk wird angenommen, während die Rücknahme läuft) und
  Ablauf der Anmeldung (Token): in der Oberfläche nicht ohne Eingriff auslösbar
- Bedienung per Touch, andere Browser als Chromium, Barrierefreiheit über die genannten Punkte hinaus
- Last, viele Einreichungen (Seitenwechsel in Listen)

## Nebenbefunde zur lokalen Entwicklungsumgebung

Nicht Teil des Ziels, beim Aufsetzen aufgefallen (Linux):

- `scripts/dev-start.sh` ruft `docker-compose` auf; mit dem heutigen Compose-Plugin heißt der Befehl `docker compose`.
- Der erzeugte `scripts/mongo-keyfile` gehört dem aufrufenden Benutzer mit Rechten `400`; der Benutzer im MongoDB-Container
  kann ihn nicht lesen, der Container startet in einer Schleife neu. Für den Durchlauf wurde nur der Eigentümer der
  lokalen Datei geändert.
