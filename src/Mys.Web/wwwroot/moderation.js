/* MeetYourStreet · A9 Moderation (U2, U3, M25–M27, E-MYS-67).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen.
   Kein Passwort und kein Token im lokalen Speicher. */
(function () {
  'use strict';

  var ANMELDEN_PFAD = './anmelden.html';
  var KEIN_RECHT_SATZ = 'Der Meldeeingang ist nur für die Moderation sichtbar.';

  document.addEventListener('alpine:init', function () {
    Alpine.data('moderation', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,
        meldungen: [],

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          await this.metaLaden();
          await this.kontoLaden();
          await this.meldungenLaden();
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

        async meldungenLaden() {
          this.zustand = 'laedt';
          this.fehlerText = '';
          this.fehlerCode = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/meldungen', { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (antwort.status === 403) {
              this.fehlerText = KEIN_RECHT_SATZ;
              this.fehlerCode = '403';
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
            var liste = Array.isArray(daten) ? daten : [];
            this.meldungen = liste.map(function (m) {
              return {
                meldungId: m.meldungId,
                melderKontoId: m.melderKontoId,
                zielArt: m.zielArt,
                zielId: m.zielId,
                grund: m.grund,
                zustand: m.zustand,
                erstelltAm: m.erstelltAm,
                bearbeitetAm: m.bearbeitetAm,
                entscheidung: m.entscheidung,
                entschiedenVonKontoId: m.entschiedenVonKontoId,
                entschiedenAm: m.entschiedenAm,
                entscheidungWahl: 'keine_massnahme',
                begruendung: '',
                laeuft: false,
                fehlerText: '',
                fehlerCode: ''
              };
            });
            this.zustand = this.meldungen.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Meldungen konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        async entscheiden(m) {
          if (!m || m.laeuft) {
            return;
          }
          var begruendung = (m.begruendung || '').trim();
          if (!begruendung) {
            m.fehlerText = 'Bitte gib eine Begründung ein.';
            m.fehlerCode = '400';
            return;
          }
          m.laeuft = true;
          m.fehlerText = '';
          m.fehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/meldungen/' + encodeURIComponent(m.meldungId) + '/entscheidung',
              {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify({ entscheidung: m.entscheidungWahl, begruendung: begruendung })
              });
            if (antwort.status === 200) {
              this.meldungen = this.meldungen.filter(function (x) { return x.meldungId !== m.meldungId; });
              if (this.meldungen.length === 0) {
                this.zustand = 'leer';
              }
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (antwort.status === 403) {
              m.fehlerText = KEIN_RECHT_SATZ;
              m.fehlerCode = '403';
              return;
            }
            if (antwort.status === 400) {
              m.fehlerText = 'Entscheidung und Begründung sind nötig.';
              m.fehlerCode = '400';
              return;
            }
            if (antwort.status === 409) {
              m.fehlerText = 'Die Meldung ist bereits entschieden.';
              m.fehlerCode = '409';
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            m.fehlerText = fehler.text;
            m.fehlerCode = fehler.code;
          } catch (e) {
            m.fehlerText = 'Die Entscheidung konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            m.fehlerCode = 'netz';
          } finally {
            m.laeuft = false;
          }
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          await this.meldungenLaden();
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
