/* MeetYourStreet · A4 Beitrag schreiben (U2, U3, E-MYS-36, E-MYS-60, E-MYS-61, E-MYS-139, E-MYS-144).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  document.addEventListener('alpine:init', function () {
    Alpine.data('schreiben', function () {
      return Object.assign({
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        gruppeId: '',
        gruppeName: '',
        art: 'nicht_bestimmt',
        bereich: '',
        zurueckAdresse: './',
        text: '',
        zeit: '',
        terminBeginn: '',
        terminEnde: '',
        terminGanztaegig: false,
        laeuft: false,
        erfolg: false,
        erfolgId: '',
        ausfall: false,
        fehlerText: '',
        fehlerCode: '',
        schluessel: null,
        dunkel: false,
        voreinstellungen: {
          art: 'nicht_bestimmt',
          ortId: null,
          ortName: '',
          empfaengerkreis: 'nachbarschaft',
          zeitVon: null,
          zeitBis: null
        },
        voreinstellungenAktiv: false,
        editorOffen: '',
        vorlaeufig: null,
        bestaetigung: null,
        chipFehler: '',
        leihangebotArt: 'faehigkeit',
        leihangebotGegenstand: '',
        leihangebotHinweis: '',
        nurOrt: false,
        nurOrtStart: false,

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.gruppeId = this.gruppeLesen();
          this.bereich = this.bereichLesen();
          this.zurueckAdresse = this.zurueckSetzen();
          this.nurOrtStart = this.nurOrtVorauswahl();
          this.nurOrt = this.nurOrtStart;
          await this.metaLaden();
          await this.kontoLaden();
          if (this.darfSchreiben() && this.ort && this.ort.ort_id) {
            await this.ortNachbarnLaden(this.ort.ort_id);
          }
          if (this.darfSchreiben()) {
            await this.voreinstellungenLaden();
          }
          if (this.gruppeId) {
            await this.gruppeLaden();
          }
        },

        gruppeLesen() {
          try {
            var wert = new URLSearchParams(window.location.search).get('gruppe');
            return typeof wert === 'string' ? wert.trim() : '';
          } catch (e) {
            return '';
          }
        },

        async gruppeLaden() {
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen/' + encodeURIComponent(this.gruppeId),
              { headers: { 'Accept': 'application/json' } });
            if (antwort.ok) {
              var daten = await antwort.json();
              this.gruppeName = daten.name || '';
            }
          } catch (e) {
            this.gruppeName = '';
          }
        },

        bereichLesen() {
          var wert = new URLSearchParams(window.location.search).get('bereich');
          return wert === 'hilfe' || wert === 'aktiv' ? wert : '';
        },

        nurOrtVorauswahl() {
          try {
            return new URLSearchParams(window.location.search).get('nur_ort') === '1';
          } catch (e) {
            return false;
          }
        },

        bereichArt() {
          if (this.bereich === 'hilfe') {
            return 'Gesuch';
          }
          if (this.bereich === 'aktiv') {
            return 'Frage';
          }
          return '';
        },

        zurueckSetzen() {
          if (this.bereich === 'hilfe') {
            return './index.html?bereich=hilfe';
          }
          if (this.bereich === 'aktiv') {
            return './index.html?bereich=aktiv';
          }
          return './';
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

        async voreinstellungenLaden() {
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/voreinstellungen', {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              this.voreinstellungenAktiv = false;
              return;
            }
            var daten = await antwort.json();
            this.voreinstellungen = {
              art: daten.art || 'nicht_bestimmt',
              ortId: daten.ortId || null,
              ortName: daten.ortName || '',
              empfaengerkreis: daten.empfaengerkreis || 'nachbarschaft',
              zeitVon: daten.zeitVon || null,
              zeitBis: daten.zeitBis || null
            };
            this.voreinstellungenAktiv = true;
            this.voreinstellungenAnwenden();
          } catch (e) {
            this.voreinstellungenAktiv = false;
          }
        },

        voreinstellungenAnwenden() {
          this.art = this.bereichArt() || this.voreinstellungen.art || 'nicht_bestimmt';
          this.ortAuswahlVorbelegenAusId(this.voreinstellungen.ortId);
          this.zeit = this.zeitAusVoreinstellung(this.voreinstellungen.zeitVon);
        },

        formularZuruecksetzen() {
          if (this.voreinstellungenAktiv) {
            this.voreinstellungenAnwenden();
          } else {
            this.art = this.bereichArt() || 'nicht_bestimmt';
            this.zeit = '';
            this.ortAuswahlZuruecksetzen();
          }
          this.leihangebotArt = 'faehigkeit';
          this.leihangebotGegenstand = '';
          this.leihangebotHinweis = '';
          this.nurOrt = this.nurOrtStart;
        },

        leihangebotLabel() {
          if (!this.leihangebotGegenstand || !this.leihangebotGegenstand.trim()) {
            return '';
          }
          return this.leihangebotArt === 'leihe' ? 'Leihe' : 'Fähigkeit';
        },

        leihangebotZuruecksetzen() {
          this.leihangebotArt = 'faehigkeit';
          this.leihangebotGegenstand = '';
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

        artLabel() {
          return this.art === 'nicht_bestimmt' ? 'nicht bestimmt' : this.art;
        },

        ortLabel() {
          if (this.ortAuswahl === 'anderer') {
            return this.ortName || 'Anderer Ort';
          }
          if (this.ortAuswahl === 'standort') {
            return 'Standort';
          }
          if (this.ortAuswahl.indexOf('nachbar:') === 0) {
            return this.ortAuswahl.substring(8);
          }
          return 'Heimatort';
        },

        zeitLabel() {
          if (!this.zeit) {
            return 'Keine Angabe';
          }
          return Mys.zeitText(Mys.lokalZuIso(this.zeit)) || this.zeit;
        },

        empfaengerkreisLabel() {
          return this.voreinstellungen.empfaengerkreis === 'heimatort' ? 'Heimatort' : 'Nachbarschaft';
        },

        editorOeffnen(feld) {
          this.editorOffen = this.editorOffen === feld ? '' : feld;
        },

        ortIdAusAuswahl() {
          if (!this.ortAuswahl) {
            return this.konto && this.konto.ort_id ? this.konto.ort_id : null;
          }
          if (this.ortAuswahl.indexOf('nachbar:') === 0) {
            var name = this.ortAuswahl.substring(8);
            for (var i = 0; i < this.ortNachbarn.length; i++) {
              if (this.ortNachbarn[i].name === name) {
                return this.ortNachbarn[i].ort_id;
              }
            }
          }
          return null;
        },

        ortAuswahlVorbelegenAusId(ortId) {
          this.ortAuswahlZuruecksetzen();
          if (!ortId) {
            return;
          }
          if (this.konto && this.konto.ort_id === ortId) {
            return;
          }
          for (var i = 0; i < this.ortNachbarn.length; i++) {
            if (this.ortNachbarn[i].ort_id === ortId) {
              this.ortAuswahl = 'nachbar:' + this.ortNachbarn[i].name;
              return;
            }
          }
        },

        uhrzeitAusZeit() {
          if (!this.zeit) {
            return null;
          }
          var teile = this.zeit.split('T');
          if (teile.length < 2) {
            return null;
          }
          var hm = teile[1].substring(0, 5);
          return /^\d{2}:\d{2}$/.test(hm) ? hm : null;
        },

        zeitAusVoreinstellung(uhrzeit) {
          if (!uhrzeit) {
            return '';
          }
          var d = new Date();
          function zwei(n) {
            return (n < 10 ? '0' : '') + n;
          }
          return d.getFullYear() + '-' + zwei(d.getMonth() + 1) + '-' + zwei(d.getDate()) + 'T' + uhrzeit;
        },

        async voreinstellungSpeichern(koerper, zurueck) {
          this.chipFehler = '';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/konto/voreinstellungen', {
              method: 'PATCH',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify(koerper)
            });
            if (!antwort.ok) {
              if (zurueck) {
                zurueck();
              }
              var fehler = await Mys.fehlerAus(antwort);
              this.chipFehler = fehler.text;
            }
          } catch (e) {
            if (zurueck) {
              zurueck();
            }
            this.chipFehler = 'Die Voreinstellung konnte nicht gespeichert werden.';
          }
        },

        artGeaendert() {
          var vorher = this.voreinstellungen.art;
          this.voreinstellungen.art = this.art;
          var self = this;
          this.voreinstellungSpeichern({ art: this.art }, function () {
            self.voreinstellungen.art = vorher;
            self.art = vorher;
          });
        },

        ortGeaendert() {
          var vorher = this.voreinstellungen.ortId;
          var neu = this.ortIdAusAuswahl();
          this.voreinstellungen.ortId = neu;
          var self = this;
          this.voreinstellungSpeichern({ ortId: neu }, function () {
            self.voreinstellungen.ortId = vorher;
            self.ortAuswahlVorbelegenAusId(vorher);
          });
        },

        zeitGeaendert() {
          var vorherVon = this.voreinstellungen.zeitVon;
          var vorherBis = this.voreinstellungen.zeitBis;
          var uhrzeit = this.uhrzeitAusZeit();
          this.voreinstellungen.zeitVon = uhrzeit;
          this.voreinstellungen.zeitBis = uhrzeit;
          var self = this;
          this.voreinstellungSpeichern({ zeitVon: uhrzeit, zeitBis: uhrzeit }, function () {
            self.voreinstellungen.zeitVon = vorherVon;
            self.voreinstellungen.zeitBis = vorherBis;
            self.zeit = self.zeitAusVoreinstellung(vorherVon);
          });
        },

        empfaengerkreisSetzen(wert) {
          var vorher = this.voreinstellungen.empfaengerkreis;
          this.voreinstellungen.empfaengerkreis = wert;
          var self = this;
          this.voreinstellungSpeichern({ empfaengerkreis: wert }, function () {
            self.voreinstellungen.empfaengerkreis = vorher;
          });
        },

        artZuruecksetzen() {
          this.art = 'nicht_bestimmt';
          this.artGeaendert();
        },

        ortZuruecksetzen() {
          this.ortAuswahlZuruecksetzen();
          this.ortGeaendert();
        },

        zeitZuruecksetzen() {
          this.zeit = '';
          this.zeitGeaendert();
        },

        empfaengerkreisZuruecksetzen() {
          this.empfaengerkreisSetzen('nachbarschaft');
        },

        textfeldAnpassen() {
          var el = this.$refs.textfeld;
          if (!el) {
            return;
          }
          el.style.height = 'auto';
          var max = Math.floor(window.innerHeight * 0.4);
          el.style.height = Math.min(el.scrollHeight, max) + 'px';
        },

        fokusInsTextfeld() {
          var self = this;
          this.$nextTick(function () {
            if (self.$refs.textfeld) {
              self.$refs.textfeld.focus();
            }
          });
        },

        enterGedrueckt(ereignis) {
          if (ereignis.shiftKey) {
            return;
          }
          ereignis.preventDefault();
          this.aushangSenden();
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

        terminTitel(text) {
          var absaetze = text.split(/\n\s*\n/);
          var erster = (absaetze[0] || '').trim();
          if (!erster) {
            erster = text.trim();
          }
          return erster.slice(0, 200);
        },

        terminKoerperBauen(text) {
          var beginn = new Date(this.terminBeginn);
          var ende = new Date(this.terminEnde);
          if (isNaN(beginn.getTime()) || isNaN(ende.getTime())) {
            return null;
          }
          var ganztaegig = !!this.terminGanztaegig;
          var beginnIso;
          var endeIso;
          if (ganztaegig) {
            var tag = new Date(beginn.getFullYear(), beginn.getMonth(), beginn.getDate(), 0, 0, 0);
            var folgetag = new Date(beginn.getFullYear(), beginn.getMonth(), beginn.getDate() + 1, 0, 0, 0);
            beginnIso = tag.toISOString();
            endeIso = folgetag.toISOString();
          } else {
            beginnIso = beginn.toISOString();
            endeIso = ende.toISOString();
          }
          var zeitzone = 'Europe/Berlin';
          try {
            var zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
            if (zone) {
              zeitzone = zone;
            }
          } catch (e) {
            zeitzone = 'Europe/Berlin';
          }
          var ortId = this.ortIdAusAuswahl() || (this.konto && this.konto.ort_id) || null;
          return {
            ort_id: ortId,
            titel: this.terminTitel(text),
            beschreibung: text,
            beginn_am: beginnIso,
            ende_am: endeIso,
            zeitzone: zeitzone,
            ganztaegig: ganztaegig,
            sichtbarkeit: 'oeffentlich'
          };
        },

        async aushangSenden() {
          if (!this.darfSchreiben() || this.laeuft) {
            return;
          }
          var text = (this.text || '').trim();
          if (text.length < 10 || text.length > 2000) {
            this.erfolg = false;
            this.ausfall = false;
            this.fehlerText = 'Dein Beitrag muss zwischen 10 und 2.000 Zeichen lang sein.';
            this.fehlerCode = '400';
            return;
          }
          if (!this.ortAuswahlGueltig()) {
            this.erfolg = false;
            this.ausfall = false;
            this.fehlerText = 'Bitte gib Breite und Länge an oder wähle einen anderen Ort.';
            this.fehlerCode = '400';
            return;
          }
          var istTermin = this.art === 'Termin';
          var terminKoerper = null;
          if (istTermin) {
            if (!this.terminBeginn || !this.terminEnde) {
              this.erfolg = false;
              this.ausfall = false;
              this.fehlerText = 'Bitte gib Beginn und Ende an.';
              this.fehlerCode = '400';
              return;
            }
            terminKoerper = this.terminKoerperBauen(text);
            if (!terminKoerper) {
              this.erfolg = false;
              this.ausfall = false;
              this.fehlerText = 'Bitte gib Beginn und Ende an.';
              this.fehlerCode = '400';
              return;
            }
          }
          var leihGegenstand = (this.leihangebotGegenstand || '').trim();
          if (leihGegenstand.length > 0 && (leihGegenstand.length < 3 || leihGegenstand.length > 80)) {
            this.erfolg = false;
            this.ausfall = false;
            this.fehlerText = 'Der Gegenstand muss 3 bis 80 Zeichen haben.';
            this.fehlerCode = '400';
            return;
          }
          var leihArt = this.leihangebotArt;
          if (!this.schluessel) {
            this.schluessel = this.schluesselErzeugen();
          }
          this.laeuft = true;
          this.erfolg = false;
          this.ausfall = false;
          this.fehlerText = '';
          this.fehlerCode = '';
          this.bestaetigung = null;
          this.leihangebotHinweis = '';
          this.vorlaeufig = {
            text: text,
            art: this.art || 'nicht_bestimmt',
            ort: this.ortLabel(),
            zeit: this.zeitLabel()
          };
          this.text = '';
          this.fokusInsTextfeld();
          try {
            var antwort;
            var treffpunktart = this.nurOrt ? 'nur_ort' : 'persoenlich_und_ort';
            if (istTermin) {
              terminKoerper.idempotenz_schluessel = this.schluessel;
              terminKoerper.treffpunktart = treffpunktart;
              antwort = await fetch(Mys.API_BASIS + '/termine', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify(terminKoerper)
              });
            } else {
              var koerper = {
                text: text,
                art: this.art || 'nicht_bestimmt',
                idempotenz_schluessel: this.schluessel,
                treffpunktart: treffpunktart
              };
              if (this.gruppeId) {
                koerper.gruppeId = this.gruppeId;
              }
              var ort = this.ortKoerper();
              if (ort) {
                koerper.ort = ort;
              }
              var zeitpunkt = Mys.lokalZuIso(this.zeit);
              if (zeitpunkt) {
                koerper.zeitpunktAm = zeitpunkt;
              }
              antwort = await fetch(Mys.API_BASIS + '/beitraege', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
                body: JSON.stringify(koerper)
              });
            }
            if (antwort.status === 201 || antwort.status === 200) {
              var daten = await antwort.json();
              this.schluessel = null;
              this.formularZuruecksetzen();
              if (istTermin || (daten && daten.zustand === 'veroeffentlicht')) {
                this.erfolgId = daten.beitrag_id || '';
                this.erfolg = true;
                this.bestaetigung = { text: text, beitragId: daten.beitrag_id || '' };
                this.vorlaeufig = null;
                if (daten && daten.beitrag_id && leihGegenstand.length >= 3) {
                  await this.leihangebotSpeichern(daten.beitrag_id, leihGegenstand, leihArt);
                }
              } else {
                this.vorlaeufig = null;
                this.ausfall = true;
              }
              return;
            }
            if (antwort.status === 503) {
              this.schluessel = null;
              this.formularZuruecksetzen();
              this.vorlaeufig = null;
              this.ausfall = true;
              return;
            }
            this.schluessel = null;
            this.vorlaeufig = null;
            this.text = text;
            if (antwort.status === 401) {
              this.konto = null;
              return;
            }
            var fehler = await Mys.fehlerAus(antwort);
            this.fehlerText = fehler.text;
            this.fehlerCode = fehler.code;
          } catch (e) {
            this.vorlaeufig = null;
            this.text = text;
            this.fehlerText = 'Der Beitrag konnte nicht gesendet werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
          } finally {
            this.laeuft = false;
          }
        },

        async leihangebotSpeichern(beitragId, gegenstand, art) {
          try {
            var antwort = await fetch(Mys.API_BASIS + '/beitraege/' + encodeURIComponent(beitragId) + '/leihangebot', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
              body: JSON.stringify({ art: art, gegenstand: gegenstand })
            });
            if (antwort.status === 201 || antwort.status === 200) {
              if (this.bestaetigung) {
                this.bestaetigung.text = this.bestaetigung.text + ' Leihangebot gespeichert.';
              }
              this.leihangebotArt = 'faehigkeit';
              this.leihangebotGegenstand = '';
              this.leihangebotHinweis = '';
            } else {
              this.leihangebotHinweis = 'Der Beitrag ist veröffentlicht. Das Leihangebot konnte nicht gespeichert werden.';
            }
          } catch (e) {
            this.leihangebotHinweis = 'Der Beitrag ist veröffentlicht. Das Leihangebot konnte nicht gespeichert werden.';
          }
        }
      }, Mys.ortAuswahlDaten());
    });
  });
})();
