/* MeetYourStreet · A8 Gespräche (U2, U3, M23, M27, E-MYS-27, E-MYS-65).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen.
   Kein Passwort und kein Token im lokalen Speicher. */
(function () {
  'use strict';

  var ANMELDEN_PFAD = './anmelden.html';

  document.addEventListener('alpine:init', function () {
    Alpine.data('gespraeche', function () {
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
        gespraeche: [],
        offenesGespraech: null,
        nachrichten: [],
        verlaufLaedt: false,
        nachrichtText: '',
        nachrichtSchluessel: null,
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
          this.gespraechAusAdresseOeffnen();
        },

        gespraechAusAdresseOeffnen() {
          var id = null;
          try {
            id = new URLSearchParams(window.location.search).get('gespraech');
          } catch (e) {
            id = null;
          }
          if (!id) {
            return;
          }
          for (var i = 0; i < this.gespraeche.length; i++) {
            if (this.gespraeche[i] && this.gespraeche[i].gespraechId === id) {
              this.gespraechOeffnen(this.gespraeche[i]);
              return;
            }
          }
        },

        echtzeitEinrichten() {
          var self = this;
          this.hinweisZuhörer = function (ereignis) {
            var bereich = ereignis && ereignis.detail ? ereignis.detail.bereich : '';
            if (bereich === 'inbox') {
              self.inboxNachladen();
            }
          };
          this.abgleichZuhörer = function () {
            self.abgleichLaden();
          };
          document.addEventListener('mys:hinweis', this.hinweisZuhörer);
          document.addEventListener('mys:abgleich', this.abgleichZuhörer);
        },

        async inboxNachladen() {
          if (!this.offenesGespraech) {
            return;
          }
          if (this.echtzeitLaeuft) {
            this.echtzeitAusstehend = true;
            return;
          }
          this.echtzeitLaeuft = true;
          try {
            await this.verlaufLaden();
          } finally {
            this.echtzeitLaeuft = false;
            if (this.echtzeitAusstehend) {
              this.echtzeitAusstehend = false;
              await this.inboxNachladen();
            }
          }
        },

        async abgleichLaden() {
          if (this.echtzeitLaeuft) {
            this.echtzeitAusstehend = true;
            return;
          }
          this.echtzeitLaeuft = true;
          try {
            await this.datenLaden();
            if (this.offenesGespraech) {
              await this.verlaufLaden();
            }
          } finally {
            this.echtzeitLaeuft = false;
            if (this.echtzeitAusstehend) {
              this.echtzeitAusstehend = false;
              await this.abgleichLaden();
            }
          }
        },

        verlaufZusammenfuehren(neue) {
          var ergebnis = [];
          var gesehen = {};
          for (var i = 0; i < neue.length; i++) {
            var n = neue[i];
            if (!n || !n.nachrichtId || gesehen[n.nachrichtId]) {
              continue;
            }
            gesehen[n.nachrichtId] = true;
            ergebnis.push(n);
          }
          this.nachrichten = ergebnis;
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
            var anfragenAntwort = await fetch(Mys.API_BASIS + '/kontaktanfragen', {
              headers: { 'Accept': 'application/json' }
            });
            if (anfragenAntwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (anfragenAntwort.status === 403) {
              this.nichtBestaetigt = true;
              this.zustand = 'leer';
              return;
            }
            if (!anfragenAntwort.ok) {
              var fehler = await Mys.fehlerAus(anfragenAntwort);
              this.fehlerText = fehler.text;
              this.fehlerCode = fehler.code;
              this.zustand = 'fehler';
              return;
            }
            var anfragenDaten = await anfragenAntwort.json();
            this.anfragen = Array.isArray(anfragenDaten) ? anfragenDaten : [];

            var gespraecheAntwort = await fetch(Mys.API_BASIS + '/gespraeche', {
              headers: { 'Accept': 'application/json' }
            });
            if (gespraecheAntwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (gespraecheAntwort.status === 403) {
              this.nichtBestaetigt = true;
              this.zustand = 'leer';
              return;
            }
            if (!gespraecheAntwort.ok) {
              var fehler2 = await Mys.fehlerAus(gespraecheAntwort);
              this.fehlerText = fehler2.text;
              this.fehlerCode = fehler2.code;
              this.zustand = 'fehler';
              return;
            }
            var gespraecheDaten = await gespraecheAntwort.json();
            this.gespraeche = Array.isArray(gespraecheDaten) ? gespraecheDaten : [];

            this.anfragenAufteilen();
            this.zustand = (this.anfragen.length === 0 && this.gespraeche.length === 0) ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Gespräche konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        anfragenAufteilen() {
          var eigeneId = this.konto ? this.konto.konto_id : null;
          this.eingehend = [];
          this.ausgehend = [];
          for (var i = 0; i < this.anfragen.length; i++) {
            var a = this.anfragen[i];
            if (a.anKontoId === eigeneId) {
              this.eingehend.push(a);
            } else if (a.vonKontoId === eigeneId) {
              this.ausgehend.push(a);
            }
          }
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
          await this.anfrageAktion(a, 'annehmen', 'Die Anfrage ist angenommen.');
        },

        async ablehnen(a) {
          await this.anfrageAktion(a, 'ablehnen', 'Die Anfrage ist abgelehnt.');
        },

        async zurueckziehen(a) {
          await this.anfrageAktion(a, 'zurueckziehen', 'Die Anfrage ist zurückgezogen.');
        },

        async anfrageAktion(a, weg, erfolgstext) {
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
              await this.datenLaden();
              this.erfolgSetzen(erfolgstext);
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

        async gespraechOeffnen(g) {
          if (!g || !g.gespraechId) {
            return;
          }
          this.offenesGespraech = g;
          this.nachrichtText = '';
          this.nachrichtSchluessel = null;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          await this.gelesenMarkieren(g.gespraechId);
          await this.gespraecheNeuLaden();
          await this.verlaufLaden();
        },

        async gelesenMarkieren(gespraechId) {
          try {
            await fetch(
              Mys.API_BASIS + '/gespraeche/' + encodeURIComponent(gespraechId) + '/gelesen',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
          } catch (e) {
            /* Lesen ist still; Fehler duerfen die Ansicht nicht stoeren. */
          }
        },

        async gespraecheNeuLaden() {
          try {
            var antwort = await fetch(Mys.API_BASIS + '/gespraeche', {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              return;
            }
            var daten = await antwort.json();
            this.gespraeche = Array.isArray(daten) ? daten : [];
          } catch (e) {
            /* Liste bleibt wie sie ist. */
          }
        },

        async verlaufLaden() {
          if (!this.offenesGespraech) {
            return;
          }
          this.verlaufLaedt = true;
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gespraeche/' + encodeURIComponent(this.offenesGespraech.gespraechId) + '/nachrichten',
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.aktionsFehlerSetzen(fehler.text, fehler.code);
              this.nachrichten = [];
              return;
            }
            var daten = await antwort.json();
            this.verlaufZusammenfuehren(Array.isArray(daten) ? daten : []);
          } catch (e) {
            this.aktionsFehlerSetzen('Der Verlauf konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
            this.nachrichten = [];
          } finally {
            this.verlaufLaedt = false;
          }
        },

        async gespraechBeenden() {
          if (this.laeuft || !this.offenesGespraech) {
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gespraeche/' + encodeURIComponent(this.offenesGespraech.gespraechId) + '/beenden',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 200) {
              this.offenesGespraech = null;
              this.nachrichten = [];
              await this.datenLaden();
              this.erfolgSetzen('Das Gespräch ist beendet.');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Das Gespräch konnte nicht beendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        async nachrichtLoeschen(n) {
          if (this.laeuft || !n || !n.nachrichtId) {
            return;
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/nachrichten/' + encodeURIComponent(n.nachrichtId),
              { method: 'DELETE', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 204) {
              await this.verlaufLaden();
              this.erfolgSetzen('Die Nachricht ist gelöscht.');
              return;
            }
            if (antwort.status === 401) {
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Die Nachricht konnte nicht gelöscht werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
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

        async nachrichtSenden() {
          if (this.laeuft || !this.offenesGespraech) {
            return;
          }
          var text = (this.nachrichtText || '').trim();
          if (text.length < 10 || text.length > 2000) {
            this.aktionsFehlerSetzen('Deine Nachricht muss zwischen 10 und 2.000 Zeichen lang sein.', 400);
            return;
          }
          if (!this.nachrichtSchluessel) {
            this.nachrichtSchluessel = this.schluesselErzeugen();
          }
          this.laeuft = true;
          this.meldung = '';
          this.aktionsFehlerLeeren();
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gespraeche/' + encodeURIComponent(this.offenesGespraech.gespraechId) + '/nachrichten',
              {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify({ text: text, idempotenz_schluessel: this.nachrichtSchluessel })
              });
            if (antwort.status === 201) {
              this.nachrichtSchluessel = null;
              this.nachrichtText = '';
              await this.verlaufLaden();
              await this.datenLaden();
              this.erfolgSetzen('Deine Nachricht ist gesendet.');
              return;
            }
            if (antwort.status === 401) {
              this.nachrichtSchluessel = null;
              window.location.assign(ANMELDEN_PFAD);
              return;
            }
            this.nachrichtSchluessel = null;
            var fehler = await Mys.fehlerAus(antwort);
            this.aktionsFehlerSetzen(fehler.text, fehler.code);
          } catch (e) {
            this.aktionsFehlerSetzen('Die Nachricht konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.', 'netz');
          } finally {
            this.laeuft = false;
          }
        },

        istEigene(n) {
          return !!(this.konto && n && n.absenderKontoId === this.konto.konto_id);
        },

        istGeloescht(n) {
          return !!(n && (n.zustand === 'geloescht' || n.geloeschtAm || n.text == null));
        },

        absenderName(n) {
          if (this.istEigene(n)) {
            return (this.konto && this.konto.anzeigename) || 'Du';
          }
          return (this.offenesGespraech && this.offenesGespraech.gegenueberAnzeigename) || 'Unbekannt';
        },

        empfaengerkreisText() {
          var name = this.offenesGespraech && this.offenesGespraech.gegenueberAnzeigename
            ? this.offenesGespraech.gegenueberAnzeigename
            : 'Unbekannt';
          return 'Nur für dich und ' + name;
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        }
      };
    });
  });
})();
