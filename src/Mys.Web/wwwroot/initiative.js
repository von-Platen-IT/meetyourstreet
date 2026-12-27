/* MeetYourStreet · A10 Initiative (U2, U3, E-MYS-81).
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
    Alpine.data('initiative', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        initiativeId: '',
        initiative: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,
        adresse: '',
        adresseZeigen: false,
        kopiert: false,
        beitrittLaeuft: false,
        beitrittMeldung: '',
        beitrittFehlerText: '',
        beitrittFehlerCode: '',

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.initiativeId = leseId();
          await this.metaLaden();
          await this.kontoLaden();
          if (!this.initiativeId || !gueltigeId(this.initiativeId)) {
            this.unbekannt();
            return;
          }
          await this.initiativeLaden();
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

        async initiativeLaden(ohneLaedt) {
          if (!ohneLaedt) {
            this.zustand = 'laedt';
          }
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/initiativen/' + encodeURIComponent(this.initiativeId),
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 404) {
              this.unbekannt();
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
            this.initiative = daten || null;
            if (!this.initiative) {
              this.unbekannt();
              return;
            }
            this.zustand = 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Initiative konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        unbekannt() {
          this.fehlerText = 'Diese Initiative gibt es nicht oder ist nicht mehr sichtbar.';
          this.fehlerCode = '404';
          this.zustand = 'unbekannt';
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          if (!this.initiativeId || !gueltigeId(this.initiativeId)) {
            this.unbekannt();
            return;
          }
          await this.initiativeLaden();
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        },

        async weiterempfehlen() {
          var adresse = window.location.href;
          this.adresse = adresse;
          this.kopiert = false;
          try {
            if (navigator.clipboard && navigator.clipboard.writeText) {
              await navigator.clipboard.writeText(adresse);
              this.kopiert = true;
              this.adresseZeigen = false;
              return;
            }
          } catch (e) {
            /* Rueckfall: Adresse zum Kopieren anzeigen */
          }
          this.adresseZeigen = true;
        },

        titelText() {
          return this.initiative && this.initiative.titel ? this.initiative.titel : '';
        },

        zielText() {
          return this.initiative && this.initiative.ziel ? this.initiative.ziel : '';
        },

        aushangAdresse() {
          var id = this.initiative && this.initiative.ursprung_beitrag_id
            ? this.initiative.ursprung_beitrag_id
            : '';
          return '/beitrag.html?id=' + encodeURIComponent(id);
        },

        ergebnisAdresse() {
          var id = this.initiative && this.initiative.ergebnis_beitrag_id
            ? this.initiative.ergebnis_beitrag_id
            : '';
          return '/beitrag.html?id=' + encodeURIComponent(id);
        },

        zustandSatz() {
          if (!this.initiative) {
            return '';
          }
          if (this.initiative.zustand === 'aktiv') {
            return 'Diese Initiative läuft.';
          }
          if (this.initiative.zustand === 'abgeschlossen') {
            return 'Diese Initiative ist abgeschlossen.';
          }
          if (this.initiative.zustand === 'geschlossen') {
            return 'Diese Initiative wurde geschlossen.';
          }
          return '';
        },

        async beitrittSenden() {
          if (this.beitrittLaeuft || !this.initiative) {
            return;
          }
          this.beitrittLaeuft = true;
          this.beitrittMeldung = '';
          this.beitrittFehlerText = '';
          this.beitrittFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/initiativen/' + encodeURIComponent(this.initiativeId) + '/mitglieder',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 201 || antwort.status === 200) {
              this.beitrittMeldung = 'Dein Beitritt ist gespeichert.';
              await this.initiativeLaden(true);
              return;
            }
            this.beitrittFehlerAus(antwort);
          } catch (e) {
            this.beitrittFehlerText = 'Der Beitritt konnte nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.beitrittFehlerCode = 'netz';
          } finally {
            this.beitrittLaeuft = false;
          }
        },

        async austrittSenden() {
          if (this.beitrittLaeuft || !this.initiative) {
            return;
          }
          this.beitrittLaeuft = true;
          this.beitrittMeldung = '';
          this.beitrittFehlerText = '';
          this.beitrittFehlerCode = '';
          try {
            var kontoAntwort = await fetch(Mys.API_BASIS + '/konto', { headers: { 'Accept': 'application/json' } });
            if (kontoAntwort.status === 401) {
              window.location.assign('/anmelden.html');
              return;
            }
            if (!kontoAntwort.ok) {
              var kontoFehler = await Mys.fehlerAus(kontoAntwort);
              this.beitrittFehlerText = kontoFehler.text;
              this.beitrittFehlerCode = kontoFehler.code;
              return;
            }
            var kontoDaten = await kontoAntwort.json();
            var kontoId = kontoDaten && kontoDaten.konto_id ? kontoDaten.konto_id : '';
            if (!kontoId) {
              this.beitrittFehlerText = 'Der Austritt konnte nicht gespeichert werden.';
              this.beitrittFehlerCode = 'netz';
              return;
            }
            var antwort = await fetch(
              Mys.API_BASIS + '/initiativen/' + encodeURIComponent(this.initiativeId)
                + '/mitglieder/' + encodeURIComponent(kontoId),
              { method: 'DELETE', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 204) {
              this.beitrittMeldung = 'Dein Austritt ist vollzogen.';
              await this.initiativeLaden(true);
              return;
            }
            this.beitrittFehlerAus(antwort);
          } catch (e) {
            this.beitrittFehlerText = 'Der Austritt konnte nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.beitrittFehlerCode = 'netz';
          } finally {
            this.beitrittLaeuft = false;
          }
        },

        async beitrittFehlerAus(antwort) {
          if (antwort.status === 401) {
            window.location.assign('/anmelden.html');
            return;
          }
          if (antwort.status === 403) {
            this.beitrittFehlerText = 'Zum Beitreten brauchst du ein Konto mit bestätigtem Ort.';
            this.beitrittFehlerCode = '403';
            return;
          }
          if (antwort.status === 404) {
            this.beitrittFehlerText = 'Diese Initiative gibt es nicht mehr.';
            this.beitrittFehlerCode = '404';
            return;
          }
          if (antwort.status === 409) {
            this.beitrittFehlerText = 'Der Beitritt konnte nicht gespeichert werden.';
            this.beitrittFehlerCode = '409';
            return;
          }
          var fehler = await Mys.fehlerAus(antwort);
          this.beitrittFehlerText = fehler.text;
          this.beitrittFehlerCode = fehler.code;
        }
      };
    });
  });
})();
