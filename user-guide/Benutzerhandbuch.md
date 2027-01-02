# Benutzerhandbuch ConferenceExample

Schritt-für-Schritt-Anleitung für die Planung einer Konferenz: von der Anlage durch den Organizer über die Einreichung durch die Speaker bis zum veröffentlichten Programm.

<!-- geprueft-bis: b583ab7e0bd1023d50f93858d0ce22ef1a8f609b -->
> **Hinweis zum Stand:** Dieses Handbuch beschreibt das Verhalten der Anwendung, wie es am 02.01.2027 vollständig durchgeklickt wurde. Stellen, an denen die Anwendung heute (noch) nicht alles kann, sind mit **Einschränkung** markiert. Die vollständige Liste steht in der Gap-Analyse.

## 1. Überblick

### Rollen

- **Organizer** legt Konferenzen an, definiert Talk-Typen und Räume, entscheidet über Einreichungen, erstellt den Zeitplan und veröffentlicht das Programm.
- **Speaker** pflegt ein Profil, legt Talks an und reicht sie bei Konferenzen ein.
- **Besucher** (ohne Anmeldung) sehen die Konferenzen und das Programm.

Die Rolle wird bei der Registrierung gewählt. In der Oberfläche gibt es keine Möglichkeit, sie danach zu ändern. Wer beide Rollen braucht, registriert sich mit zwei verschiedenen E-Mail-Adressen.

### Ablauf in einem Blick

1. Organizer legt die Konferenz an (Status **Entwurf**).
2. Organizer definiert Talk-Typen und Räume.
3. Organizer öffnet den **Call for Speakers**.
4. Speaker reichen Talks ein.
5. Organizer nimmt Talks an oder lehnt sie ab und schließt den Call for Speakers.
6. Organizer erstellt den Zeit- und Raumplan.
7. Organizer **veröffentlicht das Programm**.
8. Besucher sehen das Programm.

### Der Konferenzstatus

| Status | Bedeutung | Was ist möglich? |
|---|---|---|
| Entwurf | Konferenz wird vorbereitet | Alle Stammdaten, Talk-Typen und Räume bearbeiten, Konferenz löschen. Nicht in der öffentlichen Liste. |
| Call for Speakers | Speaker können einreichen | Einreichungen entscheiden, Räume pflegen, Stammdaten korrigieren (Name, Datum, Ort, Frist). Talk-Typen sind gesperrt. |
| Call for Speakers geschlossen | Es werden keine Einreichungen mehr angenommen | Entscheiden, planen, Stammdaten korrigieren, wieder öffnen. |
| Programm veröffentlicht | Programm ist abgeschlossen | Der Status lässt sich nicht mehr zurücksetzen. Entscheidungen, Zeitplan und Stammdaten sind gesperrt (Abschnitt 7). |

Der Status wird auf der Übersichtsseite der Konferenz mit den Schaltflächen **Weiter zu …** und **Zurück zu …** gewechselt.

## 2. Registrieren und Anmelden

### Registrieren

1. Öffne die Startseite und klicke oben rechts auf **Registrieren**.
2. Gib E-Mail-Adresse und Passwort ein. Die E-Mail-Adresse muss die Form `name@beispiel.de` haben, das Passwort mindestens 8 Zeichen, darunter einen Buchstaben und eine Ziffer. Was nicht passt, steht in roter Schrift unter dem Feld.
3. Wähle die Rolle **Speaker** oder **Organizer**. Ist die E-Mail-Adresse schon registriert, steht das über der Schaltfläche.
4. Klicke auf **Konto erstellen**. Du bist danach direkt angemeldet.

![Registrierung als Organizer](screenshots/02-registrierung-organizer.png)

![Registrierung als Speaker](screenshots/10-registrierung-speaker.png)

### Anmelden

1. Klicke auf **Anmelden**.
2. Gib E-Mail-Adresse und Passwort ein und bestätige mit **Anmelden**.
3. Bei falschen Zugangsdaten erscheint die Meldung „E-Mail oder Passwort ungültig.“

![Anmeldeseite](screenshots/19-login.png)

![Fehlermeldung bei falschem Passwort](screenshots/40-login-fehler.png)

Die Kopfleiste zeigt dir nach der Anmeldung die passenden Bereiche: Organizer sehen **Verwaltung**, Speaker sehen **Profil** und **Meine Talks**. Steht neben **Meine Talks** eine Zahl, gibt es Neuigkeiten zu deinen Talks (Abschnitt 4.5) oder offene Einladungen als Co-Speaker (Abschnitt 4.4). Mit **Abmelden** beendest du die Sitzung.

Wer nicht angemeldet ist und eine geschützte Seite aufruft, wird zur Anmeldung geleitet und nach der Anmeldung (oder der Registrierung) zu dieser Seite zurückgeführt. Ein Speaker, der eine Organizer-Seite aufruft, sieht die Seite „Kein Zugriff“ mit einem Link zu seiner eigenen Startseite; mit **Mit anderem Konto anmelden** wechselst du das Konto und gelangst danach zur gewünschten Seite.

![Seite „Kein Zugriff“](screenshots/39-kein-zugriff.png)

## 3. Organizer: Konferenz vorbereiten

### 3.1 Konferenz anlegen

1. Melde dich als Organizer an und klicke in der Kopfleiste auf **Verwaltung**.
2. Klicke auf **Neue Konferenz**.

![Verwaltung ohne Konferenzen](screenshots/03-organizer-konferenzliste-leer.png)

