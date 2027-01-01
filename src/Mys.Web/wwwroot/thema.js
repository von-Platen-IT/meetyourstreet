/* MeetYourStreet · A15 Thementreffpunkt (MYS-13-03, E-MYS-184).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  function leseTag() {
    try {
      var parameter = new URLSearchParams(window.location.search);
      var q = parameter.get('tag');
      if (typeof q === 'string' && q.trim().length > 0) {
        return q.trim();
      }
    } catch (e) {
      /* kein Abfrageparameter */
    }
    var p = window.location.pathname;
    var i = p.lastIndexOf('/thema/');
    if (i >= 0) {
      var rest = p.substring(i + '/thema/'.length);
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

  document.addEventListener('alpine:init', function () {
    Alpine.data('thema', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        tag: '',
        nurOrt: false,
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
          this.ort = Mys.leseOrt();
          this.nurOrt = !!this.ort;
          var roh = leseTag();
          var normiert = Mys.normiereTag(roh);
          if (!normiert) {
            this.tag = '';
            this.fehlerText = 'Dieses Thema ist ungültig. Bitte öffne ein Thema über einen Hashtag im Text.';
            this.fehlerCode = '400';
            this.zustand = 'fehler';
            return;
          }
          this.tag = normiert;
          document.title = 'Thema #' + normiert;
          await this.metaLaden();
          await this.kontoLaden();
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
              var daten = await antwort.json();
              this.konto = daten;
              if (daten.ort_id && daten.ort) {
                this.ort = { ort_id: daten.ort_id, name: daten.ort };
                Mys.speichereOrt(this.ort);
                this.nurOrt = true;
              }
            } else {
              this.konto = null;
            }
          } catch (e) {
            this.konto = null;
          }
        },

        async beitraegeLaden(neu) {
          if (!this.tag) {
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
          if (this.nurOrt && this.ort) {
            parameter.set('ort_id', this.ort.ort_id);
          } else {
            parameter.set('ueberall', 'true');
          }
          if (!neu && this.vor) {
            parameter.set('vor_veroeffentlicht_am', this.vor.veroeffentlicht_am);
            parameter.set('vor_beitrag_id', this.vor.beitrag_id);
          }
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/themen/' + encodeURIComponent(this.tag) + '?' + parameter.toString(),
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
          await this.beitraegeLaden(true);
        },

        async aeltereLaden() {
          if (!this.vor) {
            return;
          }
          await this.beitraegeLaden(false);
        },

        async nurOrtWaehlen() {
          if (!this.ort) {
            return;
          }
          this.nurOrt = true;
          await this.beitraegeLaden(true);
        },

        async ueberallWaehlen() {
          this.nurOrt = false;
          await this.beitraegeLaden(true);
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
