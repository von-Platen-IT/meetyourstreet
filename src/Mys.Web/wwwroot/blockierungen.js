/* MeetYourStreet · Blockierte Personen sehen und freigeben (E-MYS-170, WP-12-26).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein freier Text, kein Eingabefeld. Keine absoluten Adressen. */
(function () {
  'use strict';

  var ANMELDEN_PFAD = './anmelden.html';

  document.addEventListener('alpine:init', function () {
    Alpine.data('blockierungen', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        laeuft: false,
        meldung: '',
        aktionsFehlerText: '',
        aktionsFehlerCode: '',
        dunkel: false,
        sperren: [],

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          await this.metaLaden();
          await this.kontoLaden();
          await this.datenLaden();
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
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto', { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (antwort.ok) {
              var daten = await antwort.json();
              this.konto = daten;
              if (daten.ort_id && daten.ort) {
                this.ort = { ort_id: daten.ort_id, name: daten.ort };
                Mys.speichereOrt(this.ort);
              }
            } else {
              this.konto = null;
            }
          } catch (e) {
            this.konto = null;
          }
        },

        async datenLaden() {
          this.zustand = 'laedt';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/sperren', {
              headers: { 'Accept': 'application/json' }
            });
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
            this.sperren = Array.isArray(daten) ? daten : [];
            this.zustand = this.sperren.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die blockierten Personen konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        async erneutVersuchen() {
          if (this.laeuft) {
            return;
          }
          await this.metaLaden();
          await this.kontoLaden();
          await this.datenLaden();
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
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

        async freigeben(a) {
          if (this.laeuft || !a || !a.sperreId) {
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/sperren/' + encodeURIComponent(a.sperreId),
              { method: 'DELETE', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 204) {
              this.sperren = this.sperren.filter(function (s) {
                return s.sperreId !== a.sperreId;
              });
              this.zustand = this.sperren.length === 0 ? 'leer' : 'gefuellt';
              this.erfolgSetzen('Freigegeben.');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Das hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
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