3. Fülle das Formular aus. Pflichtfeld ist nur der **Name**; er muss unter deinen Konferenzen eindeutig sein (Groß- und Kleinschreibung zählt nicht), sonst erscheint „Du hast bereits eine Konferenz mit diesem Namen.“ Beginn, Ende, Veranstaltungsort und Adresse kannst du auch später ergänzen, brauchst sie aber, bevor du den Call for Speakers öffnest. Der Beginn darf nicht in der Vergangenheit liegen; heute ist erlaubt.
4. Klicke auf **Erstellen**.

![Konferenz erstellen](screenshots/04-konferenz-erstellen.png)

Du landest auf der Übersichtsseite der Konferenz. Dort siehst du den Status **Entwurf**, den Statuswechsel und die vier Verwaltungsbereiche **Räume**, **Talk-Typen**, **Einreichungen** und **Zeitplan**.

![Übersicht einer neuen Konferenz](screenshots/05-konferenz-uebersicht-entwurf.png)

### 3.2 Konferenz bearbeiten oder löschen

Bis zur Veröffentlichung des Programms, also auch nach dem Öffnen und Schließen des Call for Speakers, kannst du die Konferenz korrigieren:

- **Name ändern:** Klicke auf das Stift-Symbol neben dem Namen, tippe den neuen Namen und bestätige mit **OK**.
- **Stammdaten ändern:** Klicke auf **Bearbeiten**, ändere Datum, Ort oder Adresse und klicke auf **Speichern**. **Startdatum** und **Enddatum** sind wie beim Anlegen reine Kalendertage ohne Uhrzeit und erscheinen in jeder Zeitzone mit demselben Datum. Ist das Ende vor dem Beginn oder der Beginn in der Vergangenheit, bleibt **Speichern** deaktiviert. Ein Beginn, der inzwischen verstrichen ist, blockiert das Speichern der übrigen Änderungen nicht, solange du ihn nicht änderst.
- **Beschreibung, Webseite, Einreichungsfrist und Hinweise für Speaker:** Diese Angaben sind optional und stehen im selben Formular. Die **Webseite** muss eine vollständige Adresse mit `http://` oder `https://` sein. Die **Einreichungsfrist** ist der letzte Zeitpunkt, zu dem Speaker einen Talk einreichen können (Datum und Uhrzeit in deiner Zeitzone); sie darf nicht in der Vergangenheit und nicht nach dem Beginn der Konferenz liegen; ohne Frist nimmt die Konferenz Einreichungen an, solange der Call for Speakers geöffnet ist. In den **Hinweisen für Speaker** steht, was die Konferenz in einer Einreichung sehen möchte. Auch diese Angaben lassen sich bis zur Veröffentlichung ändern; eine Frist, die verstrichen ist, kannst du nach hinten verlegen, damit Speaker wieder einreichen können.
- **Datum verschieben:** Sind schon Zeitslots angelegt oder Talks eingeplant, müssen sie auch an den neuen Tagen liegen. Sonst lehnt der Server das Speichern ab und nennt den Grund; entferne dann die Slots und plane die Talks aus (oder verschiebe sie) und speichere erneut.
- **Datum entfernen:** Leere beide Datumsfelder und speichere. Das geht nur im Status **Entwurf**: Ist der Call for Speakers einmal geöffnet, sind Datum, Ort und Adresse Pflichtfelder.
- **Löschen:** Eine Konferenz im Entwurf ohne eingereichte Talks lässt sich mit **Konferenz löschen** unwiderruflich entfernen (mit Rückfrage).

![Konferenz bearbeiten](screenshots/42-konferenz-bearbeiten.png)

![Ende liegt vor dem Beginn: Speichern ist deaktiviert](screenshots/43-konferenz-bearbeiten-fehler.png)

> **Einschränkung:** Sobald das Programm veröffentlicht ist, steht auf der Übersichtsseite „Nicht bearbeitbar“. Name, Datum, Ort und die übrigen Angaben lassen sich dann nicht mehr ändern. Prüfe sie daher vor der Veröffentlichung. Speaker, die schon eingereicht haben, sehen einen neuen Namen in ihrer Einreichungsliste; über Änderungen von Datum und Ort werden sie nicht benachrichtigt.

### 3.3 Talk-Typen definieren

Ein Talk-Typ ist ein Format mit fester Dauer, zum Beispiel „Vortrag, 45 Minuten“. Speaker wählen den Typ beim Einreichen.

1. Öffne die Konferenz und klicke auf die Kachel **Talk-Typen**.
2. Gib den Namen ein, zum Beispiel „Workshop“.
3. Gib die Dauer in Minuten ein, mindestens 1 und höchstens 720 (12 Stunden).
4. Klicke auf **Hinzufügen**. Wiederhole das für jedes Format.

Mit **Bearbeiten** änderst du Namen und Dauer eines Talk-Typs und speicherst mit **Speichern**; der Name muss pro Konferenz eindeutig bleiben. Mit **Löschen** entfernst du einen Talk-Typ. Beides geht nur, solange die Konferenz im Status „Entwurf“ ist; danach sind beide Schaltflächen deaktiviert.

![Talk-Typen](screenshots/06-talk-typen.png)

Mindestens ein Talk-Typ ist nötig, damit du den Call for Speakers öffnen kannst. Solange er fehlt, ist die Schaltfläche **Weiter zu „Call for Speakers“** deaktiviert und eine rote Meldung nennt den Grund (siehe Bild in 3.1).

### 3.4 Räume anlegen

