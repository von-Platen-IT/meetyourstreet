/* MeetYourStreet · gemeinsame Helfer und A2 Meine Nachbarschaft (U2, U3, E-MYS-57, E-MYS-58, E-MYS-59).
   Der Browser zeigt und schickt nur; Regeln und Rechte prueft der Dienst.
   Kein Einfuegen von Fremdtext als Auszeichnung, keine absoluten Adressen. */
(function () {
  'use strict';

  var ORT_SCHLUESSEL = 'mys.ort';
  var THEMA_SCHLUESSEL = 'mys.thema';
  var PFADBASIS = (function () {
    if (typeof window.MYS_PFADBASIS === 'string' && window.MYS_PFADBASIS.length > 0) {
      return window.MYS_PFADBASIS;
    }
    var p = window.location.pathname;
    return p.substring(0, p.lastIndexOf('/') + 1) || '/';
  })();
  var API_BASIS = PFADBASIS + 'api/mys/v1';

  function leseOrt() {
    try {
      var roh = window.localStorage.getItem(ORT_SCHLUESSEL);
      if (!roh) {
        return null;
      }
      var ort = JSON.parse(roh);
      if (ort && typeof ort.ort_id === 'string' && typeof ort.name === 'string') {
        return { ort_id: ort.ort_id, name: ort.name };
      }
    } catch (e) {
      /* kein gemerkter Ort */
    }
    return null;
  }

  function speichereOrt(ort) {
    try {
      if (ort) {
        window.localStorage.setItem(ORT_SCHLUESSEL, JSON.stringify(ort));
      } else {
        window.localStorage.removeItem(ORT_SCHLUESSEL);
      }
    } catch (e) {
      /* Speicher nicht verfuegbar */
    }
  }

  function leseThema() {
    try {
      return window.localStorage.getItem(THEMA_SCHLUESSEL) === 'dark' ? 'dark' : 'light';
    } catch (e) {
      return 'light';
    }
  }

  function speichereThema(thema) {
    try {
      window.localStorage.setItem(THEMA_SCHLUESSEL, thema);
    } catch (e) {
      /* Speicher nicht verfuegbar */
    }
  }

  function setzeThema(thema) {
    document.documentElement.setAttribute('data-bs-theme', thema);
  }

  function tagBeginn(datum) {
    return new Date(datum.getFullYear(), datum.getMonth(), datum.getDate());
  }

  function tagEnde(datum) {
    var d = new Date(datum.getFullYear(), datum.getMonth(), datum.getDate());
    d.setDate(d.getDate() + 1);
    return d;
  }

  function alsIso(datum) {
    return datum ? datum.toISOString() : null;
  }

  function textAnfang(text) {
    if (typeof text !== 'string') {
      return '';
    }
    return text.length > 200 ? text.slice(0, 200) + '…' : text;
  }

  function zeitText(iso) {
    if (!iso) {
      return '';
    }
    var d = new Date(iso);
    if (isNaN(d.getTime())) {
      return '';
    }
    return d.toLocaleString('de-DE', { dateStyle: 'medium', timeStyle: 'short' });
  }

  function ortAnzeige(ort) {
    if (!ort) {
      return '';
    }
    var teile = [];
    if (ort.name) {
      teile.push(ort.name);
    }
    if (Array.isArray(ort.plz) && ort.plz.length > 0) {
      teile.push(ort.plz.join(', '));
    }
    var verwaltung = [];
    if (ort.landkreis) {
      verwaltung.push(ort.landkreis);
    }
    if (ort.region) {
      verwaltung.push(ort.region);
    }
    if (verwaltung.length > 0) {
      teile.push(verwaltung.join(', '));
    }
    return teile.join(' · ');
  }

  function artAbzeichen(art) {
    if (typeof art !== 'string' || art.length === 0 || art === 'nicht_bestimmt') {
      return '';
    }
    return art;
  }

  function zahlMitPunkt(wert) {
    var n = Number(wert);
    if (!isFinite(n)) {
      return '';
    }
    return n.toFixed(4);
  }

  function ortZeile(beitrag) {
    if (!beitrag) {
      return '';
    }
    if (typeof beitrag.ortNennung === 'string' && beitrag.ortNennung.length > 0) {
      return 'Ort: ' + beitrag.ortNennung;
    }
    if (beitrag.geoLat !== null && beitrag.geoLat !== undefined
        && beitrag.geoLon !== null && beitrag.geoLon !== undefined) {
      return 'Standort: ' + zahlMitPunkt(beitrag.geoLat) + ', ' + zahlMitPunkt(beitrag.geoLon);
    }
    return '';
  }

  function zeitZeile(zeitpunktAm) {
    if (!zeitpunktAm) {
      return '';
    }
    var text = zeitText(zeitpunktAm);
    return text ? 'Zeit: ' + text : '';
  }

  function lokalZuIso(wert) {
    if (!wert) {
      return null;
    }
    var d = new Date(wert);
    if (isNaN(d.getTime())) {
      return null;
    }
    return d.toISOString();
  }

  function isoZuLokal(iso) {
    if (!iso) {
      return '';
    }
    var d = new Date(iso);
    if (isNaN(d.getTime())) {
      return '';
    }
    function zwei(n) {
      return (n < 10 ? '0' : '') + n;
    }
    return d.getFullYear() + '-' + zwei(d.getMonth() + 1) + '-' + zwei(d.getDate())
      + 'T' + zwei(d.getHours()) + ':' + zwei(d.getMinutes());
  }

  function ortAuswahlDaten() {
    return {
      ortAuswahl: '',
      ortName: '',
      ortLat: '',
      ortLon: '',
      ortNachbarn: [],
      ortStandortMeldung: '',
      ortStandortFehler: '',
      ortStandortLaeuft: false,

      async ortNachbarnLaden(ortId) {
        this.ortNachbarn = [];
        if (!ortId) {
          return;
        }
        try {
          var antwort = await fetch(Mys.API_BASIS + '/orte/' + encodeURIComponent(ortId) + '/nachbarn', {
            headers: { 'Accept': 'application/json' }
          });
          if (!antwort.ok) {
            return;
          }
          var daten = await antwort.json();
          this.ortNachbarn = Array.isArray(daten.nachbarn) ? daten.nachbarn : [];
        } catch (e) {
          this.ortNachbarn = [];
        }
      },

      ortAuswahlZuruecksetzen() {
        this.ortAuswahl = '';
        this.ortName = '';
        this.ortLat = '';
        this.ortLon = '';
        this.ortStandortMeldung = '';
        this.ortStandortFehler = '';
      },

      ortAuswahlVorbelegen(beitrag) {
        this.ortAuswahlZuruecksetzen();
        if (!beitrag) {
          return;
        }
        if (typeof beitrag.ortNennung === 'string' && beitrag.ortNennung.length > 0) {
          this.ortAuswahl = 'anderer';
          this.ortName = beitrag.ortNennung;
          return;
        }
        if (beitrag.geoLat !== null && beitrag.geoLat !== undefined
            && beitrag.geoLon !== null && beitrag.geoLon !== undefined) {
          this.ortAuswahl = 'standort';
          this.ortLat = String(beitrag.geoLat);
          this.ortLon = String(beitrag.geoLon);
        }
      },

      async meinenStandortVerwenden() {
        if (this.ortStandortLaeuft) {
          return;
        }
        this.ortStandortMeldung = '';
        this.ortStandortFehler = '';
        if (!navigator.geolocation || typeof navigator.geolocation.getCurrentPosition !== 'function') {
          this.ortStandortFehler = 'Der Standort ist in diesem Browser nicht verfügbar. Bitte gib Breite und Länge von Hand ein.';
          return;
        }
        this.ortStandortLaeuft = true;
        var self = this;
        try {
          navigator.geolocation.getCurrentPosition(function (position) {
            self.ortLat = position.coords.latitude.toFixed(5);
            self.ortLon = position.coords.longitude.toFixed(5);
            self.ortStandortMeldung = 'Standort übernommen.';
            self.ortStandortLaeuft = false;
          }, function () {
            self.ortStandortFehler = 'Der Standort konnte nicht ermittelt werden. Bitte gib Breite und Länge von Hand ein.';
            self.ortStandortLaeuft = false;
          }, { enableHighAccuracy: false, timeout: 10000, maximumAge: 0 });
        } catch (e) {
          this.ortStandortFehler = 'Der Standort konnte nicht ermittelt werden. Bitte gib Breite und Länge von Hand ein.';
          this.ortStandortLaeuft = false;
        }
      },

      ortKoerper() {
        if (!this.ortAuswahl) {
          return null;
        }
        if (this.ortAuswahl === 'anderer') {
          var name = (this.ortName || '').trim();
          return name ? { name: name } : null;
        }
        if (this.ortAuswahl === 'standort') {
          var latRoh = String(this.ortLat || '').trim();
          var lonRoh = String(this.ortLon || '').trim();
          if (!latRoh || !lonRoh) {
            return null;
          }
          var lat = Number(latRoh.replace(',', '.'));
          var lon = Number(lonRoh.replace(',', '.'));
          if (!isFinite(lat) || !isFinite(lon)) {
            return null;
          }
          return { lat: lat, lon: lon };
        }
        if (this.ortAuswahl.indexOf('nachbar:') === 0) {
          var n = this.ortAuswahl.substring(8);
          return n ? { name: n } : null;
        }
        return null;
      },

      ortAuswahlGueltig() {
        if (this.ortAuswahl === 'standort') {
          return this.ortKoerper() !== null;
        }
        return true;
      }
    };
  }

  var TRENNZEICHEN = ',.;:!?()[]{}"\'„“–—';

  function istTrennzeichen(zeichen) {
    return /\s/.test(zeichen) || TRENNZEICHEN.indexOf(zeichen) >= 0;
  }

  /* Normierung wie HashtagRegeln.Normiere: nur Buchstaben und Ziffern, klein,
     leer oder laenger als 50 Zeichen ist unbrauchbar. */
  function normiereTag(wert) {
    if (typeof wert !== 'string') {
      return null;
    }
    var rest = wert.replace(/[^\p{L}\p{N}]/gu, '').toLowerCase();
    if (rest.length === 0 || rest.length > 50) {
      return null;
    }
    return rest;
  }

  /* Setzt Text als Textknoten und haengt Verweise fuer #wort daneben. Kein HTML
     aus Beitragstext (U3, XSS). Ein # mitten im Wort bleibt Text. */
  function setzeTextMitHashtags(el, text) {
    if (!el) {
      return;
    }
    while (el.firstChild) {
      el.removeChild(el.firstChild);
    }
    if (typeof text !== 'string' || text.length === 0) {
      return;
    }
    var puffer = '';
    function spuele() {
      if (puffer.length > 0) {
        el.appendChild(document.createTextNode(puffer));
        puffer = '';
      }
    }
    var i = 0;
    var n = text.length;
    while (i < n) {
      var c = text.charAt(i);
      if (c === '#' && (i === 0 || istTrennzeichen(text.charAt(i - 1)))) {
        var start = i + 1;
        var j = start;
        while (j < n && !istTrennzeichen(text.charAt(j))) {
          j++;
        }
        var roh = text.substring(start, j);
        var norm = normiereTag(roh);
        if (norm) {
          spuele();
          var a = document.createElement('a');
          a.href = PFADBASIS + 'thema/' + encodeURIComponent(norm);
          a.textContent = '#' + roh;
          el.appendChild(a);
          i = j;
          continue;
        }
      }
      puffer += c;
      i++;
    }
    spuele();
  }

  function fehlerAus(antwort) {
    return antwort.json().then(function (koerper) {
      var detail = koerper && typeof koerper.detail === 'string' ? koerper.detail : null;
      var titel = koerper && typeof koerper.title === 'string' ? koerper.title : null;
      return {
        text: detail || titel || 'Das hat gerade nicht geklappt. Bitte versuche es noch einmal.',
        code: antwort.status
      };
    }).catch(function () {
      return {
        text: 'Das hat gerade nicht geklappt. Bitte versuche es noch einmal.',
        code: antwort.status
      };
    });
  }

  window.Mys = {
    API_BASIS: API_BASIS,
    PFADBASIS: PFADBASIS,
    ART_NICHT_BESTIMMT: 'nicht_bestimmt',
    normiereTag: normiereTag,
    setzeTextMitHashtags: setzeTextMitHashtags,
    leseOrt: leseOrt,
    speichereOrt: speichereOrt,
    leseThema: leseThema,
    speichereThema: speichereThema,
    setzeThema: setzeThema,
    tagBeginn: tagBeginn,
    tagEnde: tagEnde,
    alsIso: alsIso,
    textAnfang: textAnfang,
    zeitText: zeitText,
    ortAnzeige: ortAnzeige,
    artAbzeichen: artAbzeichen,
    ortZeile: ortZeile,
    zeitZeile: zeitZeile,
    lokalZuIso: lokalZuIso,
    isoZuLokal: isoZuLokal,
    ortAuswahlDaten: ortAuswahlDaten,
    fehlerAus: fehlerAus
  };

  document.addEventListener('alpine:init', function () {
    Alpine.directive('hashtagtext', function (el, { expression }, { evaluateLater, effect }) {
      var lies = evaluateLater(expression);
      effect(function () {
        lies(function (text) {
          Mys.setzeTextMitHashtags(el, text);
        });
      });
    });

    Alpine.data('nachbarschaft', function () {
      return {
        meta: { mys: true, rwi: true },
        konto: null,
        ort: null,
        zustand: 'laedt',
        fehlerText: '',
        fehlerCode: '',
        nachrichten: [],
        nachrichtenZustand: 'aus',
        hinweise: null,
        beitraege: [],
        vor: null,
        arten: [],
        gewaehlteArten: [],
        bereich: '',
        bereichTitel: 'Für dich',
        zeitachse: 'alle',
        vonDatum: '',
        bisDatum: '',
        ortWechseln: false,
        stichwort: '',
        sucheZustand: 'aus',
        sucheTreffer: [],
        sucheFehlerText: '',
        sucheFehlerCode: '',
        suchWert: '',
        suchErgebnis: [],
        suchFehler: '',
        nachbarn: [],
        nachbarnGeladen: false,
        dunkel: false,
        laedtAktuell: false,
        abgleichLaeuft: false,
        abgleichAusstehend: false,
        abgleichTimer: null,
        neueBeitraege: false,
        streifen: null,
        ungelesenAmOrt: 0,
        ungelesenSeit: null,
        leihangebote: [],
        leihSuche: '',
        leihArt: '',
        leihZustand: 'aus',
        leihFehler: '',

        bereichLesen() {
          var wert = '';
          try {
            wert = new URLSearchParams(window.location.search).get('bereich') || '';
          } catch (e) {
            wert = '';
          }
          return wert === 'hilfe' || wert === 'aktiv' ? wert : '';
        },

        bereichArten() {
          if (this.bereich === 'hilfe') {
            return ['Gesuch', 'Biete', 'Verschenke'];
          }
          if (this.bereich === 'aktiv') {
            return ['Frage', 'Termin'];
          }
          return [];
        },

        bereichSetzen() {
          this.bereich = this.bereichLesen();
          if (this.bereich === 'hilfe') {
            this.bereichTitel = 'Nachbarschaftshilfe';
          } else if (this.bereich === 'aktiv') {
            this.bereichTitel = 'Gemeinsam aktiv';
          } else {
            this.bereichTitel = 'Für dich';
          }
          document.title = this.bereichTitel;
          this.gewaehlteArten = this.bereichArten();
        },

        async init() {
          this.dunkel = Mys.leseThema() === 'dark';
          Mys.setzeThema(this.dunkel ? 'dark' : 'light');
          this.ort = Mys.leseOrt();
          this.echtzeitEinrichten();
          this.bereichSetzen();
          await this.metaLaden();
          await this.kontoLaden();
          await this.leihangeboteLaden();
          if (this.konto) {
            await this.nachrichtenLaden();
            await this.hinweiseLaden();
          }
          if (this.ort) {
            await this.beitraegeLaden(true);
            await this.ladeUngelesen();
          } else {
            this.zustand = 'ort_waehlen';
          }
        },

        async nachrichtenLaden() {
          if (!this.konto) {
            this.nachrichten = [];
            this.nachrichtenZustand = 'aus';
            return;
          }
          this.nachrichtenZustand = 'laedt';
          try {
            var antwort = await fetch(Mys.API_BASIS + '/gespraeche', {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              this.nachrichten = [];
              this.nachrichtenZustand = 'fehler';
              return;
            }
            var daten = await antwort.json();
            var alle = Array.isArray(daten) ? daten : [];
            this.nachrichten = alle.filter(function (g) {
              return g && g.ungelesen > 0;
            });
            this.nachrichtenZustand = this.nachrichten.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.nachrichten = [];
            this.nachrichtenZustand = 'fehler';
          }
        },

        async hinweiseLaden() {
          if (!this.konto) {
            this.hinweise = null;
            return;
          }
          try {
            var antwort = await fetch(Mys.API_BASIS + '/benachrichtigungen', {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              this.hinweise = null;
              return;
            }
            this.hinweise = await antwort.json();
          } catch (e) {
            this.hinweise = null;
          }
        },

        async hinweiseGelesenMarkieren() {
          try {
            await fetch(Mys.API_BASIS + '/benachrichtigungen/gesehen', {
              method: 'POST',
              headers: { 'Accept': 'application/json' }
            });
          } catch (e) {
            /* Lesestand nicht gesetzt */
          }
          await this.hinweiseLaden();
        },

        echtzeitEinrichten() {
          var self = this;
          this.hinweisZuhörer = function (ereignis) {
            var bereich = ereignis && ereignis.detail ? ereignis.detail.bereich : '';
            if (bereich === 'board') {
              self.neueBeitraege = true;
              self.streifenAnlegen();
              if (self.streifen) {
                self.streifen.hidden = false;
              }
            }
          };
          this.abgleichZuhörer = function () {
            self.abgleichLaden();
          };
          document.addEventListener('mys:hinweis', this.hinweisZuhörer);
          document.addEventListener('mys:abgleich', this.abgleichZuhörer);
        },

        streifenAnlegen() {
          if (this.streifen) {
            return;
          }
          var self = this;
          var box = document.createElement('div');
          box.className = 'alert alert-info';
          box.setAttribute('role', 'status');
          box.hidden = true;
          var knopf = document.createElement('button');
          knopf.type = 'button';
          knopf.className = 'btn btn-outline-primary btn-sm';
          knopf.textContent = 'Neue Beiträge anzeigen';
          knopf.addEventListener('click', function () {
            self.neueBeitraegeLaden();
          });
          box.appendChild(knopf);
          var liste = document.querySelector('section[aria-live="polite"]');
          if (liste && liste.parentNode) {
            liste.parentNode.insertBefore(box, liste);
          } else {
            var ziel = document.querySelector('main') || document.body;
            ziel.insertBefore(box, ziel.firstChild);
          }
          this.streifen = box;
        },

        async neueBeitraegeLaden() {
          this.neueBeitraege = false;
          if (this.streifen) {
            this.streifen.hidden = true;
          }
          await this.beitraegeLaden(true);
        },

        abgleichLaden() {
          if (this.abgleichLaeuft) {
            this.abgleichAusstehend = true;
            return;
          }
          if (this.laedtAktuell) {
            this.abgleichAusstehend = true;
            var self = this;
            if (!this.abgleichTimer) {
              this.abgleichTimer = setTimeout(function () {
                self.abgleichTimer = null;
                self.abgleichLaden();
              }, 150);
            }
            return;
          }
          this.abgleichLaeuft = true;
          var self2 = this;
          this.beitraegeLaden(true).then(function () {
            self2.abgleichLaeuft = false;
            self2.ladeUngelesen();
            if (self2.abgleichAusstehend) {
              self2.abgleichAusstehend = false;
              self2.abgleichLaden();
            }
          });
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

        async beitraegeLaden(neu) {
          if (!this.ort) {
            this.zustand = 'ort_waehlen';
            return;
          }
          if (neu) {
            this.beitraege = [];
            this.vor = null;
            this.zustand = 'laedt';
          }
          var parameter = new URLSearchParams();
          parameter.set('ort_id', this.ort.ort_id);
          parameter.set('limit', '20');
          if (!neu && this.vor) {
            parameter.set('vor_veroeffentlicht_am', this.vor.veroeffentlicht_am);
            parameter.set('vor_beitrag_id', this.vor.beitrag_id);
          }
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

          this.laedtAktuell = true;
          try {
            var antwort = await fetch(Mys.API_BASIS + '/beitraege?' + parameter.toString(), {
              headers: { 'Accept': 'application/json' }
            });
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
            this.artenSammeln(neue);
            this.zustand = this.beitraege.length === 0 ? 'leer' : 'gefuellt';
          } catch (e) {
            this.fehlerText = 'Die Beiträge konnten nicht geladen werden. Bitte prüfe deine Verbindung und versuche es noch einmal.';
            this.fehlerCode = 'netz';
            this.zustand = 'fehler';
          } finally {
            this.laedtAktuell = false;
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

        filterZuruecksetzen() {
          this.gewaehlteArten = this.bereichArten();
          this.zeitachse = 'alle';
          this.vonDatum = '';
          this.bisDatum = '';
          this.beitraegeLaden(true);
        },

        async aeltereLaden() {
          if (!this.vor) {
            return;
          }
          await this.beitraegeLaden(false);
        },

        async erneutVersuchen() {
          await this.metaLaden();
          await this.kontoLaden();
          if (this.konto) {
            await this.nachrichtenLaden();
          }
          await this.beitraegeLaden(true);
        },

        themaWechseln() {
          this.dunkel = !this.dunkel;
          var thema = this.dunkel ? 'dark' : 'light';
          Mys.setzeThema(thema);
          Mys.speichereThema(thema);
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

        async nachbarnLaden() {
          if (!this.ort) {
            return;
          }
          this.nachbarnGeladen = true;
          try {
            var antwort = await fetch(Mys.API_BASIS + '/orte/' + encodeURIComponent(this.ort.ort_id) + '/nachbarn', {
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              this.nachbarn = [];
              return;
            }
            var daten = await antwort.json();
            this.nachbarn = Array.isArray(daten.nachbarn) ? daten.nachbarn : [];
          } catch (e) {
            this.nachbarn = [];
          }
        },

        async leihangeboteLaden() {
          if (!this.konto || !this.ort) {
            this.leihangebote = [];
            this.leihZustand = 'aus';
            this.leihFehler = '';
            return;
          }
          this.leihZustand = 'laedt';
          this.leihFehler = '';
          try {
            var parameter = new URLSearchParams();
            parameter.set('ort', this.ort.ort_id);
            var suche = (this.leihSuche || '').trim();
            if (suche.length > 80) {
              suche = suche.slice(0, 80);
            }
            if (suche.length > 0) {
              parameter.set('suche', suche);
            }
            if (this.leihArt === 'faehigkeit' || this.leihArt === 'leihe') {
              parameter.set('art', this.leihArt);
            }
            var antwort = await fetch(Mys.API_BASIS + '/leihangebote?' + parameter.toString(), {
              credentials: 'same-origin',
              headers: { 'Accept': 'application/json' }
            });
            if (antwort.status === 401) {
              this.leihangebote = [];
              this.leihZustand = 'aus';
              return;
            }
            if (!antwort.ok) {
              this.leihangebote = [];
              this.leihZustand = 'fehler';
              var fehler = await Mys.fehlerAus(antwort);
              this.leihFehler = fehler.text;
              return;
            }
            var daten = await antwort.json();
            var liste = Array.isArray(daten) ? daten : [];
            this.leihangebote = liste;
            this.leihZustand = liste.length ? 'gefuellt' : 'leer';
          } catch (e) {
            this.leihangebote = [];
            this.leihZustand = 'fehler';
            this.leihFehler = 'Die Angebote konnten nicht geladen werden.';
          }
        },

        async ladeUngelesen() {
          if (!this.ort || !this.konto) {
            this.ungelesenAmOrt = 0;
            this.ungelesenSeit = null;
            return;
          }
          try {
            var antwort = await fetch(Mys.API_BASIS + '/orte/' + encodeURIComponent(this.ort.ort_id) + '/ungelesen', {
              credentials: 'same-origin',
              headers: { 'Accept': 'application/json' }
            });
            if (!antwort.ok) {
              this.ungelesenAmOrt = 0;
              this.ungelesenSeit = null;
              return;
            }
            var daten = await antwort.json();
            this.ungelesenAmOrt = typeof daten.anzahl === 'number' ? daten.anzahl : 0;
            this.ungelesenSeit = daten.seit || null;
          } catch (e) {
            this.ungelesenAmOrt = 0;
            this.ungelesenSeit = null;
          }
        },

        async alsGelesenMarkieren() {
          if (!this.ort || !this.konto) {
            return;
          }
          try {
            var antwort = await fetch(Mys.API_BASIS + '/orte/' + encodeURIComponent(this.ort.ort_id) + '/gelesen', {
              method: 'POST',
              credentials: 'same-origin'
            });
            if (antwort.status === 204) {
              this.ungelesenAmOrt = 0;
              this.ungelesenSeit = new Date().toISOString();
            }
          } catch (e) {
            // Zaehler ist Beiwerk, kein Fehlerbanner.
          }
        },

        async ortWaehlen(ort) {
          if (!ort || !ort.ort_id) {
            return;
          }
          this.ort = { ort_id: ort.ort_id, name: ort.name || '' };
          Mys.speichereOrt(this.ort);
          this.ortWechseln = false;
          this.suchErgebnis = [];
          this.suchWert = '';
          this.suchFehler = '';
          this.nachbarn = [];
          this.nachbarnGeladen = false;
          await this.beitraegeLaden(true);
          await this.ladeUngelesen();
          await this.leihangeboteLaden();
        },

        async zumEigenenOrt() {
          if (this.konto && this.konto.ort_id && this.konto.ort) {
            await this.ortWaehlen({ ort_id: this.konto.ort_id, name: this.konto.ort });
          }
        },

        istFremderOrt() {
          return !!(this.konto && this.konto.ort_id && this.ort && this.ort.ort_id !== this.konto.ort_id);
        },

        textAnfang(text) {
          return Mys.textAnfang(text);
        },

        zeitText(iso) {
          return Mys.zeitText(iso);
        },

        ortAnzeige(ort) {
          return Mys.ortAnzeige(ort);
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
