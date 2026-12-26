# MeetYourStreet · Entscheidungen (Federführung Hermes)

Jede Entscheidung: Datum · Frage · Wahl · Begründung · verworfene Alternative. Bindend; in den Unterlagen als `[ENT]`.

## 26.12.2026 · E-MYS-01 · Teilung von WP-03 (Konto)

- **Frage:** WP-03 umfasst Schema, Regeln, Datenzugriff, Endpunkte, Oberfläche und E-Mail-Versand — zu groß für ein prüfbares Paket.
- **Wahl:** Vier Durchgänge: MYS-03-01 Datenhaltung/Regeln (abgenommen) · MYS-03-02 Abläufe im Kern und Datenzugriff · MYS-03-03 Endpunkte und Anmeldung (Mys.Web) · MYS-03-04 Oberfläche.
- **Begründung:** „Ein Auftrag = ein Paket" (VORAB-PLAN.md); die Oberfläche braucht zuerst eine Definition in `uistructure.md` (U0), die noch fehlt.
- **Verworfen:** alles in einem Paket; Endpunkte/Oberfläche vor der Ergänzung von `uistructure.md`.

## 26.12.2026 · E-MYS-02 · KONTO-02 Aufbewahrungsfrist nach Löschung

- **Frage:** Wie lange bleibt die pseudonyme `konto_id` nach einer Kontolöschung bestehen?
- **Wahl:** Keine Frist im Programm erfinden. Die Löschung leert die personenbezogenen Felder, löscht `sitzung`, `konto_bestaetigung`, `konto_rolle`, `konto_extern` und lässt `konto_id` pseudonym stehen. Die Frist ist Betreiberkonfiguration und gehört in die Betriebsanleitung (WP-09); Fristablauf allein bewirkt keine Anonymisierung.
- **Begründung:** `datastructure.md` § 21 und README § 8.4 verlangen ausdrücklich, keine Frist zu erfinden und Pseudonymisierung von Anonymisierung zu trennen.
- **Verworfen:** feste Frist (z. B. 30 Tage) im Code.

## 26.12.2026 · E-MYS-03 · KONTO-03 Passwort-Richtlinie und Fehlversuche

- **Frage:** Mindestanforderung an das Passwort und Schutz vor Fehlversuchen.
- **Wahl:** Im Kern Mindestlänge 12 Zeichen, keine erzwungenen Zeichenklassen, nie Klartext. Drosselung des Anmeldewegs je Konto netzseitig über das etablierte ASP.NET-Core-Verfahren (Rate Limiting) in MYS-03-03; im Kern kein Sperrzähler.
- **Begründung:** praktisch und einfach, ohne neue Tabelle/Schemaänderung; nutzt das in `datastructure.md` § 14 vorgesehene ASP.NET-Core-Verfahren.
- **Verworfen:** eigene Sperrtabelle nach N Fehlversuchen (Schemaänderung, in Stufe 1 nicht nötig).

## 26.12.2026 · E-MYS-04 · KONTO-04 E-Mail-Versandweg

- **Frage:** Wie werden Bestätigungs- und Reset-Mails versendet?
- **Wahl:** Im Kern nur eine Versandnaht: mys erzeugt Token und Hash und gibt den Klartext-Token genau einmal an die Naht. Der konkrete SMTP-Zugang ist Betreiberkonfiguration (Zugangsdaten = äußere Grenze) und wird erst im Betrieb (WP-09, `.env`) gesetzt. In diesem Paket kein echter Versand, keine Zugangsdaten, kein Versand an Dritte.
- **Begründung:** P5 und README § 8.4 („nichts an Dritte"); Zugangsdaten dürfen nicht im Projektordner liegen.
- **Verworfen:** fester SMTP-Anbieter im Code.

## 26.12.2026 · E-MYS-05 · KONTO-06 Datensparsame Gerätekennung

- **Frage:** Wie wird die pseudonyme Gerätekennung gebildet?
- **Wahl:** Der Aufrufer liefert eine Gerätekennung; der Kern speichert sie als gekürzten SHA-256-Wert. Keine IP-Adresse, keine Rohdaten des Geräts.
- **Begründung:** datensparsam (README § 8.4); vorhandene Hash-Technik (`TokenHasher`) wird wiederverwendet.
- **Verworfen:** IP-Adresse oder vollständiger Nutzeragent.