1. Klicke auf die Kachel **Räume**.
2. Gib den Raumnamen ein, zum Beispiel „Saal Elbe“, und klicke auf **Hinzufügen** (oder drücke die Eingabetaste). Im Feld **Plätze** kannst du zusätzlich die Kapazität angeben (1 bis 10 000); das Feld darf leer bleiben.
3. Wiederhole das für alle Räume. Raumnamen müssen pro Konferenz eindeutig sein.
4. Mit **Bearbeiten** änderst du Namen und Kapazität eines Raums (ein leeres Feld entfernt die Kapazität). Die Kapazität steht in der Liste und im Zeitplan-Editor hinter dem Raumnamen.
5. Mit **Löschen** entfernst du einen Raum wieder.

Ist in einem Raum ein Talk eingeplant, steht unter dem Raum, wie viele Talks eingeplant sind. **Löschen** ist dann deaktiviert, und der Name lässt sich nicht ändern (das Feld ist gesperrt), weil der Zeitplan und die Speaker den Raum unter diesem Namen kennen; die Kapazität kannst du trotzdem ändern. Plane die Talks zuerst aus (Abschnitt 6). Nach der Veröffentlichung des Programms lassen sich Räume gar nicht mehr bearbeiten (Abschnitt 7).

![Räume](screenshots/07-raeume.png)

### 3.5 Call for Speakers öffnen

1. Öffne die Übersichtsseite der Konferenz.
2. Klicke auf **Weiter zu „Call for Speakers“**.

Die Konferenz steht danach in der öffentlichen Konferenzliste, und Speaker können Talks einreichen. Mit **Zurück zu „Entwurf“** nimmst du sie wieder aus der Liste. Das geht nur, solange noch keine Einreichung vorliegt.

![Call for Speakers geöffnet](screenshots/08-call-for-speakers-geoeffnet.png)

![Öffentliche Konferenzliste](screenshots/09-oeffentliche-konferenzliste.png)

> **Hinweis:** Der Call for Speakers lässt sich nur öffnen, wenn Datum, Veranstaltungsort und vollständige Adresse eingetragen sind und mindestens ein Talk-Typ existiert. Fehlt etwas davon, ist die Schaltfläche **Weiter zu „Call for Speakers“** deaktiviert, und eine rote Meldung nennt, was noch fehlt, zum Beispiel „Zum Öffnen des Call for Speakers fehlen noch: Datum, Adresse (Straße, PLZ), mindestens ein Talk-Typ.“

Der Call for Speakers endet nicht von selbst: Auch nach der Einreichungsfrist bleibt der Status **Call for Speakers**, bis du ihn schließt (Abschnitt 5). Nach der Frist nimmt die Konferenz aber keine Einreichungen mehr an, und sie steht nicht mehr in der Auswahl beim Einreichen.

## 4. Speaker: Talks einreichen

### 4.1 Profil anlegen

Lege zuerst dein Profil an. Nur Speaker mit Profil erscheinen mit Namen bei Talks und im Programm und lassen sich als Co-Speaker finden.

1. Melde dich als Speaker an und klicke in der Kopfleiste auf **Profil**.
2. Trage Vorname, Nachname und Biografie ein. Optional gibst du die **Firma / Organisation** (bis zu 100 Zeichen), eine **Website** und mit **Link hinzufügen** bis zu drei **weitere Links** an. Ein Link muss eine vollständige Adresse mit `http://` oder `https://` sein (höchstens 200 Zeichen); ein Foto gibt es nicht.
3. Klicke auf **Speichern**. Die Seite heißt danach „Profil bearbeiten“; hier kannst du es jederzeit ändern.

Firma und Links sieht der Organizer in den Details einer Einreichung, so wie sie beim Einreichen waren; im öffentlichen Programm stehen sie nicht.

![Profil anlegen](screenshots/11-speaker-profil-anlegen.png)

![Profil gespeichert](screenshots/12-speaker-profil-gespeichert.png)

### 4.2 Talk anlegen

1. Klicke auf **Meine Talks** und dann auf **Neuer Talk**.

![Meine Talks (noch leer)](screenshots/13-meine-talks-leer.png)

2. Trage Titel und Abstract ein. Der Titel darf nicht leer sein. Tags sind optional und werden durch Kommas getrennt, zum Beispiel „Architecture, CQRS“. Ebenfalls optional sind die **Sprache** (Deutsch oder Englisch), das **Level** (Einsteiger, Fortgeschritten oder Experte) und **Hinweise an den Organizer** (bis zu 2000 Zeichen). Sprache und Level zeigt das öffentliche Programm; die Hinweise sehen außer dir und deinen Co-Speakern nur die Organizer, bei denen du den Talk einreichst.
3. Klicke auf **Talk anlegen**.

![Talk anlegen](screenshots/14-talk-anlegen.png)

Der Talk erscheint in **Meine Talks** mit dem Hinweis „Noch nicht eingereicht“. Mit **Bearbeiten** änderst du ihn, mit **Löschen** entfernst du ihn.

![Meine Talks mit einem Entwurf](screenshots/15-meine-talks-mit-entwurf.png)

### 4.3 Talk bei einer Konferenz einreichen

1. Klicke in **Meine Talks** beim Talk auf **Einreichen**.
2. Wähle die **Konferenz**. Die Liste enthält nur Konferenzen, die gerade Einreichungen annehmen (Call for Speakers geöffnet und Einreichungsfrist, falls es eine gibt, noch nicht abgelaufen). Danach wird die Liste der **Talk-Typen** dieser Konferenz geladen. Hat die Konferenz Beschreibung, Webseite, Einreichungsfrist oder Hinweise für Speaker angegeben, stehen sie unter der Auswahl.
3. Wähle den **Talk-Typ** und klicke auf **Einreichen**.

