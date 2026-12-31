/* MeetYourStreet · A6 Mein Konto (U2, U3, U5, E-MYS-06, E-MYS-56, E-MYS-58, E-MYS-59, E-MYS-63).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen.
   Kein Passwort und kein Token im lokalen Speicher. */
(function () {
  'use strict';

  var ANMELDEN_PFAD = './anmelden.html';

  document.addEventListener('alpine:init', function () {
    Alpine.data('konto', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        sitzungen: [],
        zustand: 'laedt',
        laeuft: false,
        meldung: '',
        fehlerText: '',
        fehlerCode: '',
        aktionsFehlerText: '',
        aktionsFehlerCode: '',
        dunkel: false,
        neuerAnzeigename: '',
        ortWechseln: false,
        suchWert: '',
        suchErgebnis: [],
        suchFehler: '',
        gewaehlterOrt: null,
        bestaetigungId: '',
        bestaetigungOrtId: '',
        loeschWort: '',
        voreinstellungen: {
          art: 'nicht_bestimmt',
          ortId: null,
          ortName: '',
          empfaengerkreis: 'heimatort',
          zeitVon: '',
          zeitBis: ''
        },
        voreinstellungenZustand: 'laedt',
        voreinstellungenMeldung: '',
        voreinstellungenFehlerText: '',
        voreinstellungenFehlerCode: '',

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          await this.metaLaden();
          await this.kontoLaden();
          await this.voreinstellungenLaden();
        },

        async metaLaden() {
          try {
            var antwort = await fetch(Mys.API_BASIS + '/meta', { headers: { 'Accept': 'application/json' } });
            if (antwort.ok) {
              var daten = await antwort.json();
              this.meta = { mys: daten.mys === true, rwi: daten.rwi === true };
            } else {
              this.meta = { mys: false, rwi: false };
            }
          } catch (e) {
            this.meta = { mys: false, rwi: false };
          }
        },

        async kontoLaden() {
          this.zustand = 'laedt';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto', { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.fehlerText = fehler.text;
              this.fehlerCode = fehler.code;
              this.zustand = 'fehler';
              return;
            }
            var daten = await antwort.json();
            this.konto = daten;
            if (!this.bestaetigungId && daten.ortsbestaetigungId) {
              this.bestaetigungId = daten.ortsbestaetigungId;
              this.bestaetigungOrtId = daten.ort_id || '';
            }
            if (daten.ort_id && daten.ort) {
              this.ort = { ort_id: daten.ort_id, name: daten.ort };
              Mys.speichereOrt(this.ort);
            }
            await this.sitzungenLaden();
            this.zustand = 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Kontodaten konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        async sitzungenLaden() {
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/sitzungen', { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (!antwort.ok) {
              this.sitzungen = [];
              return;
            }
            var daten = await antwort.json();
            this.sitzungen = Array.isArray(daten) ? daten : [];
          } catch (e) {
            this.sitzungen = [];
          }
        },

        async erneutVersuchen() {
          if (this.laeuft) {
            return;
          }
          await this.metaLaden();
          await this.kontoLaden();
        },

        themaWechseln() {
          this.themaSetzen(this.dunkel ? 'light' : 'dark');
        },

        themaSetzen(thema) {
          this.dunkel = thema === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          Mys.speichereThema(this.dunkel ? 'dark' : 'light');
        },

        offeneBestaetigungSichtbar() {
          if (this.bestaetigungId && this.bestaetigungOrtId) {
            return true;
          }
          return !!(this.konto && this.konto.ortszugehoerigkeit_status !== 'bestaetigt');
        },

        aktionsFehlerLeeren() {
          this.aktionsFehlerText = '';
          this.aktionsFehlerCode = '';
        },

        aktionsFehlerSetzen(text, code) {
          this.meldung = '';
          this.aktionsFehlerText = text;
          this.aktionsFehlerCode = code ? String(code) : '';
        },

        erfolgSetzen(text) {
          this.aktionsFehlerText = '';
          this.aktionsFehlerCode = '';
          this.meldung = text;
        },

        async anzeigenameSpeichern() {
          if (this.laeuft) {
            return;
          }
          var name = (this.neuerAnzeigename || '').trim();
          if (!name) {
            this.aktionsFehlerSetzen('Bitte gib einen Anzeigenamen ein.', 400);
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/anzeigename', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({ anzeigename: name })
            });
            if (antwort.status === 204) {
              if (this.konto) {
                this.konto.anzeigename = name;
              }
              this.neuerAnzeigename = '';
              this.erfolgSetzen('Dein Anzeigename ist gespeichert.');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Der Anzeigename konnte nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async ortSuchen() {
          this.suchFehler = '';
          this.suchErgebnis = [];
          var wert = (this.suchWert || '').trim();
          if (!wert) {
            this.suchFehler = 'Bitte gib eine Postleitzahl oder einen Ortsnamen ein.';
            return;
          }
          var parameter = new URLSearchParams();
          parameter.set('land', 'DE');
          if (/^[0-9 ]+$/.test(wert)) {
            parameter.set('plz', wert.replace(/ /g, ''));
          } else {
            parameter.set('name', wert);
          }
          try {
            var antwort = await fetch(Mys.API_BASIS + '/orte?' + parameter.toString(), {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.suchFehler = fehler.text;
              return;
            }
            var daten = await antwort.json();
            this.suchErgebnis = Array.isArray(daten.orte) ? daten.orte : [];
            if (this.suchErgebnis.length === 0) {
              this.suchFehler = 'Dazu haben wir keinen Ort gefunden. Bitte versuche eine andere Schreibweise.';
            }
          } catch (e) {
            this.suchFehler = 'Die Ortssuche hat gerade nicht geklappt. Bitte versuche es noch einmal.';
          }
        },

        ortWaehlen(ort) {
          if (!ort || !ort.ort_id) {
            return;
          }
          this.gewaehlterOrt = { ort_id: ort.ort_id, name: ort.name || '' };
          this.suchErgebnis = [];
          this.suchWert = '';
          this.suchFehler = '';
        },

        ortAnzeige(ort) {
          return Mys.ortAnzeige(ort);
        },

        async wohnortWechseln() {
          if (this.laeuft) {
            return;
          }
          if (!this.gewaehlterOrt || !this.gewaehlterOrt.ort_id) {
            this.aktionsFehlerSetzen('Bitte wähle zuerst einen Ort.', 400);
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/wohnort', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({
                neueOrtId: this.gewaehlterOrt.ort_id
              })
            });
            if (antwort.status === 200) {
              var daten = await antwort.json();
              this.bestaetigungId = daten && daten.bestaetigungId ? daten.bestaetigungId : '';
              this.bestaetigungOrtId = this.gewaehlterOrt.ort_id;
              this.gewaehlterOrt = null;
              this.ortWechseln = false;
              await this.kontoLaden();
              this.erfolgSetzen('Dein Wohnort ist geändert. Bitte bestätige deinen Ort.');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Der Wohnort konnte nicht geändert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async ortsbestaetigungBestaetigen() {
          if (this.laeuft) {
            return;
          }
          if (!this.bestaetigungId || !this.bestaetigungOrtId) {
            this.aktionsFehlerSetzen('Es liegt keine offene Ortsbestätigung vor.', 400);
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/ortsbestaetigung', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({
                bestaetigungId: this.bestaetigungId,
                ortId: this.bestaetigungOrtId
              })
            });
            if (antwort.status === 204) {
              this.bestaetigungId = '';
              this.bestaetigungOrtId = '';
              await this.kontoLaden();
              this.erfolgSetzen('Deine Ortszugehörigkeit ist bestätigt.');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Die Ortszugehörigkeit konnte nicht bestätigt werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async sitzungAbmelden(s) {
          if (this.laeuft) {
            return;
          }
          if (!s || !s.sitzungId) {
            this.aktionsFehlerSetzen('Die Sitzung konnte nicht abgemeldet werden.', 400);
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/sitzungen/' + encodeURIComponent(s.sitzungId), {
              method: 'DELETE',
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 204) {
              await this.sitzungenLaden();
              this.erfolgSetzen('Die Sitzung ist beendet.');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (antwort.status === 404) {
              this.aktionsFehlerSetzen('Die Sitzung wurde nicht gefunden. Bitte lade die Seite neu.', 404);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Das Abmelden hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async alleSitzungenAbmelden() {
          if (this.laeuft) {
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/abmeldung/alle', {
              method: 'POST',
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 204 || antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Das Abmelden hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async kontoLoeschen() {
          if (this.laeuft) {
            return;
          }
          if (this.loeschWort !== 'LÖSCHEN') {
            this.aktionsFehlerSetzen('Bitte gib zur Bestätigung „LÖSCHEN" ein.', 400);
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/konto', {
              method: 'DELETE',
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 204) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Das Konto konnte nicht gelöscht werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async abmelden() {
          if (this.laeuft) {
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/abmeldung', {
              method: 'POST',
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 204 || antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Das Abmelden hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        voreinstellungenUebernehmen(daten) {
          var d = daten || {};
          this.voreinstellungen = {
            art: d.art || 'nicht_bestimmt',
            ortId: d.ortId || null,
            ortName: d.ortName || '',
            empfaengerkreis: d.empfaengerkreis === 'nachbarschaft' ? 'nachbarschaft' : 'heimatort',
            zeitVon: d.zeitVon || '',
            zeitBis: d.zeitBis || ''
          };
        },

        async voreinstellungenLaden() {
          this.voreinstellungenZustand = 'laedt';
          this.voreinstellungenFehlerText = '';
          this.voreinstellungenFehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/voreinstellungen', {
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.voreinstellungenFehlerText = fehler.text;
              this.voreinstellungenFehlerCode = fehler.code;
              this.voreinstellungenZustand = 'fehler';
              return;
            }
            var daten = await antwort.json();
            this.voreinstellungenUebernehmen(daten);
            this.voreinstellungenZustand = 'gefuellt';
          } catch (e) {
            this.voreinstellungenFehlerText = 'Die Voreinstellungen konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.voreinstellungenFehlerCode = 'netz';
            this.voreinstellungenZustand = 'fehler';
          }
        },

        async voreinstellungenSpeichern() {
          if (this.laeuft) {
            return;
          }
          var zeitVon = (this.voreinstellungen.zeitVon || '').trim();
          var zeitBis = (this.voreinstellungen.zeitBis || '').trim();
          if (zeitBis && !zeitVon) {
            this.voreinstellungenMeldung = '';
            this.voreinstellungenFehlerText = 'Bitte gib zuerst eine Startzeit ein, wenn du eine Endzeit wählst.';
            this.voreinstellungenFehlerCode = '400';
            return;
          }
          this.laeuft = true;
          this.voreinstellungenMeldung = '';
          this.voreinstellungenFehlerText = '';
          this.voreinstellungenFehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/voreinstellungen', {
              method: 'PATCH',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({
                art: this.voreinstellungen.art,
                ortId: this.voreinstellungen.ortId,
                empfaengerkreis: this.voreinstellungen.empfaengerkreis,
                zeitVon: zeitVon || null,
                zeitBis: zeitBis || null
              })
            });
            if (antwort.status === 200) {
              var daten = await antwort.json();
              this.voreinstellungenUebernehmen(daten);
              this.voreinstellungenMeldung = 'Deine Voreinstellungen sind gespeichert.';
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.voreinstellungenFehlerText = fehler.text;
            this.voreinstellungenFehlerCode = fehler.code;
          } catch (e) {
            this.voreinstellungenFehlerText = 'Die Voreinstellungen konnten nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.voreinstellungenFehlerCode = 'netz';
          } finally {
            this.laeuft = false;
          }
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        }
      };
    });
  });
})();
