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
        ergebnisText: '',
        ergebnisVorschau: false,
        ergebnisVorschauText: '',
        ergebnisVorschauBestaetigtAm: '',
        ergebnisSchluessel: '',
        ergebnisLaeuft: false,
        ergebnisMeldung: '',
        ergebnisFehlerText: '',
        ergebnisFehlerCode: '',
        leitungLaeuft: false,
        leitungMeldung: '',
        leitungFehlerText: '',
        leitungFehlerCode: '',
        echtzeitLaeuft: false,
        echtzeitAusstehend: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.initiativeId = leseId();
          this.echtzeitEinrichten();
          await this.metaLaden();
          await this.kontoLaden();
          if (!this.initiativeId || !gueltigeId(this.initiativeId)) {
            this.unbekannt();
            return;
          }
          await this.initiativeLaden();
        },

        echtzeitEinrichten() {
          var self = this;
          this.hinweisZuhoerer = function (ereignis) {
            var bereich = ereignis && ereignis.detail ? ereignis.detail.bereich : '';
            if (bereich === 'board') {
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
            await this.initiativeLaden(true);
          } finally {
            this.echtzeitLaeuft = false;
            if (this.echtzeitAusstehend) {
              this.echtzeitAusstehend = false;
              await this.echtzeitNachladen();
            }
          }
        },

        anzeigeLeeren() {
          this.initiative = null;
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
            if (antwort.status === 401) {
              this.anzeigeLeeren();
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.anzeigeLeeren();
            }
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
          return './beitrag.html?id=' + encodeURIComponent(id);
        },

        ergebnisAdresse() {
          var id = this.initiative && this.initiative.ergebnis_beitrag_id
            ? this.initiative.ergebnis_beitrag_id
            : '';
          return './beitrag.html?id=' + encodeURIComponent(id);
        },

        terminwahlAdresse() {
          return './terminwahl.html?id=' + encodeURIComponent(this.initiativeId);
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
              window.location.assign('./anmelden.html');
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
            window.location.assign('./anmelden.html');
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

        vorschauAnzeigen() {
          var text = (this.ergebnisText || '').trim();
          this.ergebnisMeldung = '';
          this.ergebnisFehlerText = '';
          this.ergebnisFehlerCode = '';
          if (text.length < 10 || text.length > 2000) {
            this.ergebnisVorschau = false;
            this.ergebnisFehlerText = 'Der Ergebnistext muss zwischen 10 und 2.000 Zeichen lang sein.';
            this.ergebnisFehlerCode = '400';
            return;
          }
          this.ergebnisVorschauText = text;
          this.ergebnisVorschauBestaetigtAm = new Date().toISOString();
          if (!this.ergebnisSchluessel) {
            this.ergebnisSchluessel = this.schluesselErzeugen();
          }
          this.ergebnisVorschau = true;
        },

        async ergebnisVeroeffentlichen() {
          if (this.ergebnisLaeuft || !this.initiative) {
            return;
          }
          this.ergebnisLaeuft = true;
          this.ergebnisMeldung = '';
          this.ergebnisFehlerText = '';
          this.ergebnisFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/initiativen/' + encodeURIComponent(this.initiativeId) + '/ergebnis',
              {
                method: 'POST',
                headers: { 'Accept': 'application/json', 'Content-Type': 'application/json' },
                body: JSON.stringify({
                  text: this.ergebnisVorschauText,
                  vorschau_bestaetigt_am: this.ergebnisVorschauBestaetigtAm,
                  idempotenz_schluessel: this.ergebnisSchluessel
                })
              });
            if (antwort.status === 201 || antwort.status === 200) {
              this.ergebnisMeldung = 'Das Ergebnis ist veröffentlicht.';
              this.ergebnisVorschau = false;
              this.ergebnisText = '';
              this.ergebnisVorschauText = '';
              this.ergebnisVorschauBestaetigtAm = '';
              this.ergebnisSchluessel = '';
              await this.initiativeLaden(true);
              return;
            }
            await this.leitungFehlerAus(antwort, 'ergebnis');
          } catch (e) {
            this.ergebnisFehlerText = 'Das Ergebnis konnte nicht veröffentlicht werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.ergebnisFehlerCode = 'netz';
          } finally {
            this.ergebnisLaeuft = false;
          }
        },

        async abschliessenSenden() {
          if (this.leitungLaeuft || !this.initiative) {
            return;
          }
          this.leitungLaeuft = true;
          this.leitungMeldung = '';
          this.leitungFehlerText = '';
          this.leitungFehlerCode = '';
          try {
            var anfrage = { method: 'POST', headers: { 'Accept': 'application/json' } };
            if (this.initiative.ergebnis_beitrag_id) {
              anfrage.headers['Content-Type'] = 'application/json';
              anfrage.body = JSON.stringify({ ergebnis_beitrag_id: this.initiative.ergebnis_beitrag_id });
            }
            var antwort = await fetch(
              Mys.API_BASIS + '/initiativen/' + encodeURIComponent(this.initiativeId) + '/abschliessen',
              anfrage);
            if (antwort.status === 200) {
              this.leitungMeldung = 'Die Initiative ist abgeschlossen.';
              await this.initiativeLaden(true);
              return;
            }
            await this.leitungFehlerAus(antwort, 'abschliessen');
          } catch (e) {
            this.leitungFehlerText = 'Die Initiative konnte nicht abgeschlossen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.leitungFehlerCode = 'netz';
          } finally {
            this.leitungLaeuft = false;
          }
        },

        async weiterfuehrenSenden() {
          if (this.leitungLaeuft || !this.initiative) {
            return;
          }
          this.leitungLaeuft = true;
          this.leitungMeldung = '';
          this.leitungFehlerText = '';
          this.leitungFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/initiativen/' + encodeURIComponent(this.initiativeId) + '/weiterfuehren',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 200) {
              this.leitungMeldung = 'Die Initiative läuft wieder.';
              await this.initiativeLaden(true);
              return;
            }
            await this.leitungFehlerAus(antwort, 'weiterfuehren');
          } catch (e) {
            this.leitungFehlerText = 'Die Initiative konnte nicht weitergeführt werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.leitungFehlerCode = 'netz';
          } finally {
            this.leitungLaeuft = false;
          }
        },

        async leitungFehlerAus(antwort, aktion) {
          if (antwort.status === 401) {
            window.location.assign('./anmelden.html');
            return;
          }
          if (antwort.status === 403) {
            if (aktion === 'ergebnis') {
              this.ergebnisFehlerText = 'Nur die Leitung kann das Ergebnis veröffentlichen.';
              this.ergebnisFehlerCode = '403';
            } else if (aktion === 'abschliessen') {
              this.leitungFehlerText = 'Nur die Leitung kann die Initiative abschließen.';
              this.leitungFehlerCode = '403';
            } else {
              this.leitungFehlerText = 'Nur die Leitung kann die Initiative weiterführen.';
              this.leitungFehlerCode = '403';
            }
            return;
          }
          if (antwort.status === 404) {
            if (aktion === 'ergebnis') {
              this.ergebnisFehlerText = 'Diese Initiative gibt es nicht mehr.';
              this.ergebnisFehlerCode = '404';
            } else {
              this.leitungFehlerText = 'Diese Initiative gibt es nicht mehr.';
              this.leitungFehlerCode = '404';
            }
            return;
          }
          if (antwort.status === 409) {
            if (aktion === 'ergebnis') {
              this.ergebnisFehlerText = 'Das ist im aktuellen Zustand nicht möglich.';
              this.ergebnisFehlerCode = '409';
            } else {
              this.leitungFehlerText = 'Das ist im aktuellen Zustand nicht möglich.';
              this.leitungFehlerCode = '409';
            }
            return;
          }
          var fehler = await Mys.fehlerAus(antwort);
          if (aktion === 'ergebnis') {
            this.ergebnisFehlerText = fehler.text;
            this.ergebnisFehlerCode = fehler.code;
          } else {
            this.leitungFehlerText = fehler.text;
            this.leitungFehlerCode = fehler.code;
          }
        }
      };
    });
  });
})();