![Talk einreichen](screenshots/16-talk-einreichen.png)

Die Anwendung wartet kurz auf die Antwort der Konferenz und zeigt dann die Detailseite des Talks. Unter **Einreichungen** steht die Konferenz mit dem Status **Eingereicht** (oder noch **Wird geprüft**, falls die Konferenz nicht gleich geantwortet hat).

![Nach der Einreichung](screenshots/17-nach-einreichung.png)

Du kannst denselben Talk bei mehreren Konferenzen einreichen. In **Meine Talks** zeigt jeder Talk die Zahl seiner Einreichungen.

![Meine Talks mit eingereichten Talks](screenshots/18-meine-talks-eingereicht.png)

Nimmt die Konferenz die Einreichung nicht an, sagt dir das eine rote Meldung sofort, zum Beispiel „Die Konferenz nimmt keine Einreichungen an.“ Ist der Call for Speakers inzwischen geschlossen oder die Einreichungsfrist abgelaufen, lehnt die Anwendung die Einreichung schon beim Absenden ab. Die Meldung „Talk eingereicht“ erscheint nur, wenn die Konferenz die Einreichung angenommen hat. Eine abgelehnte Einreichung bleibt mit dem Status **Nicht möglich** und der Begründung in der Detailseite stehen.

Sind gerade keine Einreichungen möglich, steht statt des Formulars der Hinweis „Zurzeit nimmt keine Konferenz Einreichungen an.“

![Einreichen, wenn keine Konferenz Einreichungen annimmt](screenshots/32-einreichen-nach-cfs-ende.png)

#### Einreichung zurückziehen

Unter **Einreichungen** in der Detailseite des Talks steht bei jeder Einreichung, die noch nicht angenommen wurde, die Schaltfläche **Zurückziehen**. Nach einer Rückfrage wird die Rücknahme bei der Konferenz angefragt, und an der Einreichung steht **Wird zurückgezogen …**. Sobald die Konferenz bestätigt hat, verschwindet die Einreichung beim Speaker und beim Organizer (Liste **Einreichungen** und Programm). Der Talk selbst bleibt erhalten, und du kannst ihn bei dieser Konferenz dann erneut einreichen, solange sie Einreichungen annimmt. Hat die Konferenz den Talk inzwischen angenommen, lehnt sie die Rücknahme ab: Die Einreichung bleibt, und du siehst die Meldung **Rücknahme abgelehnt.**, solange du die Detailseite des Talks offen hast.

Zurückziehen lässt sich eine Einreichung mit dem Status **Eingereicht**, **Abgelehnt**, **Warteliste** oder **Nicht möglich**. Ein angenommener Talk bleibt bei der Konferenz, auch vor der Veröffentlichung des Programms, und eine Einreichung mit dem Status **Wird geprüft** erst, wenn die Konferenz sie bestätigt hat. Nur der Owner des Talks kann zurückziehen, nicht ein Co-Speaker.

### 4.4 Co-Speaker einladen

1. Öffne den Talk über **Meine Talks**.
2. Tippe im Feld **Co-Speaker einladen** mindestens drei Zeichen des Namens.
3. Klicke in der Trefferliste auf **Einladen**.

Der eingeladene Speaker erscheint in der Liste **Speaker** mit dem Hinweis **Einladung offen**; mit **Zurückziehen** nimmst du die Einladung zurück. Gefunden werden Speaker, die ein Profil angelegt haben. Offene Einladungen zählen zum Maximum von drei Co-Speakern.

Der Eingeladene sieht die Einladung unter **Meine Talks** im Abschnitt **Einladungen** und als Zahl neben **Meine Talks**. Mit **Annehmen** wird er Co-Speaker und sieht den Talk; mit **Ablehnen** bleibt der Talk unverändert, und du kannst ihn später erneut einladen. Solange er nicht zugestimmt hat, erscheint er weder im Programm noch beim Organizer.

Im Programm einer Konferenz stehen die Co-Speaker, die beim Einreichen des Talks zugestimmt hatten. Wer erst nach dem Einreichen zustimmt, hinzugefügt oder entfernt wird, erreicht eine bereits eingereichte Einreichung nicht mehr.

![Co-Speaker suchen](screenshots/20-co-speaker-suche.png)

![Einladung ist offen](screenshots/21-co-speaker-hinzugefuegt.png)

![Der Eingeladene nimmt an oder lehnt ab](screenshots/21a-einladung-annehmen.png)

### 4.5 Entscheidung einsehen

Die Liste **Meine Talks** zeigt unter jedem Talk, den du selbst angelegt hast oder bei dem du Co-Speaker bist, je Konferenz den Status der Einreichung: **Wird geprüft**, **Eingereicht**, **Angenommen**, **Abgelehnt**, **Warteliste** oder **Nicht möglich**.

![Meine Talks nach der Entscheidung](screenshots/31-meine-talks-nach-entscheidung.png)

Öffne den Talk, um mehr zu sehen. Unter **Einreichungen** steht der Status je Konferenz. Hat der Organizer einen angenommenen Talk eingeplant, stehen dort zusätzlich Tag, Uhrzeit und Raum. Das gilt auch, bevor das Programm veröffentlicht ist, und Änderungen im Zeitplan erscheinen hier ebenfalls. Auch eine geänderte Entscheidung (erst angenommen, dann abgelehnt oder umgekehrt) siehst du hier. **Warteliste** heißt, dass der Organizer noch nicht entschieden hat: Der Talk gehört nicht zum Programm und wird nicht eingeplant, kann aber später noch angenommen oder abgelehnt werden. Hat der Organizer eine Einreichung mit Begründung abgelehnt, steht sie bei der abgelehnten Einreichung unter **Begründung des Organizers**; ohne Begründung steht dort nichts. Als Co-Speaker siehst du dasselbe wie der Owner, aber nur lesend: Zurückziehen, Einreichen und Bearbeiten bleiben dem Owner vorbehalten.

