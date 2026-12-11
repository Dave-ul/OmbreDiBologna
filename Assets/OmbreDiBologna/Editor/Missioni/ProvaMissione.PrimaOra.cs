using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La prova del passo 5.12 C, "prima ora di gioco": la missione 1 giocata da una partita nuova con lo stesso programma di
    /// missione-bando, ma con quattro secondi per guardarsi attorno. Scrive a ogni suggerimento mostrato il tempo, l'abilità e
    /// il testo (gli obiettivi li scrive <c>Registra</c>) e scatta otto foto: primo fotogramma, primo suggerimento, bordo del
    /// tetto, prima guardia vicina, bandi, pausa con i comandi, mappa e missione riuscita.
    /// </summary>
    public static partial class ProvaMissione
    {
        /// <summary>Secondi di gioco prima che parta il programma di missione-bando: il tempo di un giocatore nuovo.</summary>
        const float RitardoPrimaOra = 4f;
        const float DistanzaGuardiaVicina = 45f;
        const float DistanzaBandi = 8f;
        const int FotoPrimaOraAttese = 8;

        static bool fotoPrimoFotogramma;
        static bool fotoPrimoSuggerimento;
        static bool fotoBordoTetto;
        static bool fotoGuardia;
        static bool fotoBandi;
        static bool fotoComandi;
        static bool fotoMappa;
        static bool fotoRiuscita;
        static float attesaFotoSuggerimento = -1f;
        static float attesaFotoGuardia = -1f;
        static Guardia guardiaPerLaFoto;
        static int passoPausaPrimaOra = -1;
        static SchermateGioco schermatePrimaOra;
        static Abilita ultimaAbilitaPrimaOra = Abilita.Nessuna;
        static readonly List<string> suggerimentiPrimaOra = new();
        static bool pausaFatta;

        static void AzzeraPrimaOra()
        {
            fotoPrimoFotogramma = false;
            fotoPrimoSuggerimento = false;
            fotoBordoTetto = false;
            fotoGuardia = false;
            fotoBandi = false;
            fotoComandi = false;
            fotoMappa = false;
            fotoRiuscita = false;
            pausaFatta = false;
            attesaFotoSuggerimento = -1f;
            attesaFotoGuardia = -1f;
            guardiaPerLaFoto = null;
            passoPausaPrimaOra = -1;
            schermatePrimaOra = null;
            ultimaAbilitaPrimaOra = Abilita.Nessuna;
            suggerimentiPrimaOra.Clear();
        }

        static void EseguiPrimaOra(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            // La pausa ferma il tempo: i suoi passi si contano in fotogrammi, non in secondi di gioco.
            if (passoPausaPrimaOra >= 0)
            {
                EseguiPausaPrimaOra();
                return;
            }
            FotografaSeServe(t, lucio, gestore);
            LeggiSuggerimenti(t, lucio);
            if (gestore.Stato == StatoMissione.Riuscita)
            {
                if (!fotoRiuscita)
                {
                    fotoRiuscita = true;
                    FotoPrimaOra("08-missione-riuscita");
                    righe.Add($"t {t:0.00} missione riuscita, ultima foto presa");
                }
                return;
            }
            if (t < RitardoPrimaOra) return;
            EseguiBando(t - RitardoPrimaOra, lucio, gestore);
            if (!pausaFatta && fotoGuardia && fotoBandi && t >= 10f)
            {
                pausaFatta = true;
                passoPausaPrimaOra = 0;
                righe.Add($"t {t:0.00} pausa, comandi e mappa: la missione si ferma per le foto");
            }
        }

        static void FotografaSeServe(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (!fotoPrimoFotogramma && t >= 0.4f)
            {
                fotoPrimoFotogramma = true;
                FotoPrimaOra("01-primo-fotogramma");
            }
            if (!fotoBordoTetto && t >= 3.2f)
            {
                fotoBordoTetto = true;
                FotoPrimaOra("03-bordo-tetto");
            }
            if (!fotoGuardia && s.AiBandi && guardiaPerLaFoto == null)
            {
                // Le quattro ronde della missione restano in piazza, a oltre cento metri dai bandi: la soglia di
                // DistanzaGuardiaVicina non si raggiunge mai, quindi la foto si prende alla guardia più vicina e la riga
                // dice a che distanza era.
                guardiaPerLaFoto = Guardia.Attive
                    .Where(g => g != null && !g.Abbattuta)
                    .OrderBy(g => InPianta(g.transform.position, lucio.transform.position))
                    .FirstOrDefault();
                if (guardiaPerLaFoto != null)
                {
                    var distanza = InPianta(guardiaPerLaFoto.transform.position, lucio.transform.position);
                    OrientA(lucio, guardiaPerLaFoto.transform.position);
                    attesaFotoGuardia = t + 0.35f;
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} prima guardia in vista: {1} a {2:0.0} m (soglia {3:0.0}), vede {4:0.00}",
                        t, guardiaPerLaFoto.name, distanza, DistanzaGuardiaVicina, guardiaPerLaFoto.UltimaVisibilita));
                }
            }
            if (!fotoGuardia && attesaFotoGuardia >= 0f && t >= attesaFotoGuardia)
            {
                fotoGuardia = true;
                attesaFotoGuardia = -1f;
                FotoPrimaOra("04-prima-guardia");
            }
            if (fotoGuardia && !fotoBandi && bandi != null && s.AiBandi &&
                InPianta(lucio.transform.position, bandi.Posizione) <= DistanzaBandi)
            {
                fotoBandi = true;
                var interazione = Interazione.Disponibili
                    .Where(i => i != null && i.Distanza(lucio.transform.position) >= 0f)
                    .Select(i => i.name)
                    .ToArray();
                righe.Add($"t {t:0.00} ai bandi a {InPianta(lucio.transform.position, bandi.Posizione):0.0} m, " +
                          $"interazioni con E: {(interazione.Length > 0 ? string.Join(", ", interazione) : "nessuna")}");
                FotoPrimaOra("05-vicino-ai-bandi");
            }
        }

        static void LeggiSuggerimenti(float t, ControlloreLucio lucio)
        {
            var suggerimenti = lucio.GetComponent<SuggerimentiScena>();
            if (suggerimenti == null) return;
            var abilita = suggerimenti.Ultimo;
            if (abilita != ultimaAbilitaPrimaOra && abilita != Abilita.Nessuna)
            {
                ultimaAbilitaPrimaOra = abilita;
                var testo = suggerimenti.UltimoTesto;
                suggerimentiPrimaOra.Add($"{t:0.00} {abilita}: {testo}");
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} SUGGERIMENTO {1}: \"{2}\"", t, abilita, testo));
                attesaFotoSuggerimento = t + 0.3f;
            }
            if (!fotoPrimoSuggerimento && attesaFotoSuggerimento >= 0f && t >= attesaFotoSuggerimento)
            {
                fotoPrimoSuggerimento = true;
                attesaFotoSuggerimento = -1f;
                FotoPrimaOra("02-primo-suggerimento");
            }
        }

        /// <summary>Pausa, comandi e mappa: uno stato per fotogramma, la foto un passo dopo il cambio di stato.</summary>
        static void EseguiPausaPrimaOra()
        {
            if (schermatePrimaOra == null) schermatePrimaOra = Object.FindAnyObjectByType<SchermateGioco>();
            var passo = passoPausaPrimaOra++;
            switch (passo)
            {
                case 0:
                    if (schermatePrimaOra == null) break;
                    schermatePrimaOra.ApriPausa();
                    break;
                case 2:
                    if (schermatePrimaOra == null) break;
                    schermatePrimaOra.ApriComandi();
                    break;
                case 4:
                    if (schermatePrimaOra != null)
                        righe.Add($"pausa e comandi: schermata {schermatePrimaOra.Schermata}");
                    FotoPrimaOra("06-pausa-comandi");
                    fotoComandi = true;
                    break;
                case 5:
                    if (schermatePrimaOra == null) break;
                    schermatePrimaOra.Indietro();
                    break;
                case 7:
                    if (schermatePrimaOra == null) break;
                    schermatePrimaOra.ApriMappa();
                    break;
                case 9:
                    if (schermatePrimaOra != null)
                        righe.Add($"mappa aperta: schermata {schermatePrimaOra.Schermata}");
                    FotoPrimaOra("07-mappa");
                    fotoMappa = true;
                    break;
                case 10:
                    if (schermatePrimaOra == null) break;
                    schermatePrimaOra.Indietro();
                    break;
                case 12:
                    if (schermatePrimaOra == null) break;
                    schermatePrimaOra.Indietro();
                    break;
                case 13:
                    if (schermatePrimaOra != null)
                        righe.Add($"tornato in gioco: schermata {schermatePrimaOra.Schermata}");
                    if (schermatePrimaOra == null || schermatePrimaOra.Schermata != SchermataGioco.Gioco)
                        righe.Add("prima ora: la pausa non è tornata in gioco");
                    break;
                default:
                    if (passo > 13)
                    {
                        if (!fotoComandi) righe.Add("prima ora: la foto dei comandi manca");
                        if (!fotoMappa) righe.Add("prima ora: la foto della mappa manca");
                        passoPausaPrimaOra = -1;
                    }
                    break;
            }
        }

        static void FotoPrimaOra(string nome)
        {
            var cartella = ProvaGuardie.CartellaFotoProva;
            Directory.CreateDirectory(cartella);
            righe.Add(ProvaGuardie.FotografiaPannello(Path.Combine(cartella, nome + ".png")));
        }

        static int FotoPrimaOraFatte() =>
            new[] { fotoPrimoFotogramma, fotoPrimoSuggerimento, fotoBordoTetto, fotoGuardia, fotoBandi, fotoComandi, fotoMappa, fotoRiuscita }
                .Count(fatta => fatta);

        static bool PrimaOraFotoCompleta() => FotoPrimaOraFatte() == FotoPrimaOraAttese;

        static string PrimaOraRiepilogo() =>
            $"foto {FotoPrimaOraFatte()}/{FotoPrimaOraAttese}, suggerimenti {suggerimentiPrimaOra.Count}";
    }
}
