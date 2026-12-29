# Sicherheitsmeldungen für MeetYourStreet

Wir nehmen Sicherheitsmeldungen ernst. Diese Datei beschreibt, wie eine Sicherheitslücke gemeldet
wird und was du erwarten kannst (README § 3.7 O6).

## Wie melden

- **Kontaktweg:** Melde eine Sicherheitslücke über die vom Betreiber der jeweiligen Instanz in
  `MeetYourStreet:Betreiber:Kontakt` eingetragene Adresse. Für Meldungen zur Software selbst nutze
  das öffentliche Quelltext-Repository des Projekts.
- Beschreibe die Lücke so genau wie möglich: betroffene Datei oder Endpunkt, Schritte zum
  Nachstellen, mögliche Auswirkung.
- **Keine Geheimnisse in der Meldung:** keine Kennwörter, keine Zugangsdaten, keine personenbezogenen
  Daten Dritter. Sende keine echten Zugangsdaten mit.

## Was zugesagt wird

- **Eingangsbestätigung:** Wir bestätigen den Eingang einer Meldung.
- **Keine Ausnutzung:** Wir nutzen eine gemeldete Lücke nicht aus und geben sie nicht weiter, bevor
  sie behoben ist.
- Wir prüfen die Meldung und melden uns mit dem weiteren Vorgehen.

## Keine Geheimnisse im Repository

Im Quelltext und in den Konfigurationsbeispielen stehen keine Zugangsdaten und keine echten
Betreiberangaben. Die Datei `.env.example` enthält nur leere Platzhalter.

## Testbetrieb und Testprotokoll

`MeetYourStreet:Testbetrieb` und `MeetYourStreet:Testprotokoll` sind **nur für Entwicklung und Test**
gedacht — in Produktion aus lassen. Der Testbetrieb gibt Bestätigungs- und Reset-Links in der Antwort
aus; das Testprotokoll schreibt Anfragezeilen ohne Kopfzeilen, Inhalte oder Token.