**Neuigkeiten:** Neben **Meine Talks** in der Kopfleiste steht eine Zahl, wenn der Organizer seit deinem letzten Besuch eine Einreichung deiner Talks angenommen, abgelehnt oder auf die Warteliste gesetzt oder ihren Zeitplan geändert hat (auch eine Ablehnung mit Begründung). Gezählt wird je Einreichung, auch wenn Entscheidung und Zeitplan zugleich neu sind. Öffnest du **Meine Talks**, gelten die dort angezeigten Talks als gesehen, die Zahl verschwindet, und die betroffenen Einreichungen tragen noch bis zum nächsten Laden der Seite die Markierung **Neu: Entscheidung** oder **Neu: Zeitplan**, wenn beides neu ist **Neu: Entscheidung, Zeitplan**. Öffnest du einen Talk, gilt nur dieser als gesehen, auch hier mit der Markierung an der Einreichung. Owner und Co-Speaker haben je ihren eigenen Stand.

Auch nachdem die Konferenz ihr Programm veröffentlicht hat, kannst du den Talk weiter bearbeiten oder löschen, zum Beispiel um ihn für die nächste Konferenz zu überarbeiten. Das Programm zeigt den Talk so, wie er angenommen wurde, und ändert sich dadurch nicht.

![Abgelehnter Talk mit Begründung](screenshots/31a-ablehnung-mit-begruendung.png)

![Angenommener Talk aus Sicht des Speakers](screenshots/33-talk-angenommen-speaker-sicht.png)

> **Einschränkung:** Eine E-Mail-Benachrichtigung gibt es nicht; die Neuigkeiten erscheinen nur in der Anwendung, solange du angemeldet bist (die Zahl aktualisiert sich etwa alle 30 Sekunden und beim Seitenwechsel). Wer erst später als Co-Speaker eingetragen wird, sieht auch ältere Entscheidungen als neu. Eine Änderung von Name, Datum oder Ort der Konferenz meldet die Anwendung nicht.

## 5. Organizer: Einreichungen entscheiden

1. Öffne die Konferenz und klicke auf die Kachel **Einreichungen**.
2. Die Tabelle zeigt alle Einreichungen mit Titel, Speaker, Status und deiner Bewertung. Die Reiter **Alle**, **Ausstehend**, **Angenommen**, **Abgelehnt** und **Warteliste** filtern die Liste. Mit **Bewertung** (Alle, ab 1 bis ab 5 Sterne) zeigst du nur Einreichungen ab einer Mindestbewertung, mit **Sortierung** („Beste Bewertung zuerst“) stehen die am besten bewerteten oben und unbewertete am Ende. Filter und Sortierung gelten für die ganze Liste, nicht nur für die angezeigte Seite.
3. Klicke auf den Titel (oder die Zeile), um die Details der Einreichung zu öffnen: Talk-Typ, Speaker und Co-Speaker mit Biografie, Firma und Links, Sprache und Level, Hinweise des Speakers, Status, Tags und Abstract. Angezeigt wird der Stand zum Zeitpunkt der Einreichung; spätere Änderungen des Speakers erscheinen hier nicht. Zieht ein Speaker seine Einreichung zurück, verschwindet sie aus dieser Tabelle.
4. Klicke in der Tabelle oder in den Details auf **Annehmen** oder **Ablehnen**. **Annehmen** gilt sofort. **Ablehnen** fragt vorher nach: Im Dialog kannst du eine **Begründung (optional)** von bis zu 1000 Zeichen eingeben und mit **Ablehnen** bestätigen oder mit **Abbrechen** zurückgehen. Die Begründung sieht der Speaker bei seiner Einreichung; du siehst sie in den Details der abgelehnten Einreichung unter **Begründung der Ablehnung**.
5. Mit **Warteliste** (Tabelle) bzw. **Auf die Warteliste** (Details) stellst du eine Einreichung zurück, ohne sie anzunehmen oder abzulehnen. Sie gilt sofort. Der Speaker sieht den Status **Warteliste**; der Talk gehört nicht zum Programm und lässt sich nicht einplanen. Eine Einreichung auf der Warteliste kannst du später noch annehmen oder ablehnen, und ein angenommener oder abgelehnter Talk lässt sich auf die Warteliste setzen (eine Begründung der Ablehnung entfällt dabei).
6. In den Details steht unter **Interne Bewertung** eine Bewertung von 1 bis 5 Sternen (ein Klick auf den gewählten Stern nimmt die Bewertung zurück) und ein **Interner Kommentar** von bis zu 2000 Zeichen. **Bewertung speichern** übernimmt beides, auch wenn nur eines von beiden ausgefüllt ist; eine leere Bewertung ohne Kommentar nimmt sie zurück. Bewertung und Kommentar sieht nur der Organizer der Konferenz, nie der Speaker, und sie ändern nichts an der Entscheidung. Sie lassen sich auch nach der Veröffentlichung des Programms noch ändern.

![Einreichungen](screenshots/22-einreichungen-uebersicht.png)

![Details einer Einreichung](screenshots/22a-einreichung-details.png)

