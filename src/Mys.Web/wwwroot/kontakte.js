/* MeetYourStreet · A17 Kontaktliste (MYS-13-07, E-MYS-195).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  var ANMELDEN_PFAD = './anmelden.html';
  var GESPRAECHE_PFAD = './gespraeche.html';

  document.addEventListener('alpine:init', function () {
    Alpine.data('kontakte', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        kontakte: [],
        hatMehr: false,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        nichtBestaetigt: false,
        laeuft: false,
        aktionsFehlerText: '',
        aktionsFehlerCode: '',
        dunkel: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          await this.metaLaden();
          await this.kontoLaden();
          await this.kontakteLaden();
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

        async kontakteLaden() {
          this.zustand = 'laedt';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/kontakte', {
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
            this.kontakte = Array.isArray(daten.kontakte) ? daten.kontakte : [];
            this.hatMehr = daten.hatMehr === true;
            this.zustand = this.kontakte.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Kontakte konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        async mehrLaden() {
          if (this.laeuft) {
            return;
          }
          this.laeuft = true;
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/kontakte?limit=200',
              { headers: { 'Accept': 'application/json' } });
            if (!antwort.ok) {
              return;
            }
            var daten = await antwort.json();
            this.kontakte = Array.isArray(daten.kontakte) ? daten.kontakte : [];
            this.hatMehr = daten.hatMehr === true;
            this.zustand = this.kontakte.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            /* Liste bleibt stehen. */
          } finally {
            this.laeuft = false;
          }
        },

        async erneutVersuchen() {
          if (this.laeuft) {
            return;
          }
          await this.metaLaden();
          await this.kontoLaden();
          await this.kontakteLaden();
        },

        async schreiben(k) {
          if (this.laeuft || !k || !k.kontoId || !k.schreibbar) {
            return;
          }
          this.laeuft = true;
          this.aktionsFehlerText = '';
          this.aktionsFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/kontakte/' + encodeURIComponent(k.kontoId) + '/gespraech',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 200) {
              var daten = await antwort.json();
              if (daten && daten.gespraechId) {
                window.location.assign(GESPRAECHE_PFAD + '?gespraech=' + encodeURIComponent(daten.gespraechId));
                return;
              }
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerText = fehler.text;
            this.aktionsFehlerCode = fehler.code;
          } catch (e) {
            this.aktionsFehlerText = 'Das hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.aktionsFehlerCode = 'netz';
          } finally {
            this.laeuft = false;
          }
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        }
      };
    });
  });
})();
