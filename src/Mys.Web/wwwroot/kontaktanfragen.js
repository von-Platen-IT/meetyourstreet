/* MeetYourStreet · Kontaktanfragen annehmen oder ablehnen (E-MYS-169, WP-12-25).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein freier Text, kein Eingabefeld (E-MYS-65). Keine absoluten Adressen. */
(function () {
  'use strict';

  var ANMELDEN_PFAD = './anmelden.html';
  var GESPRAECHE_PFAD = './gespraeche.html';

  document.addEventListener('alpine:init', function () {
    Alpine.data('kontaktanfragen', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        nichtBestaetigt: false,
        laeuft: false,
        meldung: '',
        aktionsFehlerText: '',
        aktionsFehlerCode: '',
        dunkel: false,
        anfragen: [],
        eingehend: [],
        ausgehend: [],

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
              if (daten.ortszugehoerigkeit_status !== 'bestaetigt') {
                this.nichtBestaetigt = true;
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
            var antwort = await fetch(Mys.API_BASIS + '/kontaktanfragen', {
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (antwort.status === 403) {
              this.nichtBestaetigt = true;
              this.zustand = 'leer';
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
            this.anfragen = Array.isArray(daten) ? daten : [];
            this.anfragenAufteilen();
            this.zustand = this.anfragen.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Kontaktanfragen konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        anfragenAufteilen() {
          var eigeneId = this.konto ? this.konto.konto_id : null;
          var eingehend = [];
          var ausgehend = [];
          for (var i = 0; i < this.anfragen.length; i++) {
            var a = this.anfragen[i];
            if (!a) {
              continue;
            }
            if (a.vonKontoId === eigeneId) {
              ausgehend.push(a);
            } else if (a.anKontoId === eigeneId) {
              eingehend.push(a);
            }
          }
          eingehend.sort(this.nachZeitAbsteigend);
          ausgehend.sort(this.nachZeitAbsteigend);
          this.eingehend = eingehend;
          this.ausgehend = ausgehend;
        },

        nachZeitAbsteigend(a, b) {
          var ta = a && a.erstelltAm ? Date.parse(a.erstelltAm) : 0;
          var tb = b && b.erstelltAm ? Date.parse(b.erstelltAm) : 0;
          return tb - ta;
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

        async annehmen(a) {
          await this.anfrageAktion(a, 'annehmen');
        },

        async ablehnen(a) {
          await this.anfrageAktion(a, 'ablehnen');
        },

        async zurueckziehen(a) {
          await this.anfrageAktion(a, 'zurueckziehen');
        },

        async anfrageAktion(a, weg) {
          if (this.laeuft || !a || !a.kontaktanfrageId) {
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/kontaktanfragen/' + encodeURIComponent(a.kontaktanfrageId) + '/' + weg,
              { method: 'POST', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 200) {
              if (weg === 'annehmen') {
                var daten = null;
                try {
                  daten = await antwort.json();
                } catch (e) {
                  daten = null;
                }
                if (daten && daten.gespraechId) {
                  window.location.assign(GESPRAECHE_PFAD + '?gespraech=' + encodeURIComponent(daten.gespraechId));
                  return;
                }
              }
              await this.datenLaden();
              this.erfolgSetzen('Erledigt.');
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