![Interne Bewertung und Kommentar](screenshots/22b-interne-bewertung.png)

![Rückfrage beim Ablehnen](screenshots/23-einreichung-ablehnen.png)

Eine Entscheidung kannst du korrigieren, solange das Programm nicht veröffentlicht ist: Bei einem abgelehnten Talk steht wieder **Annehmen** zur Verfügung, bei einem angenommenen Talk **Ablehnen**; **Warteliste** steht bei jedem Talk zur Verfügung, der nicht schon auf der Warteliste ist. Ein abgelehnter Talk wird erst nach einer Rückfrage („… doch annehmen?“) wieder angenommen; die Ablehnung und ihre Begründung entfallen damit. Nach der Veröffentlichung (Abschnitt 7) sind beide Schaltflächen deaktiviert.

> **Achtung, Fehler in der Anwendung:** War der Talk vor dem Ablehnen (oder vor der Warteliste) schon eingeplant, behält er Zeit und Raum. Nimmst du ihn wieder an, prüft die Anwendung nicht, ob der Raum inzwischen vergeben ist. **Plane den Talk deshalb im Zeitplan aus, bevor du ihn wieder annimmst** (Abschnitt 6).

![Alle Einreichungen entschieden](screenshots/24-einreichungen-entschieden.png)

### Call for Speakers schließen

Sind alle Einreichungen eingegangen:

1. Öffne die Übersichtsseite der Konferenz.
2. Klicke auf **Weiter zu „Call for Speakers geschlossen“**.

Danach werden keine Einreichungen mehr angenommen. Mit **Zurück zu „Call for Speakers“** kannst du den Call wieder öffnen, solange das Programm nicht veröffentlicht ist.

![Call for Speakers geschlossen](screenshots/30-call-for-speakers-geschlossen.png)

## 6. Organizer: Zeit- und Raumplan erstellen

Klicke auf der Konferenzseite auf die Kachel **Zeitplan**. Der Zeitplan-Editor zeigt oben das Formular **Zeitslot hinzufügen**, links die angenommenen Talks, die noch nicht eingeplant sind (**Nicht eingeplant**), und rechts ein Raster aus Zeitslots (Zeilen) und Räumen (Spalten).

![Zeitplan-Editor einer Konferenz ohne Zeitslots](screenshots/25-zeitplan-leer.png)

### Zeitslots anlegen

Bei einer neuen Konferenz ist das Raster leer. Lege zuerst die Zeitslots an, in die du später Talks einplanst. Außerdem müssen unter **Räume** bereits Räume angelegt sein: Ohne Raum gibt es kein Raster, und auch ein angelegter Zeitslot ist nicht zu sehen.

1. Wähle im Formular den **Tag**. Vorbelegt ist der erste Konferenztag; die Auswahl ist auf die Konferenztage begrenzt. Ein Slot außerhalb der Konferenztage wird auch von der Anwendung abgelehnt; die Konferenz braucht dafür Datumsangaben.
2. Trage **Von** und **Bis** ein.
3. Klicke auf **Zeitslot hinzufügen**. Die Meldung „Zeitslot angelegt.“ bestätigt den neuen Slot, und er erscheint als Zeile im Raster.

Nach dem Anlegen schlägt das Formular den nächsten Slot vor: Er beginnt, wenn der vorige endet, und hat dieselbe Länge. So legst du einen Tag mit gleich langen Slots mit wiederholten Klicks an. Beim erneuten Öffnen des Editors schließt das Formular an den letzten vorhandenen Slot an.

![Zeitplan-Editor mit drei Zeitslots](screenshots/25a-zeitplan-mit-zeitslots.png)

Beachte:

- Das Ende muss nach dem Beginn liegen. Einen Slot mit demselben Beginn und Ende gibt es nur einmal. In beiden Fällen ist die Schaltfläche deaktiviert und ein roter Hinweis nennt den Grund.
- Mit **Entfernen** in der Zeitspalte löschst du einen Slot wieder. Der Link erscheint nur bei Slots, in denen kein Talk eingeplant ist. Ein Slot mit eingeplantem Talk lässt sich erst entfernen, nachdem der Talk in einen anderen Slot verschoben wurde.
- Ob ein Slot lang genug für einen Talk ist, prüft die Anwendung erst beim Einplanen (siehe unten).

### Talks verschieben (Drag & Drop)

Sobald das Raster Zeilen hat:

1. Ziehe einen Talk aus **Nicht eingeplant** (oder aus einer anderen Zelle) mit der Maus auf die gewünschte Zelle: die Zeile bestimmt die Zeit, die Spalte den Raum.
2. Lass die Maustaste los. Die Meldung „Talk eingeplant.“ bestätigt die Änderung. Zeit und Raum werden dabei gemeinsam geprüft und gespeichert.

![Talk wird gezogen](screenshots/27-zeitplan-drag.png)

![Talk eingeplant](screenshots/28-zeitplan-nach-drop.png)

Beachte:

