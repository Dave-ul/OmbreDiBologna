using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove in Play mode della missione 6 "Il banco di Torrani": furto dietro la tenda, facoltativo di Guarnaschi, canto di
    /// Bice che abbassa la notorietà, la via rumorosa con la fuga nella folla, salvataggio e foto.
    /// </summary>
    public static partial class ProvaMissione
    {
        const string TorraniFurtiva = "torrani-furtiva";
        const string TorraniRumorosa = "torrani-rumorosa";
        const string TorraniSconfitta = "torrani-sconfitta";
        const string TorraniSalvataggio = "torrani-salvataggio";
        const string PassaggioTorrani = "passaggio-torrani";
        const string TorraniFoto = "torrani-foto";
        const string IdTorrani = "il-banco-di-torrani";

        const int IndiceBiceTorrani = 0;
        const int IndiceMercatoTorrani = 1;
        const int IndiceLettereTorrani = 2;
        const int IndiceRitornoTorrani = 3;
        const int IndiceCantoTorrani = 4;
        const int IndiceNerinaTorrani = 5;
        /// <summary>Punti di partenza della prova: abbastanza perché il canto di Bice si veda (ne toglie 50).</summary>
        const float PuntiInizialiTorrani = 60f;
        /// <summary>Popolani vicini che fanno folla (il minimo del gioco è 3).</summary>
        const int PopolaniPerFolla = 4;
        const float RaggioFolla = 2.5f;
        /// <summary>Una figura ferma ogni due metri: sotto questa distanza dal banco le lettere si prendono da fuori.</summary>
        const float DistanzaMinimaDalBanco = 6f;
        /// <summary>Dentro i 3 m di <see cref="ConfigTorrani.RaggioParla"/>, con un margine per non restare sul filo.</summary>
        const float DistanzaBiceTorrani = 2.2f;
        /// <summary>Dentro i 2,5 m di <see cref="InterazioneFurto"/>, con un margine.</summary>
        const float RaggioFurtoTorrani = 1.5f;
        /// <summary>Secondi da restare davanti alla guardia prima che l'avvistamento sia chiaro.</summary>
        const float AttesaAvvistamento = 1.5f;
        const float AltezzaOcchiTorrani = 1.7f;
        const float AttesaFotoTorrani = 0.4f;
        const string NomeGuardiaGuarnaschi = "Guardia di Guarnaschi";
        const string NomeGuardiaBanco = "Guardia del banco";

        static LuogoMissione biceTorrani;
        static LuogoMissione cantoTorrani;
        static LuogoMissione mercatoTorrani;
        static LuogoMissione nerinaTorrani;
        static BersaglioGuardia guarnaschiTorrani;
        static InterazioneFurto lettereTorrani;
        static GameObject bancoTorrani;
        static Guardia guardiaBancoTorrani;
        static Vector3 nascondiglioTorrani;
        static bool preparatoTorrani;
        static bool guarnaschiUccisoTorrani;
        static bool vistoDalBancoTorrani;
        static bool avvisoVistoTorrani;
        static bool biceBloccataTorrani;
        static bool andatoABiceTorrani;
        static bool nellaFollaTorrani;
        static List<Vector3> postiVisibiliTorrani = new();
        static int indiceVisibileTorrani;
        static float tempoABiceTorrani = -1f;
        static float prossimoTastoTorrani;
        static float puntiPrimaDelCantoTorrani = -1f;
        static int indiceRipresoSalvataggioTorrani = -1;
        static bool salvatoTorrani;
        static int fotoTorrani;
        static bool orarioFotoTorrani;
        static bool sconfittaTorraniPronta;
        static float tempoFotoTorrani;

        static bool EUnaTorrani(string prova) =>
            prova is TorraniFurtiva or TorraniRumorosa or TorraniSconfitta or TorraniFoto;

        static bool EUnSalvataggioTorrani(string prova) => prova == TorraniSalvataggio;

        static bool EUnPassaggioTorrani(string prova) => prova == PassaggioTorrani;

        /// <summary>Riferimenti della missione 6 e punti di partenza; una volta per prova.</summary>
        static void PreparaTorrani(ControlloreLucio lucio)
        {
            if (preparatoTorrani) return;
            preparatoTorrani = true;
            mercatoTorrani = Luogo(MissioniDelGioco.MercatoDiMezzo);
            biceTorrani = Luogo(MissioniDelGioco.Bice);
            cantoTorrani = Luogo(MissioniDelGioco.CantoDiBice);
            nerinaTorrani = LuogoPiuVicino(MissioniDelGioco.Nerina,
                cantoTorrani != null ? cantoTorrani.Posizione : lucio.transform.position);
            guarnaschiTorrani = Object.FindObjectsByType<BersaglioGuardia>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.Id == MissioniDelGioco.SerAnselmo);
            lettereTorrani = Object.FindObjectsByType<InterazioneFurto>(FindObjectsSortMode.None).FirstOrDefault();
            bancoTorrani = GameObject.Find("Banco di Torrani");
            guardiaBancoTorrani = Guardia.Attive.FirstOrDefault(g => g != null && g.name == NomeGuardiaBanco);
            var nascondiglio = Object.FindObjectsByType<Nascondiglio>(FindObjectsSortMode.None)
                .Where(n => n.Tipo == TipoNascondiglio.Tenda)
                .OrderBy(n => bancoTorrani != null ? InPianta(n.transform.position, bancoTorrani.transform.position) : 0f)
                .FirstOrDefault();
            nascondiglioTorrani = nascondiglio != null
                ? new Vector3(nascondiglio.transform.position.x, 0f, nascondiglio.transform.position.z)
                : new Vector3(-1000f, 0f, -1000f);
            var notorieta = lucio.GetComponent<NotorietaLucio>();
            if (notorieta != null) notorieta.ImpostaPunti(PuntiInizialiTorrani);
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "missione 6: Bice {0}, canto {1}, mercato {2}, banco {3}, dietro il banco {4}, Guarnaschi {5}, lettere {6}, guardia del banco {7}",
                biceTorrani != null ? F(biceTorrani.Posizione) : "-", cantoTorrani != null ? F(cantoTorrani.Posizione) : "-",
                mercatoTorrani != null ? F(mercatoTorrani.Posizione) : "-",
                bancoTorrani != null ? F(bancoTorrani.transform.position) : "-", F(nascondiglioTorrani),
                guarnaschiTorrani != null ? F(guarnaschiTorrani.Posizione) : "-", lettereTorrani != null,
                guardiaBancoTorrani != null ? guardiaBancoTorrani.name : "-"));
        }

        static void AzzeraTorrani()
        {
            preparatoTorrani = false;
            guarnaschiUccisoTorrani = false;
            vistoDalBancoTorrani = false;
            postiVisibiliTorrani.Clear();
            indiceVisibileTorrani = 0;
            avvisoVistoTorrani = false;
            biceBloccataTorrani = false;
            andatoABiceTorrani = false;
            nellaFollaTorrani = false;
            tempoABiceTorrani = -1f;
            prossimoTastoTorrani = 0f;
            puntiPrimaDelCantoTorrani = -1f;
            indiceRipresoSalvataggioTorrani = -1;
            salvatoTorrani = false;
            fotoTorrani = 0;
            orarioFotoTorrani = false;
            sconfittaTorraniPronta = false;
            tempoFotoTorrani = 0f;
            biceTorrani = null;
            cantoTorrani = null;
            mercatoTorrani = null;
            nerinaTorrani = null;
            guarnaschiTorrani = null;
            lettereTorrani = null;
            bancoTorrani = null;
            guardiaBancoTorrani = null;
            s.TempoFoto = -1f;
        }

        /// <summary>Il dialogo della missione 6: E sulla figura che parla, poi E/1 per le battute.</summary>
        static void GuidaDialogoTorrani(float t, GestoreMissione gestore)
        {
            if (regista == null) return;
            if (!regista.InCorso)
            {
                if (gestore.IndiceObiettivo is IndiceBiceTorrani or IndiceNerinaTorrani && t >= s.ProssimoSalto)
                {
                    s.ProssimoSalto = t + PassoTraBattute;
                    premiE = true;
                }
                return;
            }
            var corrente = regista.Corrente;
            if (!corrente.HasValue) return;
            if (t < s.ProssimoSalto) return;
            s.ProssimoSalto = t + PassoTraBattute;
            if (corrente.Value.Scelte.Count > 0) premiUno = true;
            else premiE = true;
        }

        static void VaiDaBiceTorrani(ControlloreLucio lucio)
        {
            if (biceTorrani == null) return;
            var verso = bancoTorrani != null ? bancoTorrani.transform.position - biceTorrani.Posizione : Vector3.forward;
            verso.y = 0f;
            if (verso.sqrMagnitude < 1e-4f) verso = Vector3.forward;
            var piedi = biceTorrani.Posizione + verso.normalized * DistanzaBiceTorrani;
            Porta(lucio, new Vector3(piedi.x, biceTorrani.Posizione.y, piedi.z), Imbardata(piedi, biceTorrani.Posizione));
        }

        static void EseguiTorraniFurtiva(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaTorrani(lucio);
            GuidaDialogoTorrani(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case IndiceBiceTorrani:
                    VaiDaBiceTorrani(lucio);
                    return;
                case IndiceMercatoTorrani:
                    if (mercatoTorrani != null) Porta(lucio, mercatoTorrani.Posizione);
                    return;
                case IndiceLettereTorrani:
                    EseguiFurtoTorrani(t, lucio);
                    return;
                case IndiceRitornoTorrani:
                    VaiDaBiceTorrani(lucio);
                    return;
                case IndiceCantoTorrani:
                    if (puntiPrimaDelCantoTorrani < 0f)
                    {
                        var notorieta = lucio.GetComponent<NotorietaLucio>();
                        puntiPrimaDelCantoTorrani = notorieta != null ? notorieta.Punti : 0f;
                    }
                    if (cantoTorrani != null)
                        Porta(lucio, cantoTorrani.Posizione, Imbardata(lucio.transform.position, cantoTorrani.Posizione));
                    return;
                default:
                    if (nerinaTorrani != null)
                        Porta(lucio, nerinaTorrani.Posizione, Imbardata(lucio.transform.position, nerinaTorrani.Posizione));
                    return;
            }
        }

        /// <summary>Prima Guarnaschi (facoltativo), poi il furto dietro il banco: ci si accovaccia nella tenda.</summary>
        static void EseguiFurtoTorrani(float t, ControlloreLucio lucio)
        {
            if (!guarnaschiUccisoTorrani)
            {
                guarnaschiUccisoTorrani = AttaccaGuardia(t, lucio, NomeGuardiaGuarnaschi) &&
                                          (guarnaschiTorrani == null || !guarnaschiTorrani.Vivo);
                return;
            }
            // L'attacco silenzioso tiene Lucio fermo finché la sequenza non finisce: solo dopo lo si sposta.
            if (lucio.InAttaccoFurtivo) return;
            if (InPianta(lucio.transform.position, nascondiglioTorrani) > 0.4f)
            {
                Porta(lucio, nascondiglioTorrani, Imbardata(nascondiglioTorrani, bancoTorrani != null
                    ? bancoTorrani.transform.position
                    : nascondiglioTorrani + Vector3.forward));
                return;
            }
            if (lucio.Copertura != Copertura.Tenda)
            {
                // Accovacciato dietro il piano la tenda lo copre; se un urto lo tira su, si riaccovaccia.
                if (t >= prossimoTastoTorrani)
                {
                    prossimoTastoTorrani = t + 0.5f;
                    premiAccovacciata = true;
                }
                return;
            }
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} dietro il banco, nascosto {1} copertura {2}", t, lucio.Nascosto, lucio.Copertura));
            PremiE(t);
        }

        /// <summary>La via rumorosa: ruba visto dalla guardia, porta le lettere a Bice inseguito, poi si perde nella folla.</summary>
        static void EseguiTorraniRumorosa(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaTorrani(lucio);
            GuidaDialogoTorrani(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case IndiceBiceTorrani:
                    VaiDaBiceTorrani(lucio);
                    return;
                case IndiceMercatoTorrani:
                    if (mercatoTorrani != null) Porta(lucio, mercatoTorrani.Posizione);
                    return;
                case IndiceLettereTorrani:
                    if (!vistoDalBancoTorrani)
                    {
                        if (guardiaBancoTorrani == null) return;
                        if (postiVisibiliTorrani.Count == 0) postiVisibiliTorrani = PostiVisibiliTorrani(guardiaBancoTorrani);
                        if (postiVisibiliTorrani.Count == 0) return;
                        // In mezzo alla folla non lo vedono: si prova il posto in vista col minor numero di popolani attorno.
                        var scelto = postiVisibiliTorrani[Mathf.Min(indiceVisibileTorrani, postiVisibiliTorrani.Count - 1)];
                        Porta(lucio, scelto, Imbardata(scelto, guardiaBancoTorrani.transform.position));
                        if (t >= prossimoTastoTorrani)
                        {
                            prossimoTastoTorrani = t + 0.5f;
                            vistoDalBancoTorrani = CacciaInCorso();
                            if (!vistoDalBancoTorrani) indiceVisibileTorrani++;
                        }
                        if (t >= AttesaAvvistamento && !vistoDalBancoTorrani) vistoDalBancoTorrani = CacciaInCorso();
                        return;
                    }
                    // Visto, va a prendere le lettere e le ruba: da lì in poi è inseguito.
                    if (lettereTorrani == null) return;
                    if (InPianta(lucio.transform.position, lettereTorrani.transform.position) > RaggioFurtoTorrani)
                    {
                        Porta(lucio, lettereTorrani.transform.position,
                            Imbardata(lucio.transform.position, lettereTorrani.transform.position));
                        return;
                    }
                    PremiE(t);
                    return;
                case IndiceRitornoTorrani:
                    EseguiFugaNellaFollaTorrani(t, lucio, gestore);
                    return;
                case IndiceCantoTorrani:
                    if (cantoTorrani != null)
                        Porta(lucio, cantoTorrani.Posizione, Imbardata(lucio.transform.position, cantoTorrani.Posizione));
                    return;
                default:
                    if (nerinaTorrani != null)
                        Porta(lucio, nerinaTorrani.Posizione, Imbardata(lucio.transform.position, nerinaTorrani.Posizione));
                    return;
            }
        }

        /// <summary>Con le guardie addosso Bice non conta: si scappa nella folla finché non smettono di inseguire.</summary>
        static void EseguiFugaNellaFollaTorrani(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (gestore.TestoObiettivo == TestoMissione.SeminaGliInseguitori) avvisoVistoTorrani = true;
            if (!andatoABiceTorrani && biceTorrani != null)
            {
                andatoABiceTorrani = true;
                tempoABiceTorrani = t;
                VaiDaBiceTorrani(lucio);
                return;
            }
            if (andatoABiceTorrani && !biceBloccataTorrani && gestore.IndiceObiettivo == IndiceRitornoTorrani &&
                tempoABiceTorrani >= 0f && t - tempoABiceTorrani >= 1f)
            {
                biceBloccataTorrani = true;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} a Bice con le guardie addosso: l'obiettivo resta {1}", t, gestore.IndiceObiettivo));
            }
            var gruppo = GruppoPiuVicino(lucio.transform.position);
            if (gruppo != null)
            {
                Porta(lucio, gruppo.transform.position);
                nellaFollaTorrani = true;
            }
            if (!nellaFollaTorrani) return;
            var mondo = gestore.LeggiMondo();
            if (mondo.GuardieInseguono > 0) return;
            VaiDaBiceTorrani(lucio);
        }

        /// <summary>Il punto a una certa distanza davanti a un soggetto con meno persone tra la telecamera e lui.</summary>
        static Vector3 PostoCameraTorrani(Vector3 centro, Vector3 avanti, float distanza)
        {
            var persone = Object.FindObjectsByType<Popolano>(FindObjectsSortMode.None)
                .Select(p => p.transform.position)
                .Concat(Guardia.Attive.Where(g => g != null).Select(g => g.transform.position)).ToArray();
            var migliore = centro + avanti * distanza;
            var massima = -1f;
            foreach (var scarto in new[] { 0f, -10f, 10f, -20f, 20f, -30f, 30f })
            {
                var direzione = Quaternion.Euler(0f, scarto, 0f) * avanti;
                var posto = centro + direzione * distanza;
                var minima = persone.Length == 0 ? 99f : persone.Min(p => InPianta(p, posto));
                if (minima <= massima) continue;
                massima = minima;
                migliore = posto;
            }
            return migliore;
        }

        /// <summary>I posti davanti alla guardia, in ordine di quanti popolani ci stanno attorno: il primo è il più scoperto.</summary>
        static List<Vector3> PostiVisibiliTorrani(Guardia guardia)
        {
            var avanti = guardia.transform.forward;
            avanti.y = 0f;
            if (avanti.sqrMagnitude < 1e-4f) avanti = Vector3.forward;
            avanti.Normalize();
            var destra = new Vector3(avanti.z, 0f, -avanti.x);
            var popolani = Object.FindObjectsByType<Popolano>(FindObjectsSortMode.None)
                .Select(p => p.transform.position).ToArray();
            var posti = new List<(Vector3 Posto, int Vicini)>();
            for (var distanza = 3f; distanza <= 6f; distanza += 1f)
                for (var lato = -4f; lato <= 4f; lato += 1f)
                {
                    var posto = guardia.transform.position + avanti * distanza + destra * lato;
                    posto.y = 0f;
                    posti.Add((posto, popolani.Count(p => InPianta(p, posto) < RaggioFolla)));
                }
            return posti.OrderBy(p => p.Vicini).Select(p => p.Posto).ToList();
        }

        static GruppoFolla GruppoPiuVicino(Vector3 punto) =>
            Object.FindObjectsByType<GruppoFolla>(FindObjectsSortMode.None)
                .OrderBy(g => InPianta(g.transform.position, punto)).FirstOrDefault();

        static void EseguiTorraniSconfitta(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaTorrani(lucio);
            GuidaDialogoTorrani(t, gestore);
            if (gestore.IndiceObiettivo == IndiceBiceTorrani)
            {
                VaiDaBiceTorrani(lucio);
                return;
            }
            if (!sconfittaTorraniPronta)
            {
                sconfittaTorraniPronta = true;
                var guardia = Guardia.Attive.Where(g => g != null)
                    .OrderBy(g => InPianta(g.transform.position, lucio.transform.position)).FirstOrDefault();
                if (guardia == null) return;
                var posti = PostiVisibiliTorrani(guardia);
                var piedi = posti.Count > 0 ? posti[0] : guardia.transform.position;
                Porta(lucio, piedi, Imbardata(piedi, guardia.transform.position));
                foreach (var g in Guardia.Attive)
                    if (g != null && InPianta(g.transform.position, guardia.transform.position) < 30f)
                        g.Richiama(lucio.transform.position);
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} allo scoperto davanti a {1}", t, guardia.name));
            }
        }

        static void EseguiTorraniSalvataggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (SessionState.GetInt(ChiaveFase, 0) == 2)
            {
                PreparaTorrani(lucio);
                if (indiceRipresoSalvataggioTorrani < 0)
                {
                    indiceRipresoSalvataggioTorrani = gestore.IndiceObiettivo;
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} ripresa dal salvataggio all'obiettivo {1} (\"{2}\")", t, gestore.IndiceObiettivo,
                        gestore.TestoObiettivo));
                }
                EseguiTorraniFurtiva(t, lucio, gestore);
                return;
            }
            EseguiTorraniFurtiva(t, lucio, gestore);
            if (gestore.IndiceObiettivo != IndiceCantoTorrani || salvatoTorrani) return;
            salvatoTorrani = true;
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            var letto = file.Carica(out var dati);
            var ok = letto && dati != null && dati.MissioneId == IdTorrani && dati.IndiceObiettivo == IndiceCantoTorrani;
            SessionState.SetBool(ChiaveSalvataggioOk, ok);
            SessionState.SetString(ChiaveSalvataggioLetto,
                letto ? $"id {dati.MissioneId} indice {dati.IndiceObiettivo} in {file.Percorso}" : $"assente in {file.Percorso}");
            SessionState.SetInt(ChiaveFase, 2);
            righe.Add($"t {t:0.00} salvataggio prima del canto: {SessionState.GetString(ChiaveSalvataggioLetto, string.Empty)}");
            ConcludiFase($"salvataggio a indice {IndiceCantoTorrani}", ok);
        }

        /// <summary>La missione 5 si chiude e la scena ricaricata deve partire dalla 6 alle 10.</summary>
        static void EseguiTorraniPassaggio(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (SessionState.GetInt(ChiaveFase, 0) == 2)
            {
                // La fase due nasce con FaseDue già vero: si registra quando la scena ricaricata parte davvero dalla 6.
                if (!string.IsNullOrEmpty(s.IdRipreso)) return;
                var avvio = Object.FindAnyObjectByType<AvvioMissione>();
                var ciclo = Object.FindAnyObjectByType<CicloGiornoNotte>();
                // L'identificativo dell'oggetto può essere riusato dopo la ricarica della scena: conta la missione avviata.
                if (avvio == null || ciclo == null || avvio.Id != IdTorrani) return;
                s.FaseDue = true;
                s.IdRipreso = avvio.Id;
                s.OraRipresa = ciclo.Ora;
                var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                    AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
                s.SalvataggioOk = file.Carica(out var dati) && dati != null && dati.MissioneId == IdTorrani &&
                                  dati.IndiceObiettivo <= 1;
                s.Salvataggio = file.Percorso;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} dopo il passaggio: id {1}, ora {2:0.0}, salvataggio {3}", t, s.IdRipreso, s.OraRipresa,
                    s.Salvataggio));
                return;
            }
            EseguiGuastoConFacoltativi(t, lucio, gestore, true);
            if (gestore.Stato != StatoMissione.Riuscita || SessionState.GetInt(ChiaveFase, 0) == 2) return;
            s.AvvioIniziale = Object.FindAnyObjectByType<AvvioMissione>()?.GetInstanceID() ?? 0;
            SessionState.SetInt(ChiaveFase, 2);
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} missione 5 riuscita: aspetto il passaggio", t));
        }

        static void EseguiTorraniFoto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaTorrani(lucio);
            if (!orarioFotoTorrani)
            {
                // Le 10 del 15 giugno 1510: la statua di Giulio II è in facciata e il sole è alto.
                var ciclo = Object.FindAnyObjectByType<CicloGiornoNotte>();
                if (ciclo != null) ciclo.PortaAllOra(10f, true);
                orarioFotoTorrani = true;
            }
            if (t - tempoFotoTorrani < AttesaFotoTorrani || fotoTorrani >= 7) return;
            tempoFotoTorrani = t;
            var bice = biceTorrani != null ? biceTorrani.Posizione : lucio.transform.position;
            var banco = bancoTorrani != null ? bancoTorrani.transform.position : bice;
            var mercato = mercatoTorrani != null ? mercatoTorrani.Posizione : banco;
            var nerina = nerinaTorrani != null ? nerinaTorrani.Posizione : bice + Vector3.up * 10f;
            var sanPetronio = GameObject.Find("San Petronio");
            var facciata = sanPetronio != null ? sanPetronio.transform.position : bice + Vector3.back * 20f;
            var versoPiazza = bice - new Vector3(facciata.x, 0f, facciata.z);
            if (versoPiazza.sqrMagnitude < 1e-4f) versoPiazza = Vector3.forward;
            versoPiazza.y = 0f;
            versoPiazza.Normalize();
            var via = banco - mercato;
            via.y = 0f;
            if (via.sqrMagnitude < 1e-4f) via = versoPiazza;
            via.Normalize();
            var lato = new Vector3(via.z, 0f, -via.x);
            // Contro il banco si guarda dalla strada: -via va dal banco verso il centro della via.
            var versoStrada = -via;
            switch (fotoTorrani)
            {
                case 0:
                    // Lucio accanto a Bice, la facciata e la statua sopra la Porta Magna dietro.
                    // Lucio accanto a Bice (non davanti): la statua sopra la Porta Magna resta in cima.
                    var accanto = bice + lato * 0.9f;
                    Porta(lucio, accanto, Imbardata(accanto, bice - versoPiazza * 4f));
                    FotoFuga("01-piazza-bice", bice + versoPiazza * 7f + lato * 2.5f + Vector3.up * 1.8f,
                        bice + Vector3.up * 3.8f);
                    break;
                case 1:
                    // Lucio esce dall'inquadratura del canto: le foto del mercato non lo vogliono addosso.
                    Porta(lucio, bice + versoPiazza * 25f);
                    FotoFuga("02-mercato-folla", mercato - via * 6f + Vector3.up * 8f, banco);
                    break;
                case 2:
                    // Sopra le teste dei popolani: le figure ferme sono alte e coprono la vista a altezza d'occhi.
                    FotoFuga("03-banco-tenda", banco + versoStrada * 4.5f + lato * 2.5f + Vector3.up * 2.8f,
                        banco + Vector3.up * 1.2f);
                    break;
                case 3:
                    if (guarnaschiTorrani == null) return;
                    var avantiGuardia = guarnaschiTorrani.transform.forward;
                    avantiGuardia.y = 0f;
                    if (avantiGuardia.sqrMagnitude < 1e-4f) avantiGuardia = versoStrada;
                    avantiGuardia.Normalize();
                    var occhi = PostoCameraTorrani(guarnaschiTorrani.Posizione, avantiGuardia, 5.5f);
                    FotoFuga("04-guarnaschi", occhi + Vector3.up * 4.5f, guarnaschiTorrani.Posizione + Vector3.up * 1.2f);
                    break;
                case 4:
                    // Dalla piazza verso il gradino: la chiesa resta dietro, la telecamera non entra nei muri.
                    // Bice sale sul gradino e canta al cerchio di popolani, con la facciata dietro.
                    if (cantoTorrani != null)
                    {
                        var canto = cantoTorrani.Posizione;
                        // Bice è il LuogoMissione del bersaglio: spostarlo è l'unico modo di farla salire sul gradino.
                        biceTorrani.transform.position = canto + Vector3.up * 0.2f;
                        var versoFolla = bice - canto;
                        versoFolla.y = 0f;
                        if (versoFolla.sqrMagnitude < 1e-4f) versoFolla = versoPiazza;
                        biceTorrani.transform.rotation = Quaternion.LookRotation(versoFolla.normalized, Vector3.up);
                        FotoFuga("05-canto", canto + versoPiazza * 8f + lato * 2f + Vector3.up * 2.8f,
                            canto + Vector3.up * 1.4f);
                        break;
                    }
                    FotoFuga("05-canto", bice + versoPiazza * 8f + lato * 2f + Vector3.up * 2.8f,
                        bice + Vector3.up * 1.4f);
                    break;
                case 5:
                    FotoFuga("06-nerina", nerina + lato * 4f - via * 2f + Vector3.up * 2.5f, nerina + Vector3.up * 1f);
                    break;
                default:
                    FotoFuga("07-dallalto", mercato + Vector3.up * 45f - via * 25f, banco);
                    break;
            }
            fotoTorrani++;
        }

        static bool SalvatoColFacoltativo()
        {
            var file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            if (!file.Carica(out var dati) || dati == null || dati.MissioneId != IdTorrani) return false;
            return dati.Facoltativi != null && dati.Facoltativi.TryGetValue(IdTorrani, out var presi) &&
                   presi != null && presi.Contains("guarnaschi");
        }

        static bool FineTorrani(string prova, float t, GestoreMissione gestore, out bool ok, out string messaggio)
        {
            ok = false;
            messaggio = "";
            if (prova == TorraniFurtiva)
            {
                var notorieta = Object.FindAnyObjectByType<NotorietaLucio>();
                var punti = notorieta != null ? notorieta.Punti : -1f;
                var sceso = puntiPrimaDelCantoTorrani >= 0f && punti < puntiPrimaDelCantoTorrani;
                var salvato = SalvatoColFacoltativo();
                ok = gestore.Stato == StatoMissione.Riuscita && guarnaschiUccisoTorrani && sceso && salvato;
                messaggio = $"missione {gestore.Stato}, Guarnaschi {guarnaschiUccisoTorrani}, notorietà {punti} " +
                            $"(prima del canto {puntiPrimaDelCantoTorrani}), salvata {salvato}";
                return gestore.Stato != StatoMissione.InCorso || t >= Programmi[prova].Durata;
            }
            if (prova == TorraniRumorosa)
            {
                ok = gestore.Stato == StatoMissione.Riuscita && vistoDalBancoTorrani && avvisoVistoTorrani &&
                     biceBloccataTorrani && nellaFollaTorrani;
                messaggio = $"missione {gestore.Stato}, visto {vistoDalBancoTorrani}, avviso {avvisoVistoTorrani}, " +
                            $"Bice bloccata {biceBloccataTorrani}, nella folla {nellaFollaTorrani}";
                return gestore.Stato != StatoMissione.InCorso || t >= Programmi[prova].Durata;
            }
            if (prova == TorraniSconfitta)
            {
                ok = gestore.Stato == StatoMissione.Fallita && gestore.Motivo == CondizioneFallimento.LucioSconfitto;
                messaggio = $"missione {gestore.Stato}, motivo {gestore.Motivo}";
                return gestore.Stato != StatoMissione.InCorso || t >= Programmi[prova].Durata;
            }
            if (prova == TorraniSalvataggio)
            {
                var notorieta = Object.FindAnyObjectByType<NotorietaLucio>();
                var punti = notorieta != null ? notorieta.Punti : -1f;
                var config = AssetGenerati.Configurazione<ConfigNotorieta>("ConfigNotorieta");
                var attesi = PuntiInizialiTorrani - config.RiduzioneCantastorie;
                var ripreso = SessionState.GetInt(ChiaveFase, 0) == 2 || indiceRipresoSalvataggioTorrani >= 0;
                ok = s.FaseDue && ripreso && indiceRipresoSalvataggioTorrani == IndiceCantoTorrani &&
                     gestore.Stato == StatoMissione.Riuscita && Mathf.Abs(punti - attesi) < 0.01f;
                messaggio = $"fase due {s.FaseDue}, ripreso all'obiettivo {indiceRipresoSalvataggioTorrani}, " +
                            $"missione {gestore.Stato}, notorietà {punti} (attesi {attesi})";
                return s.FaseDue && (gestore.Stato != StatoMissione.InCorso || t >= Programmi[prova].Durata) ||
                       t >= Programmi[prova].Durata;
            }
            if (prova == PassaggioTorrani)
            {
                var salvato = s.SalvataggioOk;
                ok = s.FaseDue && s.IdRipreso == IdTorrani && Mathf.Abs(s.OraRipresa - 10f) <= 0.1f && salvato;
                messaggio = $"dopo il passaggio id {s.IdRipreso}, ora {s.OraRipresa:0.0}, salvataggio {salvato} ({s.Salvataggio})";
                return !string.IsNullOrEmpty(s.IdRipreso) || t >= Programmi[prova].Durata;
            }
            ok = fotoTorrani >= 7;
            messaggio = $"foto fatte {fotoTorrani}/7";
            return ok || t >= Programmi[prova].Durata;
        }
    }
}
