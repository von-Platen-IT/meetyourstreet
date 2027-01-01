/* MeetYourStreet · A14 Ortstreffpunkt (MYS-13-04, MYS-13-05, E-MYS-181/183/192).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  function gueltigeId(id) {
    return /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(id);
  }

  function leseParameter() {
    try {
      var parameter = new URLSearchParams(window.location.search);
      return {
        ortId: (parameter.get('ort_id') || '').trim(),
        ortName: (parameter.get('ort_name') || '').trim()
      };
    } catch (e) {
      return { ortId: '', ortName: '' };
    }
  }

  document.addEventListener('alpine:init', function () {
    Alpine.data('ort', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        heimatort: null,
        ort: null,
        beitraege: [],
        gruppen: [],
        seite: 0,
        hatMehr: false,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        dunkel: false,
        suchWert: '',
        suchErgebnis: [],
        suchFehler: '',
        arten: [],
        gewaehlteArten: [],
        zeitachse: 'alle',
        vonDatum: '',
        bisDatum: '',
        stichwort: '',
        sucheZustand: 'aus',
        sucheTreffer: [],
        sucheFehlerText: '',
        sucheFehlerCode: '',

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          await this.metaLaden();
          await this.kontoLaden();
          await this.ortBestimmen();
          if (this.ort) {
            await this.beitraegeLaden(true);
            await this.gruppenLaden();
          }
        },

        async gruppenLaden() {
          if (!this.ort) {
            this.gruppen = [];
            return;
          }
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/gruppen?ort_id=' + encodeURIComponent(this.ort.ort_id),
              { headers: { 'Accept': 'application/json' } });
            if (!antwort.ok) {
              this.gruppen = [];
              return;
            }
            var daten = await antwort.json();
            var alle = Array.isArray(daten.gruppen) ? daten.gruppen : [];
            this.gruppen = alle.filter(function (g) {
              return g.sichtbarkeit !== 'privat';
            });
          } catch (e) {
            this.gruppen = [];
          }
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
                this.heimatort = { ort_id: daten.ort_id, name: daten.ort };
              }
            } else {
              this.konto = null;
            }
          } catch (e) {
            this.konto = null;
          }
        },

        async ortBestimmen() {
          var parameter = leseParameter();
          var gespeichert = Mys.leseOrt();
          if (parameter.ortId && gueltigeId(parameter.ortId)) {
            var name = parameter.ortName;
            if (!name && gespeichert && gespeichert.ort_id === parameter.ortId) {
              name = gespeichert.name;
            }
            this.ort = { ort_id: parameter.ortId, name: name || '' };
            return;
          }
          if (parameter.ortName) {
            var treffer = await this.ortNachName(parameter.ortName);
            if (treffer) {
              this.ort = treffer;
              Mys.speichereOrt(treffer);
              return;
            }
          }
          if (gespeichert) {
            this.ort = gespeichert;
            return;
          }
          if (this.heimatort) {
            this.ort = this.heimatort;
            Mys.speichereOrt(this.heimatort);
          }
        },

        async ortNachName(name) {
          try {
            var parameter = new URLSearchParams();
            parameter.set('land', 'DE');
            parameter.set('name', name);
            var antwort = await fetch(Mys.API_BASIS + '/orte?' + parameter.toString(), {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              return null;
            }
            var daten = await antwort.json();
            var orte = Array.isArray(daten.orte) ? daten.orte : [];
            if (orte.length === 0) {
              return null;
            }
            return { ort_id: orte[0].ort_id, name: orte[0].name };
          } catch (e) {
            return null;
          }
        },

        async beitraegeLaden(neu) {
          if (!this.ort) {
            return;
          }
          if (neu) {
            this.beitraege = [];
            this.seite = 0;
            this.hatMehr = false;
            this.zustand = 'laedt';
          }
          var parameter = new URLSearchParams();
          parameter.set('ort_id', this.ort.ort_id);
          parameter.set('ordnung', 'relevanz');
          parameter.set('seite', String(this.seite));
          parameter.set('limit', '20');
          for (var i = 0; i < this.gewaehlteArten.length; i++) {
            parameter.append('art', this.gewaehlteArten[i]);
          }
          var zeitraum = this.zeitraumBerechnen();
          if (zeitraum.von) {
            parameter.set('von', zeitraum.von);
          }
          if (zeitraum.bis) {
            parameter.set('bis', zeitraum.bis);
          }
          try {
            var antwort = await fetch(
              Mys.API_BASIS + '/beitraege?' + parameter.toString(),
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
            this.hatMehr = daten.hatMehr === true;
            this.artenSammeln(neue);
            this.zustand = this.beitraege.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Beiträge konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          }
        },

        artenSammeln(beitraege) {
          for (var i = 0; i < beitraege.length; i++) {
            var art = beitraege[i].art;
            if (typeof art === 'string' && art.length > 0 && this.arten.indexOf(art) === -1) {
              this.arten.push(art);
            }
          }
          if (this.arten.indexOf('nicht_bestimmt') === -1) {
            this.arten.push('nicht_bestimmt');
          }
          this.arten.sort();
        },

        zeitraumBerechnen() {
          var jetzt = new Date();
          if (this.zeitachse === 'heute') {
            return { von: Mys.alsIso(Mys.tagBeginn(jetzt)), bis: Mys.alsIso(Mys.tagEnde(jetzt)) };
          }
          if (this.zeitachse === '7tage') {
            var start = Mys.tagBeginn(jetzt);
            start.setDate(start.getDate() - 6);
            return { von: Mys.alsIso(start), bis: Mys.alsIso(Mys.tagEnde(jetzt)) };
          }
          if (this.zeitachse === 'zeitraum') {
            var von = this.vonDatum ? new Date(this.vonDatum + 'T00:00:00') : null;
            var bis = this.bisDatum ? new Date(this.bisDatum + 'T00:00:00') : null;
            if (bis) {
              bis.setDate(bis.getDate() + 1);
            }
            return { von: Mys.alsIso(von), bis: Mys.alsIso(bis) };
          }
          if (this.zeitachse === 'aelter') {
            return { von: null, bis: Mys.alsIso(Mys.tagBeginn(jetzt)) };
          }
          return { von: null, bis: null };
        },

        filterAnwenden() {
          this.seite = 0;
          this.beitraegeLaden(true);
        },

        async stichwortSuchen() {
          if (!this.ort) {
            return;
          }
          var q = (this.stichwort || '').trim();
          if (q.length < 2 || q.length > 100) {
            this.sucheZustand = 'fehler';
            this.sucheFehlerText = 'Bitte gib ein Stichwort mit mindestens 2 und höchstens 100 Zeichen ein.';
            this.sucheFehlerCode = '400';
            return;
          }
          var zeitraum = this.zeitraumBerechnen();
          var adresse = Mys.API_BASIS + '/suche?q=' + encodeURIComponent(q)
            + '&ort_id=' + encodeURIComponent(this.ort.ort_id);
          if (zeitraum.von) {
            adresse += '&von=' + encodeURIComponent(zeitraum.von);
          }
          if (zeitraum.bis) {
            adresse += '&bis=' + encodeURIComponent(zeitraum.bis);
          }
          this.sucheZustand = 'laedt';
          this.sucheTreffer = [];
          this.sucheFehlerText = '';
          this.sucheFehlerCode = '';
          try {
            var antwort = await fetch(adresse, { headers: { 'Accept': 'application/json' } });
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.sucheFehlerText = fehler.text;
              this.sucheFehlerCode = fehler.code;
              this.sucheZustand = 'fehler';
              return;
            }
            var daten = await antwort.json();
            this.sucheTreffer = Array.isArray(daten.treffer) ? daten.treffer : [];
            this.sucheZustand = this.sucheTreffer.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.sucheFehlerText = 'Die Suche hat gerade nicht geklappt. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.sucheFehlerCode = 'netz';
            this.sucheZustand = 'fehler';
          }
        },

        sucheZuruecksetzen() {
          this.stichwort = '';
          this.sucheTreffer = [];
          this.sucheFehlerText = '';
          this.sucheFehlerCode = '';
          this.sucheZustand = 'aus';
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          await this.ortBestimmen();
          if (this.ort) {
            await this.beitraegeLaden(true);
          }
        },

        async weitereLaden() {
          if (!this.hatMehr) {
            return;
          }
          this.seite = this.seite + 1;
          await this.beitraegeLaden(false);
        },

        async ortSuchen() {
          this.suchFehler = '';
          this.suchErgebnis = [];
          var wert = (this.suchWert || '').trim();
          if (!wert) {
            this.suchFehler = 'Bitte gib eine Postleitzahl oder einen Ortsnamen ein.';
            return;
          }
          var parameter = new URLSearchParams();
          parameter.set('land', 'DE');
          if (/^[0-9 ]+$/.test(wert)) {
            parameter.set('plz', wert.replace(/ /g, ''));
          } else {
            parameter.set('name', wert);
          }
          try {
            var antwort = await fetch(Mys.API_BASIS + '/orte?' + parameter.toString(), {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              var fehler = await Mys.fehlerAus(antwort);
              this.suchFehler = fehler.text;
              return;
            }
            var daten = await antwort.json();
            this.suchErgebnis = Array.isArray(daten.orte) ? daten.orte : [];
            if (this.suchErgebnis.length === 0) {
              this.suchFehler = 'Dazu haben wir keinen Ort gefunden. Bitte versuche eine andere Schreibweise.';
            }
          } catch (e) {
            this.suchFehler = 'Die Ortssuche hat gerade nicht geklappt. Bitte versuche es noch einmal.';
          }
        },

        async ortWaehlen(o) {
          this.ort = { ort_id: o.ort_id, name: o.name };
          Mys.speichereOrt(this.ort);
          this.suchErgebnis = [];
          this.suchFehler = '';
          await this.beitraegeLaden(true);
        },

        darfSchreiben() {
          return !!(this.konto
            && this.konto.zustand === 'aktiv'
            && this.konto.ortszugehoerigkeit_status === 'bestaetigt');
        },

        schreibenLink() {
          return Mys.PFADBASIS + 'schreiben.html?nur_ort=1';
        },

        gruppenLink() {
          return Mys.PFADBASIS + 'gruppen.html';
        },

        gruppeLink(id) {
          return Mys.PFADBASIS + 'gruppe.html?id=' + encodeURIComponent(id);
        },

        personLink(id) {
          return Mys.PFADBASIS + 'person/' + encodeURIComponent(id);
        },

        beitragLink(id) {
          return Mys.PFADBASIS + 'beitrag.html?id=' + encodeURIComponent(id);
        },

        ortAnzeige(o) {
          return Mys.ortAnzeige(o);
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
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

        artLabel(art) {
          return art === 'nicht_bestimmt' ? 'nicht bestimmt' : art;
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
