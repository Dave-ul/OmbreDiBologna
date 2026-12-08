using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>Le prove in Play mode della missione 5 "Il Guasto": crolli, facoltativi, salita sui pioli e fuga.</summary>
    public static partial class ProvaMissione
    {
        const string GuastoTutto = "guasto-tutto";
        const string GuastoNessuno = "guasto-nessuno";
        const string GuastoCrollo = "guasto-crollo";
        const string GuastoTempo = "guasto-tempo";
        const string PassaggioGuasto = "passaggio-guasto";
        const string GuastoFoto = "guasto-foto";
        const string IdGuasto = "il-guasto";

        const int IndiceFollaGuasto = 0;
        const int IndiceMarescottiGuasto = 1;
        const int IndiceCortileGuasto = 2;
        const int IndiceSalvaGuasto = 3;
        const int IndiceFuggiGuasto = 4;
        const int IndiceNerinaGuasto = 5;
        const float PassoTempoCrollo = 0.5f;
        const float IntervalloFacoltativi = 0.5f;
        const float IntervalloSalto = 0.4f;
        const float AltezzaTettoGuasto = 17.2f;

        static LuogoMissione follaGuasto;
        static LuogoMissione cortileGuasto;
        static LuogoMissione marescottiGuasto;
        static LuogoMissione uscitaGuasto;
        static LuogoMissione fugaGuasto;
        static LuogoMissione nerinaGuasto;
        static bool preparazioneGuasto;
        static bool feritoGuasto;
        static bool inSalitaGuasto;
        static bool sulTettoGuasto;
        static float prossimoFacoltativo;
        static float prossimoSalto;
        static int fotoGuasto;
        static bool prontoFotoInseguimento;
        static bool uominiGuastoRegistrati;
        static bool orarioFotoFissato;

        static bool EUnaGuasto(string prova) =>
            prova is GuastoTutto or GuastoNessuno or GuastoCrollo or GuastoTempo or GuastoFoto;

        static bool EUnaPassaggioGuasto(string prova) => prova == PassaggioGuasto;

        /// <summary>Riporta a zero lo stato della prova del Guasto, per una nuova esecuzione.</summary>
        static void AzzeraGuasto()
        {
            preparazioneGuasto = false;
            feritoGuasto = false;
            inSalitaGuasto = false;
            sulTettoGuasto = false;
            prossimoFacoltativo = 0f;
            prossimoSalto = 0f;
            fotoGuasto = 0;
            prontoFotoInseguimento = false;
            uominiGuastoRegistrati = false;
            orarioFotoFissato = false;
            missioneFacoltativi = 0;
            lettoSalvataggio = false;
            follaGuasto = null;
            cortileGuasto = null;
            marescottiGuasto = null;
            uscitaGuasto = null;
            fugaGuasto = null;
            nerinaGuasto = null;
            s.TempoFoto = -1f;
        }

        /// <summary>Prepara i riferimenti della missione 5, una volta per prova.</summary>
        static void PreparaGuasto()
        {
            if (preparazioneGuasto) return;
            preparazioneGuasto = true;
            follaGuasto = Luogo(MissioniDelGioco.FollaSanDonato);
            cortileGuasto = Luogo(MissioniDelGioco.CortileBentivoglio);
            marescottiGuasto = Luogo(MissioniDelGioco.Marescotti);
            uscitaGuasto = Luogo(MissioniDelGioco.UscitaTetti);
            fugaGuasto = Luogo(MissioniDelGioco.PuntoFugaGuasto);
            nerinaGuasto = fugaGuasto != null
                ? LuogoPiuVicino(MissioniDelGioco.Nerina, fugaGuasto.Posizione)
                : Luogo(MissioniDelGioco.Nerina);
        }

        /// <summary>La missione 5 da capo a fine, prendendo o no i tre facoltativi.</summary>
        static void EseguiGuastoConFacoltativi(float t, ControlloreLucio lucio, GestoreMissione gestore, bool prendi)
        {
            GuidaDialogo(t, gestore);
            if (gestore.IndiceObiettivo == IndiceFuggiGuasto && !uominiGuastoRegistrati) RegistraUomini(t, lucio);
            switch (gestore.IndiceObiettivo)
            {
                case IndiceFollaGuasto:
                    if (follaGuasto != null) Porta(lucio, follaGuasto.Posizione);
                    return;
                case IndiceMarescottiGuasto:
                    if (marescottiGuasto != null) Porta(lucio, marescottiGuasto.Posizione);
                    return;
                case IndiceCortileGuasto:
                    if (cortileGuasto != null) Porta(lucio, cortileGuasto.Posizione);
                    return;
                case IndiceSalvaGuasto:
                    if (prendi && !TuttiIFacoltativiPresi(t, lucio)) return;
                    SaliSuiPioli(t, lucio, gestore, out _);
                    return;
                case IndiceFuggiGuasto:
                    if (fugaGuasto != null) Porta(lucio, fugaGuasto.Posizione);
                    return;
                case IndiceNerinaGuasto:
                    if (nerinaGuasto != null)
                    {
                        var punto = nerinaGuasto.Posizione +
                                    (lucio.transform.position - nerinaGuasto.Posizione).normalized *
                                    Mathf.Max(1.2f, 0f);
                        Porta(lucio, new Vector3(punto.x, nerinaGuasto.Posizione.y, punto.z),
                            Imbardata(punto, nerinaGuasto.Posizione));
                    }
                    return;
            }
        }

        /// <summary>Prende i tre facoltativi con E, uno alla volta; vero quando sono presi tutti.</summary>
        static bool TuttiIFacoltativiPresi(float t, ControlloreLucio lucio)
        {
            var interazioni = Object.FindObjectsByType<InterazioneFacoltativo>(FindObjectsSortMode.None)
                .OrderBy(i => i.name, StringComparer.Ordinal).ToArray();
            if (interazioni.Length == 0) return true;
            foreach (var interazione in interazioni)
            {
                if (interazione.Preso) continue;
                if (t < prossimoFacoltativo) return false;
                prossimoFacoltativo = t + IntervalloFacoltativi;
                Porta(lucio, new Vector3(interazione.transform.position.x, 0f, interazione.transform.position.z));
                premiE = true;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} E sul facoltativo {1} ({2})", t, interazione.IdFacoltativo, interazione.name));
                return false;
            }
            return interazioni.All(i => i.Preso);
        }

        /// <summary>
        /// La salita vera: si va alla base dei pioli, si guarda il muro, si tiene W e si salta finché Lucio non è sul tetto.
        /// Nessun teletrasporto salta la parte da provare.
        /// </summary>
        static void SaliSuiPioli(float t, ControlloreLucio lucio, GestoreMissione gestore, out bool arrivato)
        {
            arrivato = lucio.transform.position.y >= AltezzaTettoGuasto && lucio.ATerra;
            if (!inSalitaGuasto)
            {
                inSalitaGuasto = true;
                var base_ = GameObject.Find("Base dei pioli");
                var pioli = GameObject.Find("Pioli dell'ala");
                var telecamera = Object.FindAnyObjectByType<TelecameraLucio>();
                if (base_ != null)
                {
                    var mira = pioli != null && pioli.transform.childCount > 0
                        ? pioli.transform.GetChild(0).position
                        : base_.transform.position + Vector3.forward;
                    var fuori = base_.transform.position - mira;
                    fuori.y = 0f;
                    fuori = fuori.sqrMagnitude > 1e-4f ? fuori.normalized : Vector3.forward;
                    // Un passo e mezzo dal muro: da lì il salto arriva al primo piolo (RaggioPresa 0,6 m).
                    var piede = mira + fuori * 0.55f;
                    piede.y = 0f;
                    var imbardata = Imbardata(piede, mira);
                    Porta(lucio, piede, imbardata);
                    if (telecamera != null) telecamera.Orienta(imbardata);
                    var vicini = new System.Collections.Generic.List<PresaAppiglio>();
                    Appiglio.Vicini(piede + Vector3.up * 1.6f, 3f, vicini);
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} appigli entro 3 m dalla base: {1} (attivi {2}), imbardata {3:0}", t, vicini.Count,
                        Appiglio.Attivi.Count, imbardata));
                }
                premiAvanti = true;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} salita sui pioli dalla base {1}",
                    t, base_ != null ? F(base_.transform.position) : "mancante"));
            }
            premiAvanti = true;
            if (arrivato)
            {
                if (!sulTettoGuasto)
                {
                    sulTettoGuasto = true;
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} Lucio è sul tetto a {1:0.0} m, senza teletrasporti", t, lucio.transform.position.y));
                    premiAvanti = false;
                }
                if (uscitaGuasto != null) Porta(lucio, uscitaGuasto.Posizione);
                return;
            }
            if (t >= prossimoSalto)
            {
                prossimoSalto = t + IntervalloSalto;
                premiSalto = true;
            }
            if (t % 3f < 0.05f)
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} salita: y {1:0.0} appeso {2}",
                    t, lucio.transform.position.y, lucio.StatoArrampicata));
        }

        /// <summary>La missione 5 ferma in cortile: per il crollo addosso e per il tempo che scade.</summary>
        static void EseguiGuastoFermo(float t, ControlloreLucio lucio, GestoreMissione gestore, bool sottoLaFacciata,
            bool sulTetto = false)
        {
            GuidaDialogo(t, gestore);
            if (sottoLaFacciata && !feritoGuasto && gestore.IndiceObiettivo >= IndiceCortileGuasto)
            {
                feritoGuasto = true;
                lucio.Ferisci(60f);
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} salute abbassata a {1:0}", t,
                    lucio.SaluteAttuale));
            }
            switch (gestore.IndiceObiettivo)
            {
                case IndiceFollaGuasto:
                    if (follaGuasto != null) Porta(lucio, follaGuasto.Posizione);
                    return;
                case IndiceMarescottiGuasto:
                    if (marescottiGuasto != null) Porta(lucio, marescottiGuasto.Posizione);
                    return;
                case IndiceCortileGuasto:
                    if (cortileGuasto != null) Porta(lucio, cortileGuasto.Posizione);
                    return;
                case IndiceSalvaGuasto:
                    if (sottoLaFacciata)
                    {
                        if (follaGuasto != null) Porta(lucio, follaGuasto.Posizione);
                    }
                    else if (sulTetto && uscitaGuasto != null && cortileGuasto != null)
                    {
                        // Sopra il tetto, a dieci metri dall'uscita (raggio 6): le guardie non ci salgono e il tempo scade.
                        var verso = cortileGuasto.Posizione - uscitaGuasto.Posizione;
                        verso.y = 0f;
                        if (verso.sqrMagnitude < 1e-4f) verso = Vector3.forward;
                        var punto = uscitaGuasto.Posizione + verso.normalized * 10f;
                        punto.y = uscitaGuasto.Posizione.y + 0.05f;
                        Porta(lucio, punto);
                    }
                    else if (cortileGuasto != null) Porta(lucio, cortileGuasto.Posizione);
                    return;
            }
        }

        /// <summary>Dalla missione 4 riuscita: la scena si ricarica sul Guasto all'ora della sera.</summary>
        static void EseguiGuastoPassaggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (SessionState.GetInt(ChiaveFase, 0) == 2)
            {
                if (s.FaseDue) return;
                var avvio = Object.FindAnyObjectByType<AvvioMissione>();
                var ciclo = Object.FindAnyObjectByType<CicloGiornoNotte>();
                if (avvio == null || ciclo == null || avvio.GetInstanceID() == s.AvvioIniziale) return;
                s.FaseDue = true;
                s.IdRipreso = avvio.Id;
                s.OraRipresa = ciclo.Ora;
                var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                    AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
                // La missione 5 parte con la folla addosso al punto di partenza: l'obiettivo 0 può chiudersi subito,
                // quindi il salvataggio del passaggio (indice 0) può essere già arrivato a 1.
                s.SalvataggioOk = file.Carica(out var dati) && dati != null && dati.MissioneId == IdGuasto &&
                                  dati.IndiceObiettivo <= 1;
                s.Salvataggio = file.Percorso;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} dopo il passaggio: id {1}, ora {2:0.0}, salvataggio {3}", t, s.IdRipreso, s.OraRipresa,
                    s.Salvataggio));
                return;
            }
            EseguiAsinelliFurtiva(t, lucio, gestore);
            if (gestore.Stato != StatoMissione.Riuscita || SessionState.GetInt(ChiaveFase, 0) == 2) return;
            s.AvvioIniziale = Object.FindAnyObjectByType<AvvioMissione>()?.GetInstanceID() ?? 0;
            SessionState.SetInt(ChiaveFase, 2);
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} missione 4 riuscita: aspetto il passaggio",
                t));
        }

        /// <summary>Cosa fanno gli uomini di Ferracane quando comincia il Fuggi: stato e distanza da Lucio.</summary>
        static void RegistraUomini(float t, ControlloreLucio lucio)
        {
            uominiGuastoRegistrati = true;
            var uomini = Object.FindObjectsByType<Guardia>(FindObjectsSortMode.None)
                .Where(g => g != null && g.name.StartsWith("Uomo di Ferracane", StringComparison.Ordinal))
                .OrderBy(g => g.name, StringComparer.Ordinal).ToArray();
            foreach (var uomo in uomini)
            {
                var scarto = uomo.transform.position - lucio.transform.position;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} {1}: {2}, {3:0.0} m da Lucio", t, uomo.name, uomo.Stato, scarto.magnitude));
            }
        }

        /// <summary>Le sette foto della missione 5, senza bisogno che la missione sia finita.</summary>
        static void EseguiGuastoFoto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaGuasto();
            if (!orarioFotoFissato)
            {
                // Le foto sono alle 18 del 5 maggio 1507: fermo l'orologio, se no in 115 s di gioco scende la notte.
                var ciclo = Object.FindAnyObjectByType<CicloGiornoNotte>();
                if (ciclo != null) ciclo.PortaAllOra(18f, true);
                orarioFotoFissato = true;
            }
            if (t - s.TempoFoto < AttesaFoto) return;
            if (fotoGuasto >= 7) return;
            var cortile = cortileGuasto != null ? cortileGuasto.Posizione : lucio.transform.position;
            var folla = follaGuasto != null ? follaGuasto.Posizione : cortile;
            var uscita = uscitaGuasto != null ? uscitaGuasto.Posizione : lucio.transform.position;
            var nerina = nerinaGuasto != null ? nerinaGuasto.Posizione : uscita;
            var strada = cortile - folla;
            strada.y = 0f;
            if (strada.sqrMagnitude < 1e-4f) strada = Vector3.back;
            strada.Normalize();
            var lato = Vector3.Cross(Vector3.up, strada).normalized;
            var facciata = folla - strada * PianoMissioneGuasto.DistanzaFollaDallaFacciata;
            var marescotti = marescottiGuasto != null ? marescottiGuasto.Posizione : folla;
            // Le prime quattro foto sono il palazzo ancora in piedi; la quinta vuole il cortile già crollato.
            if (fotoGuasto >= 4)
            {
                var crolli = Object.FindAnyObjectByType<CrolliPalazzoScena>();
                if (crolli == null || crolli.Crollati < 3) return;
            }
            s.TempoFoto = t;
            switch (fotoGuasto)
            {
                case 0:
                    // Da più lontano e più in alto della folla: la facciata col portico e la torre dietro.
                    FotoFuga("00-facciata", facciata + strada * 12f + lato * 20f + Vector3.up * 35f,
                        facciata + Vector3.up * 6f);
                    break;
                case 1:
                    FotoFuga("01-folla-marescotti", marescotti + strada * 13f + Vector3.up * 2.5f,
                        marescotti + Vector3.up * 1.2f);
                    break;
                case 2:
                    FotoFuga("02-cortile-fuoco", cortile + strada * 10f + Vector3.up * 9f, cortile);
                    break;
                case 3:
                    var reliquiario = GameObject.Find("Reliquiario");
                    var centroCappella = reliquiario != null ? reliquiario.transform.position : cortile;
                    var fuori = cortile - centroCappella;
                    fuori.y = 0f;
                    if (fuori.sqrMagnitude < 1e-4f) fuori = strada;
                    fuori.Normalize();
                    FotoFuga("03-cappella", centroCappella + fuori * 6f + Vector3.up * 2.2f,
                        centroCappella + Vector3.up * 0.9f);
                    break;
                case 4:
                    // La volta della cappella cade sulla porta: le macerie chiudono il varco, e la polvere è ancora densa.
                    var macerie = GameObject.Find("Macerie della cappella 1");
                    var centroCrollo = macerie != null ? macerie.transform.position : cortile;
                    var aperto = cortile - centroCrollo;
                    aperto.y = 0f;
                    if (aperto.sqrMagnitude < 1e-4f) aperto = strada;
                    aperto.Normalize();
                    FotoFuga("04-crollo", centroCrollo + aperto * 5f + Vector3.up * 1.9f,
                        centroCrollo + Vector3.up * 1.2f);
                    break;
                case 5:
                    if (!prontoFotoInseguimento)
                    {
                        PreparaFotoInseguimento(lucio, facciata, uscita);
                        prontoFotoInseguimento = true;
                        s.TempoFoto = t;
                        return;
                    }
                    FotoGioco("05-tetti-fuga");
                    break;
                case 6:
                    // Lucio di fianco a Nerina, non davanti: dalla telecamera si vedono tutti e due.
                    var accanto = nerina - lato * 1.3f;
                    Porta(lucio, new Vector3(accanto.x, nerina.y + 0.05f, accanto.z),
                        Imbardata(accanto, nerina));
                    FotoFuga("06-nerina", nerina + lato * 6f + strada * 0.5f + Vector3.up * 2.4f,
                        nerina - lato * 0.6f + Vector3.up * 1.1f);
                    break;
            }
            fotoGuasto++;
        }

        /// <summary>Mette Lucio sul cammino dei tetti e l'uomo di Ferracane poco più avanti, in caccia: la foto è dalla telecamera di gioco.</summary>
        static void PreparaFotoInseguimento(ControlloreLucio lucio, Vector3 facciata, Vector3 uscita)
        {
            var da = new Vector3(facciata.x, uscita.y + 0.2f, facciata.z);
            var dove = Vector3.Lerp(da, uscita, 0.42f);
            dove.y = uscita.y + 0.2f;
            var imbardata = Imbardata(dove, uscita);
            Porta(lucio, dove, imbardata);
            var telecamera = Object.FindAnyObjectByType<TelecameraLucio>();
            if (telecamera != null) telecamera.Orienta(imbardata, 6f);
            var uomo = Object.FindObjectsByType<Guardia>(FindObjectsSortMode.None)
                .FirstOrDefault(g => g != null && g.name == "Uomo di Ferracane 0");
            if (uomo == null)
            {
                righe.Add("foto inseguimento: manca l'uomo di Ferracane sul tetto");
                return;
            }
            var avanti = Vector3.Lerp(da, uscita, 0.47f);
            avanti.y = uscita.y + 0.2f;
            var agente = uomo.GetComponent<NavMeshAgent>();
            if (agente != null && agente.enabled) agente.Warp(avanti);
            else uomo.transform.position = avanti;
            uomo.Richiama(dove);
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "t foto inseguimento: {0} {1} a {2:0.0} m da Lucio", uomo.name, uomo.Stato,
                (uomo.transform.position - dove).magnitude));
        }

        /// <summary>Una foto dalla telecamera di gioco, in terza persona, senza la telecamera finta delle altre foto.</summary>
        static void FotoGioco(string nome)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                righe.Add($"foto {nome}: manca la telecamera di gioco");
                return;
            }
            var cartella = ProvaGuardie.CartellaFotoProva;
            Directory.CreateDirectory(cartella);
            righe.Add($"foto {FotografieBologna.Scatta(camera, Path.Combine(cartella, nome + ".png"))} in {cartella}");
        }

        static bool FineGuasto(string prova, float t, GestoreMissione gestore, out bool ok, out string messaggio)
        {
            ok = false;
            messaggio = "";
            var durata = Programmi[prova].Durata;
            if (prova == PassaggioGuasto)
            {
                ok = s.FaseDue && s.IdRipreso == IdGuasto && Mathf.Abs(s.OraRipresa - 18f) <= 0.1f && s.SalvataggioOk;
                messaggio = $"dopo il passaggio id {s.IdRipreso}, ora {s.OraRipresa:0.0}, salvataggio {s.SalvataggioOk} " +
                            $"({s.Salvataggio})";
                return s.FaseDue || t >= durata;
            }
            if (prova == GuastoFoto)
            {
                ok = fotoGuasto >= 7;
                messaggio = $"foto della missione 5: {Mathf.Min(fotoGuasto, 7)}/7";
                return ok || t >= durata;
            }
            if (prova == GuastoCrollo)
            {
                var crolli = Object.FindAnyObjectByType<CrolliPalazzoScena>();
                var danni = crolli != null ? crolli.Dannati : 0;
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.LucioSconfitto &&
                     danni > 0;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, salute {Salute(gestore)}, " +
                            $"tratti addosso {danni}";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            if (prova == GuastoTempo)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.TempoScaduto;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, obiettivo \"{gestore.TestoObiettivo}\"";
                return gestore.Stato != StatoMissione.InCorso || t >= durata;
            }
            var attesi = prova == GuastoTutto ? 3 : 0;
            AssertSalvataggio(gestore, attesi);
            ok = gestore.Stato == StatoMissione.Riuscita && gestore.Facoltativi.Compiuti.Count == attesi && s.SalvataggioOk;
            messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}, facoltativi " +
                        $"{gestore.Facoltativi.Compiuti.Count}/{missioneFacoltativi}, salvataggio " +
                        $"{s.SalvataggioOk} ({s.Salvataggio})";
            return gestore.Stato != StatoMissione.InCorso || t >= durata;
        }

        static int missioneFacoltativi;
        static bool lettoSalvataggio;

        static void AssertSalvataggio(GestoreMissione gestore, int attesi)
        {
            missioneFacoltativi = gestore.Avanzamento.Missione.Facoltativi.Count;
            if (lettoSalvataggio || gestore.Stato != StatoMissione.Riuscita) return;
            lettoSalvataggio = true;
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            var letto = file.Carica(out var dati) && dati != null && dati.MissioneId == IdGuasto;
            var presi = letto && dati.Facoltativi.TryGetValue(IdGuasto, out var elenco) ? elenco.Count : 0;
            s.SalvataggioOk = letto && presi == attesi;
            s.Salvataggio = file.Percorso;
            righe.Add($"t fine salvataggio: {s.SalvataggioOk} ({s.Salvataggio})");
        }

        static string Salute(GestoreMissione gestore)
        {
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            return lucio != null ? lucio.SaluteAttuale.ToString("0", CultureInfo.InvariantCulture) : "-";
        }
    }
}
