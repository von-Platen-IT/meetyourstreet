# Auftrag an Zoo Code

Kennung: MYS-03-02
Freigabe: BEREIT
Auto-Weiter: JA

## WP-03 · Konto, Teil 2: Abläufe im Kern und Datenzugriff (ohne Endpunkte, Oberfläche, echten E-Mail-Versand)

Rolle: Datenhaltung. Teil 1 (`MYS-03-01`) ist abgenommen. Teil 2 setzt die fachlichen Abläufe aus `datastructure.md` Teil 2 § 20 im Kern und Datenzugriff um: Registrierung abschließen, Anmeldung, E-Mail-Bestätigung, Passwort-Reset, Wohnortwechsel, Sperre, Löschung und gezieltes Abmelden. Weiterhin **ohne** HTTP-Endpunkte, **ohne** Oberfläche und **ohne** echten E-Mail-Versand.

**Erlaubte Änderungen:** `src/Mys.Core/**` (nur Regeln und Nähte), `src/Mys.Data/**`, `tests/Mys.Tests/**`, `docs/konto-teil2-protokoll.md` (neu), `datastructure.md` (nur: KONTO-02, KONTO-03, KONTO-04, KONTO-06 in § 23 auf `[ENT]` setzen, Wortlaut gemäß `docs/entscheidungen.md`). **Nicht:** `db/mys-schema.sql` (keine Schemaänderung), HTTP-Endpunkte (`Mys.Web`), Oberfläche, echter E-Mail-Versand, Rollenliste (KONTO-01), `IKontoQuelle` (KONTO-05), RWI-Änderungen.

**Bindende Entscheidungen (`docs/entscheidungen.md`):** KONTO-02 keine Frist im Programm, `konto_id` bleibt pseudonym · KONTO-03 Kern-Passwort mindestens 12 Zeichen, Drosselung netzseitig in Teil 3 · KONTO-04 nur Versandnaht, SMTP-Zugang später als Konfiguration · KONTO-06 Gerätekennung als gekürzter SHA-256-Wert, keine IP.

**Schritte:**
1. **Registrierung abschließen:** Konto anlegen (Teil 1), Ortsstatus `unbestaetigt`, E-Mail-Bestätigung anlegen (Token erzeugen, nur Hash speichern). Ohne Ortswahl kein Abschluss (M02). Verbrauch setzt `email_bestaetigt_am` und `verbraucht_am`; abgelaufene oder verbrauchte Token werden abgewiesen.
2. **Anmeldung:** lokalen Konten E-Mail + Passwort prüfen (`PasswortHasher`, Mindestlänge 12), `zustand` prüfen (`gesperrt`/`geloescht` abgewiesen, keine Sitzung), bei Erfolg Sitzung anlegen (`schluessel_hash`, `geraet_kennung` nach KONTO-06), `zuletzt_angemeldet_am` setzen.
3. **Passwort-Reset:** Token (Zweck `passwort_reset`) anlegen und verbrauchen; danach neuen `passwort_hash`, neuen `sicherheits_stempel`, alle Sitzungen widerrufen (`widerrufen_grund = 'passwort_reset'`).
4. **Wohnortwechsel:** neue `ort_id`, `ortszugehoerigkeit_status = 'unbestaetigt'`, alte Ortsbestätigungen ungültig, neue Bestätigung (Zweck `ortszugehoerigkeit`, neue `ort_id`). `konto_id` bleibt (Gegenbeispiel 4/9).
5. **Sperre:** `zustand = 'gesperrt'`, `gesperrt_am`, `sperrgrund`; alle Sitzungen widerrufen (`widerrufen_grund = 'sperre'`); Anmeldung abgewiesen; Inhalte bleiben.
6. **Löschung:** `zustand = 'geloescht'`, `geloescht_am`; personenbezogene Felder nach § 14 leeren; `sitzung`, `konto_bestaetigung`, `konto_rolle`, `konto_extern` löschen; `konto_id` bleibt pseudonym (keine Frist erfinden, KONTO-02). Keine automatische Anonymisierung.
7. **Gezieltes Abmelden:** eine Sitzung oder alle Sitzungen eines Kontos widerrufen; andere Sitzungen bleiben gültig (M04, Gegenbeispiel 3).
8. **Versandnaht:** der Kern gibt den Klartext-Token genau einmal an eine Naht zurück; in diesem Paket kein echter Versand (KONTO-04).
9. **Tests und Gegenproben (eigene Prüfdatenbank, Container `mys-db`, Port 5435):** falsches Passwort → keine Sitzung (Gegenbeispiel 2); gesperrtes oder gelöschtes Konto → Anmeldung abgewiesen (Gegenbeispiel 6); Abmelden lässt andere Sitzungen gültig; Wohnortwechsel ändert `konto_id` nicht (Gegenbeispiel 4); Ortsbestätigung für Ort A gilt nicht für Ort B (Gegenbeispiel 9); Löschung leert personenbezogene Felder und löscht Sitzungen/Bestätigungen/Rollen/`konto_extern` (Gegenbeispiel 5); Passwort-Reset widerruft alle Sitzungen und erneuert `sicherheits_stempel`; keine Zusammenführung über gleiche E-Mail (Gegenbeispiel 8).
10. **Nachweis:** `dotnet build Mys.slnx` und `dotnet test --solution Mys.slnx` mit eigener Prüfdatenbank erfolgreich; Container danach stoppen; `docs/konto-teil2-protokoll.md` mit Datum, Vorgehen je Ablauf, Beispiel und Gegenbeispiel sowie Testergebnis, ohne Zugangsdaten. Keine Migration beim Dienststart.

Kurzbericht gemäß AGENTS.md. Keine Folgeaufträge, dann Stopp.
