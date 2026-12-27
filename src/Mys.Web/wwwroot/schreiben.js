/* MeetYourStreet · A4 Aushang schreiben (U2, U3, E-MYS-36, E-MYS-60, E-MYS-61).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  document.addEventListener('alpine:init', function () {
    Alpine.data('schreiben', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        art: '',
        text: '',
        thema: '',
        laeuft: false,
        erfolg: false,
        erfolgId: '',
        ausfall: false,
        fehlerText: '',
        fehlerCode: '',
        schluessel: null,
        dunkel: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          await this.metaLaden();
          await this.kontoLaden();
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

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
        },

        vorlageSetzen(text) {
          this.text = text;
        },

        darfSchreiben() {
          return !!(this.konto
            && this.konto.zustand === 'aktiv'
            && this.konto.ortszugehoerigkeit_status === 'bestaetigt');
        },

        schluesselErzeugen() {
          if (window.crypto && typeof window.crypto.randomUUID === 'function') {
            return window.crypto.randomUUID();
          }
          var bytes = new Uint8Array(16);
          window.crypto.getRandomValues(bytes);
          bytes[6] = (bytes[6] & 0x0f) | 0x40;
          bytes[8] = (bytes[8] & 0x3f) | 0x80;
          var hex = [];
          for (var i = 0; i < 16; i++) {
            hex.push((bytes[i] + 0x100).toString(16).slice(1));
          }
          return hex[0] + hex[1] + hex[2] + hex[3] + '-'
            + hex[4] + hex[5] + '-'
            + hex[6] + hex[7] + '-'
            + hex[8] + hex[9] + '-'
            + hex[10] + hex[11] + hex[12] + hex[13] + hex[14] + hex[15];
        },

        async aushangSenden() {
          if (!this.darfSchreiben() || this.laeuft) {
            return;
          }
          var text = (this.text || '').trim();
          var thema = (this.thema || '').trim();
          if (!this.art) {
            this.erfolg = false;
            this.ausfall = false;
            this.fehlerText = 'Bitte wähle eine Art für deinen Aushang.';
            this.fehlerCode = '400';
            return;
          }
          if (text.length < 10 || text.length > 2000) {
            this.erfolg = false;
            this.ausfall = false;
            this.fehlerText = 'Dein Aushang muss zwischen 10 und 2.000 Zeichen lang sein.';
            this.fehlerCode = '400';
            return;
          }
          if (!this.schluessel) {
            this.schluessel = this.schluesselErzeugen();
          }
          this.laeuft = true;
          this.erfolg = false;
          this.ausfall = false;
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var koerper = {
              text: text,
              art: this.art,
              idempotenz_schluessel: this.schluessel
            };
            if (thema) {
              koerper.thema = thema;
            }
            var antwort = await fetch(Mys.API_BASIS + '/beitraege', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify(koerper)
            });
            if (antwort.status === 201 || antwort.status === 200) {
              var daten = await antwort.json();
              this.schluessel = null;
              this.text = '';
              this.thema = '';
              if (daten && daten.zustand === 'veroeffentlicht') {
                this.erfolgId = daten.beitrag_id || '';
                this.erfolg = true;
              } else {
                this.ausfall = true;
              }
              return;
            }
            if (antwort.status === 503) {
              this.schluessel = null;
              this.text = '';
              this.thema = '';
              this.ausfall = true;
              return;
            }
            this.schluessel = null;
            if (antwort.status === 401) {
              this.konto = null;
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerText = fehler.text;
            this.fehlerCode = fehler.code;
          } catch (e) {
            this.fehlerText = 'Der Aushang konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
          } finally {
            this.laeuft = false;
          }
        }
      };
    });
  });
})();
