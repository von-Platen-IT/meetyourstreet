/* MeetYourStreet · A11 Veranstaltungen (U2, U3, M17, M35, E-MYS-45, E-MYS-66).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen.
   Kein Passwort und kein Token im lokalen Speicher. */
(function () {
  'use strict';

  var ANMELDEN_PFAD = './anmelden.html';
  var ZEITZONE = 'Europe/Berlin';

  function zweiZiffern(n) {
    return n < 10 ? '0' + n : String(n);
  }

  function datumIso(d) {
    return d.getFullYear() + '-' + zweiZiffern(d.getMonth() + 1) + '-' + zweiZiffern(d.getDate());
  }

  document.addEventListener('alpine:init', function () {
    Alpine.data('termine', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,
        zeitwahl: 'heute',
        vonDatum: '',
        bisDatum: '',
        nurKostenlos: false,
        termine: [],
        warnungen: [],
        echtzeitLaeuft: false,
        echtzeitAusstehend: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.echtzeitEinrichten();
          await this.metaLaden();
          await this.kontoLaden();
          await this.datenLaden();
        },

        echtzeitEinrichten() {
          var self = this;
          this.hinweisZuhoerer = function (ereignis) {
            var bereich = ereignis && ereignis.detail ? ereignis.detail.bereich : '';
            if (bereich === 'calendar') {
              self.echtzeitNachladen();
            }
          };
          this.abgleichZuhoerer = function () {
            self.echtzeitNachladen();
          };
          document.addEventListener('mys:hinweis', this.hinweisZuhoerer);
          document.addEventListener('mys:abgleich', this.abgleichZuhoerer);
        },

        async echtzeitNachladen() {
          if (this.echtzeitLaeuft) {
            this.echtzeitAusstehend = true;
            return;
          }
          this.echtzeitLaeuft = true;
          try {
            await this.datenLaden(true);
          } finally {
            this.echtzeitLaeuft = false;
            if (this.echtzeitAusstehend) {
              this.echtzeitAusstehend = false;
              await this.echtzeitNachladen();
            }
          }
        },

        anzeigeLeeren() {
          this.termine = [];
          this.warnungen = [];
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
              this.anzeigeLeeren();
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

        zeitraumBerechnen() {
          var jetzt = new Date();
          if (this.zeitwahl === 'heute') {
            var heute = datumIso(jetzt);
            return { von: heute, bis: heute };
          }
          if (this.zeitwahl === 'wochenende') {
            var tag = jetzt.getDay();
            var samstag = new Date(jetzt.getFullYear(), jetzt.getMonth(), jetzt.getDate());
            if (tag === 0) {
              samstag.setDate(samstag.getDate() - 1);
            } else if (tag !== 6) {
              samstag.setDate(samstag.getDate() + (6 - tag));
            }
            var sonntag = new Date(samstag.getFullYear(), samstag.getMonth(), samstag.getDate());
            sonntag.setDate(sonntag.getDate() + 1);
            return { von: datumIso(samstag), bis: datumIso(sonntag) };
          }
          if (this.zeitwahl === 'zeitraum') {
            return { von: this.vonDatum || null, bis: this.bisDatum || null };
          }
          return { von: null, bis: null };
        },

        async datenLaden(ohneLaedt) {
          if (!this.ort) {
            this.zustand = 'leer';
            return;
          }
          if (!ohneLaedt) {
            this.zustand = 'laedt';
          }
          this.fehlerText = '';
          this.fehlerCode = '';
          var zeitraum = this.zeitraumBerechnen();
          var parameter = new URLSearchParams();
          parameter.set('ort_id', this.ort.ort_id);
          if (zeitraum.von) {
            parameter.set('von', zeitraum.von);
          }
          if (zeitraum.bis) {
            parameter.set('bis', zeitraum.bis);
          }
          parameter.set('zeitzone', ZEITZONE);

          try {
            var antwort = await fetch(Mys.API_BASIS + '/termine?' + parameter.toString(), {
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 401) {
              this.anzeigeLeeren();
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (antwort.status === 403) {
              this.anzeigeLeeren();
            }
            if (antwort.status === 400) {
              this.fehlerText = 'Der gewählte Zeitraum ist nicht gültig.';
              this.fehlerCode = '400';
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
            var daten = await antwort.json();
            this.termine = Array.isArray(daten.termine) ? daten.termine : [];

            if (this.zeitwahl === 'heute') {
              await this.warnungenLaden();
            } else {
              this.warnungen = [];
            }

            var hatInhalt = this.termine.length > 0
              || (this.zeitwahl === 'heute' && this.warnungen.length > 0);
            this.zustand = hatInhalt ? 'gefuellt' : 'leer';
          } catch (e) {
            this.fehlerText = 'Die Termine konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        async warnungenLaden() {
          if (!this.ort) {
            this.warnungen = [];
            return;
          }
          var jetzt = new Date();
          var parameter = new URLSearchParams();
          parameter.set('ort_id', this.ort.ort_id);
          parameter.set('art', 'Warnung');
          parameter.set('von', Mys.alsIso(Mys.tagBeginn(jetzt)));
          parameter.set('bis', Mys.alsIso(Mys.tagEnde(jetzt)));
          try {
            var antwort = await fetch(Mys.API_BASIS + '/beitraege?' + parameter.toString(), {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              this.warnungen = [];
              return;
            }
            var daten = await antwort.json();
            this.warnungen = Array.isArray(daten.beitraege) ? daten.beitraege : [];
          } catch (e) {
            this.warnungen = [];
          }
        },

        async zeitwahlSetzen(wahl) {
          this.zeitwahl = wahl;
          await this.datenLaden();
        },

        async erneutVersuchen() {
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

        istAbgesagt(t) {
          return !!(t && (t.zustand === 'abgesagt' || t.absage_grund));
        },

        ortName() {
          return this.ort ? this.ort.name : '';
        },

        leerText() {
          if (!this.ort) {
            return 'Bitte wähle zuerst einen Ort.';
          }
          if (this.zeitwahl === 'heute') {
            return 'Heute ist nichts eingetragen.';
          }
          return 'In diesem Zeitraum ist nichts eingetragen.';
        },

        textAnfang(text) {
          return Mys.textAnfang(text);
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        },

        zeitraumText(t) {
          if (t && t.ganztaegig === true) {
            return 'Ganztägig';
          }
          return 'bis ' + Mys.zeitText(t ? t.ende_am : '');
        }
      };
    });
  });
})();
