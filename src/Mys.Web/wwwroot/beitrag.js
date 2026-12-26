/* MeetYourStreet · A3 Beitrag (U2, U3, E-MYS-55, E-MYS-59).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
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
    Alpine.data('beitrag', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        beitragId: '',
        beitrag: null,
        antworten: [],
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,
        adresse: '',
        adresseZeigen: false,
        kopiert: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.beitragId = leseId();
          await this.metaLaden();
          await this.kontoLaden();
          if (!this.beitragId || !gueltigeId(this.beitragId)) {
            this.unbekannt();
            return;
          }
          await this.verlaufLaden();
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

        async verlaufLaden() {
          this.zustand = 'laedt';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/beitraege/' + encodeURIComponent(this.beitragId),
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
            this.beitrag = daten.beitrag || null;
            this.antworten = Array.isArray(daten.antworten) ? daten.antworten : [];
            if (!this.beitrag) {
              this.unbekannt();
              return;
            }
            this.zustand = 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Der Beitrag konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        unbekannt() {
          this.fehlerText = 'Diesen Beitrag gibt es nicht oder er ist nicht mehr sichtbar.';
          this.fehlerCode = 'nicht_gefunden';
          this.zustand = 'unbekannt';
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          if (!this.beitragId || !gueltigeId(this.beitragId)) {
            this.unbekannt();
            return;
          }
          await this.verlaufLaden();
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        },

        istFremderOrt() {
          return !!(this.beitrag && this.beitrag.ort_id && this.ort && this.beitrag.ort_id !== this.ort.ort_id);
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
            /* Kopieren nicht erlaubt */
          }
          this.adresseZeigen = true;
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        }
      };
    });
  });
})();
