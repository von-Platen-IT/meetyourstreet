/* MeetYourStreet · A7 Thema (U2, U3, E-MYS-74).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen,
   kein Speichern im Browser, keine Rueckfrage im Browser. */
(function () {
  'use strict';

  function leseId() {
    try {
      var parameter = new URLSearchParams(window.location.search);
      var id = parameter.get('id');
      return typeof id === 'string' ? id.trim() : '';
    } catch (e) {
      return '';
    }
  }

  function gueltigeId(id) {
    return /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(id);
  }

  document.addEventListener('alpine:init', function () {
    Alpine.data('thema', function () {
      return {
        meta: { mys: true, rwi: true },
        ort: null,
        themaId: '',
        thema: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.themaId = leseId();
          await this.metaLaden();
          if (!this.themaId || !gueltigeId(this.themaId)) {
            this.nichtGefunden();
            return;
          }
          await this.themaLaden();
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

        async themaLaden() {
          this.zustand = 'laedt';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/themen/' + encodeURIComponent(this.themaId),
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 404) {
              this.nichtGefunden();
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
            this.thema = daten || null;
            if (!this.thema) {
              this.nichtGefunden();
              return;
            }
            this.zustand = 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Das Thema konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        nichtGefunden() {
          this.fehlerText = 'Dieses Thema gibt es nicht oder es hat keine Beiträge mehr.';
          this.fehlerCode = '404';
          this.zustand = 'fehler';
        },

        async erneutVersuchen() {
          await this.metaLaden();
          if (!this.themaId || !gueltigeId(this.themaId)) {
            this.nichtGefunden();
            return;
          }
          await this.themaLaden();
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        }
      };
    });
  });
})();