- In der Zeitspalte steht über den Uhrzeiten der Wochentag mit Datum. Auch das öffentliche Programm nennt den Tag (Abschnitt 7).
- Die Anwendung lehnt Pläne ab, die nicht funktionieren können. Der Talk springt dann an seine alte Stelle zurück, und eine rote Meldung „Einplanen fehlgeschlagen.“ nennt den Grund auf Deutsch:
  - Der Raum ist zu dieser Zeit schon durch einen anderen angenommenen Talk belegt. Zeiten, die sich überschneiden, zählen als belegt; ein Talk, der genau dann beginnt, wenn der andere endet, ist in Ordnung. Ein abgelehnter Talk und ein Talk auf der Warteliste belegen keinen Raum.
  - Die Zeit liegt außerhalb der Konferenztage.
  - Der Slot ist kürzer als die Dauer des Talk-Typs. Ein längerer Slot ist erlaubt.
  - Der Talk ist nicht angenommen. Abgelehnte Talks und Talks auf der Warteliste lassen sich nicht ziehen.
  - Der Raum wird einem Talk zugewiesen, der noch keine Zeit hat (nur über die Schnittstelle möglich; im Editor legt das Ziehen Zeit und Raum gemeinsam fest).
- Nicht geprüft wird, ob derselbe Speaker zur gleichen Zeit in zwei Räumen auftritt. Die Karten zeigen nur Titel und Status; vergleiche die Speaker bei den **Einreichungen**, ebenso Talk-Typ und Hinweise des Speakers.
- **Achtung, Fehler in der Anwendung:** Eine Zelle zeigt immer nur einen Talk. Ziehst du einen Talk in eine Zelle, in der ein abgelehnter oder wartender Talk liegt, ist danach nur einer der beiden zu sehen, und nicht unbedingt der gerade gezogene. Plane solche Talks zuerst aus.
- Der Editor lässt sich nur mit der Maus bedienen, nicht mit der Tastatur.
- Um einen Talk wieder auszuplanen, klicke in seiner Zelle auf **Ausplanen** oder ziehe ihn in die Spalte **Nicht eingeplant**. Der Talk verliert dabei Zeit und Raum, der Raum ist sofort wieder frei, und die Meldung „Talk ausgeplant.“ bestätigt die Änderung. Das geht auch bei einem Talk, der nach dem Einplanen abgelehnt oder auf die Warteliste gesetzt wurde; er behält seinen Status und lässt sich nicht wieder einplanen. Der Speaker sieht danach keine Zeit und keinen Raum mehr.
- Der Speaker sieht Tag, Uhrzeit und Raum seines angenommenen Talks sofort auf der Talk-Detailseite (Abschnitt 4.5), nicht erst nach der Veröffentlichung.

![Doppelbelegung wird abgelehnt](screenshots/26-zeitplan-doppelbelegung-abgelehnt.png)

## 7. Organizer: Programm veröffentlichen

Alle angenommenen Talks müssen eingeplant sein, und mindestens ein Talk muss angenommen sein. Sonst ist die Schaltfläche deaktiviert und nennt den Grund.

**Prüfe vorher selbst, denn die Veröffentlichung wirkt sofort, ohne Rückfrage, und lässt sich nicht zurücknehmen:**

- Sind alle Einreichungen entschieden? Was noch **Ausstehend** oder auf der **Warteliste** ist, kannst du danach nicht mehr annehmen oder ablehnen.
- Steht im Zeitplan kein abgelehnter oder wartender Talk mehr, und ist jeder angenommene Talk sichtbar?
- Ist kein Speaker zur gleichen Zeit in zwei Räumen eingeplant?
- Stimmen Titel, Zeiten und Räume? Eine Vorschau des öffentlichen Programms gibt es nicht.

Dann:

1. Schließe zuerst den Call for Speakers (Abschnitt 5).
2. Öffne die Übersichtsseite der Konferenz.
3. Klicke auf **Weiter zu „Programm veröffentlicht“**.

![Vor der Veröffentlichung](screenshots/34-vor-veroeffentlichung.png)

Danach steht der Status auf **Programm veröffentlicht**. Er lässt sich nicht mehr zurücksetzen.

![Programm veröffentlicht](screenshots/35-programm-veroeffentlicht.png)

Erst mit der Veröffentlichung wird das Programm für Besucher sichtbar. Bis dahin sehen sie auf der Konferenzseite nur den Hinweis, dass noch kein Programm veröffentlicht ist, auch wenn bereits Talks angenommen und eingeplant sind. Du selbst planst und prüfst im Zeitplan-Editor (Abschnitt 6). Das Programm enthält ausschließlich angenommene Talks; Talks auf der Warteliste gehören nicht dazu und verhindern die Veröffentlichung nicht.

![Konferenzseite vor der Veröffentlichung des Programms](screenshots/29-programm-nicht-veroeffentlicht.png)

Mit der Veröffentlichung wird das Programm festgeschrieben. Alles, was es verändern würde, ist ab dann gesperrt:

- Im **Zeitplan-Editor** lassen sich Talks nicht mehr verschieben, einem anderen Raum zuweisen oder ausplanen. Ein Hinweis oben auf der Seite sagt das, die Karten sind nicht mehr ziehbar und **Ausplanen** entfällt.
- Bei den **Einreichungen** sind **Annehmen**, **Ablehnen** und **Warteliste** deaktiviert. Ein abgelehnter Talk bleibt abgelehnt, ein angenommener bleibt angenommen, ein Talk auf der Warteliste bleibt dort. Bewertung und Kommentar lassen sich weiterhin ändern.
- Ein Raum, in dem ein Talk eingeplant ist, lässt sich nicht löschen. **Bearbeiten** ist bei allen Räumen deaktiviert; ein Hinweis oben auf der Seite sagt das.
- Name, Datum, Ort, Adresse und die Angaben zum Call for Speakers lassen sich nicht mehr ändern. Auf der Übersichtsseite steht „Nicht bearbeitbar“.

