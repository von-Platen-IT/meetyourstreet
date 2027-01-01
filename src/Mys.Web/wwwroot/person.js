/* MeetYourStreet · A13 Persoenlicher Treffpunkt (MYS-13-04, E-MYS-182/183).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  function leseKontoId() {
    try {
      var parameter = new URLSearchParams(window.location.search);
      var q = parameter.get('konto_id');
      if (typeof q === 'string' && q.trim().length > 0) {
        return q.trim();
      }
    } catch (e) {
      /* kein Abfrageparameter */
    }
    var p = window.location.pathname;
    var i = p.lastIndexOf('/person/');
    if (i >= 0) {
      var rest = p.substring(i + '/person/'.length);
      if (rest.length > 0 && rest.indexOf('/') < 0) {
        try {
          return decodeURIComponent(rest);
        } catch (e) {
          return rest;
        }
      }
    }
    return '';
  }

  function gueltigeId(id) {
    return /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(id);
  }

  document.addEventListener('alpine:init', function () {
    Alpine.data('person', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        kontoId: '',
        kopf: null,
        beitraege: [],
        vor: null,
        hatMehr: false,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.kontoId = leseKontoId();
          if (!this.kontoId || !gueltigeId(this.kontoId)) {
            this.fehlerText = 'Diese Seite ist ungültig. Bitte öffne den persönlichen Treffpunkt über einen Namen in einem Beitrag.';
            this.fehlerCode = '400';
            this.zustand = 'fehler';
            return;
          }
          await this.metaLaden();
          await this.kontoLaden();
          await this.kopfLaden();
          await this.beitraegeLaden(true);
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
              this.konto = await antwort.json();
            } else {
              this.konto = null;
            }
          } catch (e) {
            this.konto = null;
          }
        },

        async kopfLaden() {
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/personen/' + encodeURIComponent(this.kontoId),
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 404) {
              this.kopf = null;
              this.fehlerText = 'Diese Person gibt es nicht oder sie ist nicht mehr sichtbar.';
              this.fehlerCode = 'nicht_gefunden';
              this.zustand = 'fehler';
              return;
            }
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.fehlerText = fehler.text;
              this.fehlerCode = fehler.code;
              this.zustand = 'fehler';
              return;
            }
            this.kopf = await antwort.json();
            document.title = this.kopfText();
          } catch (e) {
            this.kopf = null;
          }
        },

        async beitraegeLaden(neu) {
          if (!this.kontoId) {
            return;
          }
          if (neu) {
            this.beitraege = [];
            this.vor = null;
            this.hatMehr = false;
            this.zustand = 'laedt';
          }
          var parameter = new URLSearchParams();
          parameter.set('limit', '20');
          if (!neu && this.vor) {
            parameter.set('vor_veroeffentlicht_am', this.vor.veroeffentlicht_am);
            parameter.set('vor_beitrag_id', this.vor.beitrag_id);
          }
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/personen/' + encodeURIComponent(this.kontoId) + '/beitraege?' + parameter.toString(),
              { headers: { 'Accept': 'application/json' } });
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.fehlerText = fehler.text;
              this.fehlerCode = fehler.code;
              this.zustand = 'fehler';
              return;
            }
            var daten = await antwort.json();
            var neue = Array.isArray(daten.beitraege) ? daten.beitraege : [];
            this.beitraege = neu ? neue : this.beitraege.concat(neue);
            this.vor = daten.vor || null;
            this.hatMehr = daten.hatMehr === true;
            this.zustand = this.beitraege.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Beiträge konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          await this.kopfLaden();
          await this.beitraegeLaden(true);
        },

        async aeltereLaden() {
          if (!this.vor) {
            return;
          }
          await this.beitraegeLaden(false);
        },

        kopfText() {
          var name = this.kopf && this.kopf.anzeigename ? this.kopf.anzeigename : '';
          var ort = this.kopf && this.kopf.ort_name ? this.kopf.ort_name : '';
          if (name && ort) {
            return name + ' · ' + ort;
          }
          if (name) {
            return name;
          }
          return 'Persönlicher Treffpunkt';
        },

        ortLink() {
          var ort = this.kopf && this.kopf.ort_name ? this.kopf.ort_name : '';
          return Mys.PFADBASIS + 'ort.html?ort_name=' + encodeURIComponent(ort);
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        },

        beitragLink(id) {
          return Mys.PFADBASIS + 'beitrag.html?id=' + encodeURIComponent(id);
        },

        textAnfang(text) {
          return Mys.textAnfang(text);
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        },

        artAbzeichen(art) {
          return Mys.artAbzeichen(art);
        },

        ortZeile(beitrag) {
          return Mys.ortZeile(beitrag);
        },

        zeitZeile(zeitpunktAm) {
          return Mys.zeitZeile(zeitpunktAm);
        }
      };
    });
  });
})();
