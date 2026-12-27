/* MeetYourStreet · A10 Terminwahl (intern) (U2, U3, M36, E-MYS-88, E-MYS-89).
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

  function neueZeile() {
    return { beginn: '', ende: '', zeitzone: 'Europe/Berlin' };
  }

  document.addEventListener('alpine:init', function () {
    Alpine.data('terminwahl', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        initiativeId: '',
        initiative: null,
        wahl: null,
        vorschlaege: [],
        summen: [],
        eigeneStimmen: {},
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,
        vorschlagZeilen: [neueZeile(), neueZeile()],
        vorschlaegeLaeuft: false,
        vorschlaegeFehlerText: '',
        vorschlaegeFehlerCode: '',
        stimmeLaeuft: false,
        leitungLaeuft: false,
        wahlMeldung: '',
        wahlFehlerText: '',
        wahlFehlerCode: '',
        titel: '',
        beschreibung: '',
        vorschau: false,
        vorschauBestaetigtAm: '',
        freigabeLaeuft: false,
        freigabeMeldung: '',
        freigabeFehlerText: '',
        freigabeFehlerCode: '',
        echtzeitLaeuft: false,
        echtzeitAusstehend: false,
        echtzeitVollAusstehend: false,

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
            if (bereich === 'calendar' || bereich === 'poll') {
              self.echtzeitNachladen(false);
            }
          };
          this.abgleichZuhoerer = function () {
            self.echtzeitNachladen(true);
          };
          document.addEventListener('mys:hinweis', this.hinweisZuhoerer);
          document.addEventListener('mys:abgleich', this.abgleichZuhoerer);
        },

        async echtzeitNachladen(voll) {
          if (this.echtzeitLaeuft) {
            this.echtzeitAusstehend = true;
            if (voll) {
              this.echtzeitVollAusstehend = true;
            }
            return;
          }
          this.echtzeitLaeuft = true;
          try {
            if (voll) {
              await this.initiativeLaden(true);
            } else if (this.initiative && this.initiative.terminwahl_id) {
              await this.wahlLaden();
            } else {
              await this.initiativeLaden(true);
            }
          } finally {
            this.echtzeitLaeuft = false;
            if (this.echtzeitAusstehend) {
              var naechsteVoll = this.echtzeitVollAusstehend === true;
              this.echtzeitAusstehend = false;
              this.echtzeitVollAusstehend = false;
              await this.echtzeitNachladen(naechsteVoll);
            }
          }
        },

        anzeigeLeeren() {
          this.initiative = null;
          this.wahl = null;
          this.vorschlaege = [];
          this.summen = [];
          this.eigeneStimmen = {};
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
            if (this.initiative.mitglied !== true && this.initiative.leitung !== true) {
              this.fehlerCode = '403';
              this.zustand = 'kein_mitglied';
              return;
            }
            if (this.initiative.terminwahl_id) {
              await this.wahlLaden();
              return;
            }
            this.wahl = null;
            this.vorschlaege = [];
            this.summen = [];
            this.zustand = 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Terminwahl konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        async wahlLaden() {
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/terminwahl/' + encodeURIComponent(this.initiative.terminwahl_id),
              { headers: { 'Accept': 'application/json' } });
            if (antwort.status === 401) {
              this.anzeigeLeeren();
              window.location.assign('./anmelden.html');
              return;
            }
            if (antwort.status === 403) {
              this.anzeigeLeeren();
              this.fehlerCode = '403';
              this.zustand = 'kein_mitglied';
              return;
            }
            if (antwort.status === 404) {
              this.fehlerText = 'Diese Terminwahl gibt es nicht mehr.';
              this.fehlerCode = '404';
              this.zustand = 'unbekannt';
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
            this.wahl = daten || null;
            this.vorschlaege = daten && Array.isArray(daten.vorschlaege) ? daten.vorschlaege : [];
            this.summen = daten && Array.isArray(daten.summen) ? daten.summen : [];
            this.zustand = 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Terminwahl konnte nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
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

        titelText() {
          return this.initiative && this.initiative.titel ? this.initiative.titel : '';
        },

        initiativeAdresse() {
          return './initiative.html?id=' + encodeURIComponent(this.initiativeId);
        },

        zustandSatz() {
          if (!this.wahl) {
            return 'Noch keine Terminwahl.';
          }
          if (this.wahl.zustand === 'offen') {
            return 'Die Abstimmung läuft.';
          }
          if (this.wahl.zustand === 'bestaetigt') {
            return 'Ein Vorschlag ist bestätigt.';
          }
          if (this.wahl.zustand === 'verworfen') {
            return 'Die Terminwahl wurde verworfen.';
          }
          return '';
        },

        zeitraumText(vorschlag) {
          if (!vorschlag) {
            return '';
          }
          return Mys.zeitText(vorschlag.beginn_am) + ' – ' + Mys.zeitText(vorschlag.ende_am);
        },

        summeFuer(vorschlagId) {
          for (var i = 0; i < this.summen.length; i++) {
            if (this.summen[i].vorschlag_id === vorschlagId) {
              return this.summen[i];
            }
          }
          return null;
        },

        summenText(vorschlagId) {
          var summe = this.summeFuer(vorschlagId);
          if (!summe) {
            return '';
          }
          return 'Ja: ' + summe.ja + ' · Nein: ' + summe.nein;
        },

        eigeneStimme(vorschlagId) {
          return this.eigeneStimmen[vorschlagId] || '';
        },

        zeileHinzufuegen() {
          this.vorschlagZeilen.push(neueZeile());
        },

        zeileEntfernen(index) {
          if (this.vorschlagZeilen.length > 2) {
            this.vorschlagZeilen.splice(index, 1);
          }
        },

        async vorschlaegeAnlegen() {
          if (this.vorschlaegeLaeuft) {
            return;
          }
          this.vorschlaegeLaeuft = true;
          this.vorschlaegeFehlerText = '';
          this.vorschlaegeFehlerCode = '';
          try {
            var liste = [];
            for (var i = 0; i < this.vorschlagZeilen.length; i++) {
              var zeile = this.vorschlagZeilen[i];
              liste.push({
                beginn_am: zeile.beginn ? new Date(zeile.beginn).toISOString() : null,
                ende_am: zeile.ende ? new Date(zeile.ende).toISOString() : null,
                zeitzone: zeile.zeitzone || 'Europe/Berlin'
              });
            }
            var antwort = await fetch(
              Mys.API_BASIS + '/initiativen/' + encodeURIComponent(this.initiativeId) + '/terminwahl/vorschlaege',
              {
                method: 'POST',
                headers: { 'Accept': 'application/json', 'Content-Type': 'application/json' },
                body: JSON.stringify({ vorschlaege: liste })
              });
            if (antwort.status === 200) {
              await this.initiativeLaden(true);
              return;
            }
            await this.fehlerAus(antwort, 'vorschlaege');
          } catch (e) {
            this.vorschlaegeFehlerText = 'Die Vorschläge konnten nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.vorschlaegeFehlerCode = 'netz';
          } finally {
            this.vorschlaegeLaeuft = false;
          }
        },

        async stimmeSenden(vorschlagId, stimme) {
          if (this.stimmeLaeuft || !this.wahl) {
            return;
          }
          this.stimmeLaeuft = true;
          this.wahlMeldung = '';
          this.wahlFehlerText = '';
          this.wahlFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/terminwahl/' + encodeURIComponent(this.wahl.terminwahl_id)
                + '/stimmen/' + encodeURIComponent(vorschlagId),
              {
                method: 'PUT',
                headers: { 'Accept': 'application/json', 'Content-Type': 'application/json' },
                body: JSON.stringify({ stimme: stimme })
              });
            if (antwort.status === 200) {
              this.eigeneStimmen[vorschlagId] = stimme;
              await this.wahlLaden();
              return;
            }
            await this.fehlerAus(antwort, 'stimme');
          } catch (e) {
            this.wahlFehlerText = 'Die Stimme konnte nicht gespeichert werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.wahlFehlerCode = 'netz';
          } finally {
            this.stimmeLaeuft = false;
          }
        },

        async bestaetigenSenden(vorschlagId) {
          if (this.leitungLaeuft || !this.wahl) {
            return;
          }
          this.leitungLaeuft = true;
          this.wahlMeldung = '';
          this.wahlFehlerText = '';
          this.wahlFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/terminwahl/' + encodeURIComponent(this.wahl.terminwahl_id) + '/bestaetigen',
              {
                method: 'POST',
                headers: { 'Accept': 'application/json', 'Content-Type': 'application/json' },
                body: JSON.stringify({ gewaehlter_vorschlag_id: vorschlagId })
              });
            if (antwort.status === 200) {
              this.wahlMeldung = 'Der Vorschlag ist bestätigt.';
              await this.wahlLaden();
              return;
            }
            await this.fehlerAus(antwort, 'bestaetigen');
          } catch (e) {
            this.wahlFehlerText = 'Der Vorschlag konnte nicht bestätigt werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.wahlFehlerCode = 'netz';
          } finally {
            this.leitungLaeuft = false;
          }
        },

        async verwerfenSenden() {
          if (this.leitungLaeuft || !this.wahl) {
            return;
          }
          this.leitungLaeuft = true;
          this.wahlMeldung = '';
          this.wahlFehlerText = '';
          this.wahlFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/terminwahl/' + encodeURIComponent(this.wahl.terminwahl_id) + '/verwerfen',
              { method: 'POST', headers: { 'Accept': 'application/json' } });
            if (antwort.status === 200) {
              this.wahlMeldung = 'Die Terminwahl ist verworfen.';
              await this.initiativeLaden(true);
              return;
            }
            await this.fehlerAus(antwort, 'verwerfen');
          } catch (e) {
            this.wahlFehlerText = 'Die Terminwahl konnte nicht verworfen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.wahlFehlerCode = 'netz';
          } finally {
            this.leitungLaeuft = false;
          }
        },

        gewaehlterVorschlag() {
          if (!this.wahl || !this.wahl.gewaehlter_vorschlag_id) {
            return null;
          }
          for (var i = 0; i < this.vorschlaege.length; i++) {
            if (this.vorschlaege[i].vorschlag_id === this.wahl.gewaehlter_vorschlag_id) {
              return this.vorschlaege[i];
            }
          }
          return null;
        },

        gewaehlterZeitraumText() {
          return this.zeitraumText(this.gewaehlterVorschlag());
        },

        vorschauAnzeigen() {
          this.freigabeMeldung = '';
          this.freigabeFehlerText = '';
          this.freigabeFehlerCode = '';
          this.vorschauBestaetigtAm = new Date().toISOString();
          this.vorschau = true;
        },

        async freigebenSenden() {
          if (this.freigabeLaeuft || !this.wahl) {
            return;
          }
          this.freigabeLaeuft = true;
          this.freigabeMeldung = '';
          this.freigabeFehlerText = '';
          this.freigabeFehlerCode = '';
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/terminwahl/' + encodeURIComponent(this.wahl.terminwahl_id) + '/freigeben',
              {
                method: 'POST',
                headers: { 'Accept': 'application/json', 'Content-Type': 'application/json' },
                body: JSON.stringify({
                  vorschau_bestaetigt_am: this.vorschauBestaetigtAm,
                  titel: this.titel,
                  beschreibung: this.beschreibung
                })
              });
            if (antwort.status === 201 || antwort.status === 200) {
              this.freigabeMeldung = 'Der Termin ist veröffentlicht.';
              this.vorschau = false;
              await this.wahlLaden();
              return;
            }
            await this.fehlerAus(antwort, 'freigeben');
          } catch (e) {
            this.freigabeFehlerText = 'Der Termin konnte nicht veröffentlicht werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.freigabeFehlerCode = 'netz';
          } finally {
            this.freigabeLaeuft = false;
          }
        },

        async fehlerAus(antwort, aktion) {
          if (antwort.status === 401) {
            window.location.assign('./anmelden.html');
            return;
          }
          var text = '';
          var code = String(antwort.status);
          if (antwort.status === 403) {
            if (aktion === 'vorschlaege' || aktion === 'bestaetigen' || aktion === 'verwerfen' || aktion === 'freigeben') {
              text = 'Nur die Leitung kann das.';
            } else {
              text = 'Nur Mitglieder der Initiative können an der Terminwahl teilnehmen.';
            }
          } else if (antwort.status === 404) {
            text = 'Diese Terminwahl gibt es nicht mehr.';
          } else if (antwort.status === 409) {
            text = 'Das ist im aktuellen Zustand nicht möglich.';
          } else {
            var fehler = await Mys.fehlerAus(antwort);
            text = fehler.text;
            code = String(fehler.code);
          }
          if (aktion === 'vorschlaege') {
            this.vorschlaegeFehlerText = text;
            this.vorschlaegeFehlerCode = code;
          } else if (aktion === 'freigeben') {
            this.freigabeFehlerText = text;
            this.freigabeFehlerCode = code;
          } else {
            this.wahlFehlerText = text;
            this.wahlFehlerCode = code;
          }
        }
      };
    });
  });
})();