Räume ohne Talks, Zeitslots und neue Räume kannst du weiterhin anlegen und entfernen. Speaker können ihre Talks auch nach der Veröffentlichung weiter bearbeiten oder löschen; das Programm zeigt weiterhin den Stand, mit dem der Talk angenommen wurde. Eine Rücknahme der Veröffentlichung, um das Programm doch noch zu ändern, gibt es nicht. Prüfe den Plan daher gründlich, bevor du veröffentlichst.

## 8. Besucher: Programm ansehen

Besucher brauchen kein Konto.

1. Öffne die Startseite. Die Liste **Konferenzen** zeigt alle Konferenzen, die den Entwurfsstatus verlassen haben, mit Zeitraum, Ort und Status.
2. Klicke auf eine Konferenz.
3. Die Seite zeigt Name, Zeitraum, Ort, die Webseite der Konferenz und ihre Beschreibung, sofern der Organizer sie angegeben hat. Nimmt die Konferenz Einreichungen an, stehen darunter die Einreichungsfrist und die Hinweise für Speaker. Darunter folgt unter **Programm** die Tabelle aus Zeit, Räumen und Talks mit Speaker-Namen (Speaker und Co-Speaker) und Talk-Typ. Solange der Organizer das Programm nicht veröffentlicht hat, steht dort „Für diese Konferenz ist noch kein Programm veröffentlicht.“
4. Liegt das Programm auf mehreren Tagen, steht über der Tabelle je Tag ein Reiter mit Wochentag und Datum (z. B. „Di., 18.05.“). Ein Klick darauf zeigt die Talks dieses Tages unter der Überschrift mit ausgeschriebenem Wochentag („Dienstag, 18.05.2027“). Geöffnet ist zuerst der erste Tag, während der Konferenz der heutige. Bei einem Programm an nur einem Tag gibt es keine Reiter.
5. Ein Klick auf einen Talk öffnet die Details: Tag, Uhrzeit und Raum, Talk-Typ, Speaker und Co-Speaker, Sprache und Level (falls angegeben), Tags und Abstract. Mit **✕** schließt du sie wieder. Alle Uhrzeiten auf dieser Seite gelten in der Zeitzone deines Geräts, nicht in der des Veranstaltungsorts.
6. Mit den Auswahlfeldern **Talk-Typ** und **Tag** über der Tabelle zeigst du nur die passenden Talks. **Alle** hebt die Auswahl wieder auf. Das Feld **Talk-Typ** erscheint erst, wenn die Konferenz mehr als einen Talk-Typ im Programm hat, das Feld **Tag**, sobald ein Talk Tags hat.
7. **Kalender (.ics)** neben der Überschrift **Programm** lädt das gesamte Programm als iCalendar-Datei herunter (`program.ics`), die sich in gängige Kalenderprogramme importieren lässt. Jeder Talk ist ein Termin mit Raum als Ort sowie Talk-Typ, Speakern und Abstract als Beschreibung. Zeiten stehen in UTC, das Kalenderprogramm rechnet sie in die eigene Zeitzone um.

![Konferenzliste mit veröffentlichter Konferenz](screenshots/36-oeffentliche-liste-veroeffentlicht.png)

![Öffentliches Programm](screenshots/37-oeffentliches-programm.png)

![Details eines Talks im Programm](screenshots/37a-programm-talk-details.png)

Das Programm ist auch am Smartphone lesbar.

![Programm auf dem Smartphone](screenshots/44-programm-mobil.png)

## 9. Verwaltungsübersicht für Organizer

Unter **Verwaltung** siehst du alle deine Konferenzen mit Datum, Ort und Status. Mit **Verwalten** öffnest du die Übersichtsseite. Die Liste enthält nur deine eigenen Konferenzen. Einreichungen, Zeitplan und Räume fremder Konferenzen kannst du weder lesen noch ändern.

![Verwaltung mit Konferenzen](screenshots/41-organizer-konferenzliste.png)

![Zugriff nur nach Anmeldung](screenshots/38-login-erforderlich.png)

## Anhang A: Bekannte Einschränkungen

Eine vollständige Liste mit Schweregrad und Empfehlungen steht in der **Gap-Analyse** (`Gap-Analyse.md`). Wichtigste Punkte für die tägliche Arbeit:

- Es gibt keine E-Mail-Benachrichtigung an Speaker; sie sehen Entscheidung, Zeit und Raum in der Anwendung und werden dort mit einer Zahl neben **Meine Talks** auf Neuigkeiten hingewiesen (Abschnitt 4.5).
- Die Stammdaten der Konferenz (auch Beschreibung, Webseite, Einreichungsfrist und Hinweise für Speaker) sind bis zur Veröffentlichung korrigierbar, danach gesperrt (Abschnitt 3.2). Speaker erfahren von einer Änderung des Datums oder Ortes nichts; diese Änderungen werden nicht gemeldet.
- **Fehler:** Wird ein eingeplanter Talk abgelehnt oder auf die Warteliste gesetzt und später wieder angenommen, kann eine Doppelbelegung entstehen, bei der ein Talk im Zeitplan und im öffentlichen Programm unsichtbar ist. Vorher ausplanen (Abschnitte 5 und 6).
- Derselbe Speaker lässt sich gleichzeitig in zwei Räumen einplanen.
- Pausen und Programmpunkte ohne Einreichung gibt es nicht.
- Uhrzeiten erscheinen in der Zeitzone des Betrachters.
- Die Veröffentlichung wirkt ohne Rückfrage.
- Die Veröffentlichung lässt sich nicht zurücknehmen. Danach sind Entscheidungen und Zeitplan gesperrt, ein nachträgliches Ändern des Programms ist nicht vorgesehen (Abschnitt 7).
