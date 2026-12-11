using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il conto di Nerina: valuta i momenti di una missione sui fatti accaduti, somma le missioni salvate, dà il giudizio con
    /// le soglie di <see cref="ConfigConto"/> e sceglie la battuta della missione. Tutto puro, senza scena.
    /// </summary>
    public static class ContoNerina
    {
        /// <summary>
        /// I valori dei momenti della missione e il loro totale. Una scelta o un facoltativo valgono il peso solo se presi; il
        /// senza-caccia vale il peso se nessuna guardia è stata in caccia durante quell'obiettivo, meno il peso se sì; il
        /// solo-bersaglio vale il peso se non è caduta nessun'altra guardia, meno il peso se ne è caduta qualcuna.
        /// </summary>
        public static ValutazioneMissione Valuta(RegoleConto regole, string idMissione, FattiMissione fatti)
        {
            var regola = regole?.Di(idMissione);
            if (regola == null) return null;
            fatti ??= new FattiMissione();
            var valori = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var momento in regola.Momenti ?? new List<MomentoConto>())
            {
                if (momento == null || string.IsNullOrWhiteSpace(momento.Id)) continue;
                valori[momento.Id.Trim()] = Valore(momento, fatti);
            }
            return new ValutazioneMissione(regola.Missione, valori);
        }

        static int Valore(MomentoConto momento, FattiMissione fatti) => momento.Tipo switch
        {
            TipoMomento.Scelta => fatti.NodoRaggiunto(momento.Dialogo, momento.Nodo) ? momento.Peso : 0,
            TipoMomento.Facoltativo => fatti.FacoltativoPreso(momento.Facoltativo) ? momento.Peso : 0,
            TipoMomento.SenzaCaccia => fatti.ObiettivoConCaccia(momento.IndiceObiettivo) ? -momento.Peso : momento.Peso,
            TipoMomento.SoloBersaglio => fatti.GuardieAbbattuteNonBersaglio == 0 ? momento.Peso : -momento.Peso,
            _ => 0,
        };

        /// <summary>Il totale di tutte le missioni salvate nel conto; zero senza salvataggio o conto.</summary>
        public static int Totale(DatiSalvataggio dati)
        {
            if (dati?.Conto == null) return 0;
            var totale = 0;
            foreach (var missione in dati.Conto.Values)
            {
                if (missione == null) continue;
                foreach (var valore in missione.Values) totale += valore;
            }
            return totale;
        }

        /// <summary>
        /// Il conto che si può ricavare dai facoltativi di un salvataggio: solo i momenti facoltativo presi, con il loro peso.
        /// Lo usa la migrazione dalla versione 4, dove il conto non c'era.
        /// </summary>
        public static Dictionary<string, Dictionary<string, int>> DaFacoltativi(RegoleConto regole, DatiSalvataggio dati)
        {
            var conto = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
            if (regole?.Missioni == null || dati?.Facoltativi == null) return conto;
            foreach (var coppia in dati.Facoltativi)
            {
                var regola = regole.Di(coppia.Key);
                if (regola?.Momenti == null || coppia.Value == null) continue;
                foreach (var momento in regola.Momenti)
                {
                    if (momento == null || momento.Tipo != TipoMomento.Facoltativo) continue;
                    if (string.IsNullOrWhiteSpace(momento.Id) || string.IsNullOrWhiteSpace(momento.Facoltativo)) continue;
                    var preso = false;
                    foreach (var id in coppia.Value)
                        if (string.Equals(id?.Trim(), momento.Facoltativo.Trim(), StringComparison.Ordinal))
                        {
                            preso = true;
                            break;
                        }
                    if (!preso) continue;
                    if (!conto.TryGetValue(regola.Missione, out var valori))
                    {
                        valori = new Dictionary<string, int>(StringComparer.Ordinal);
                        conto[regola.Missione] = valori;
                    }
                    valori[momento.Id.Trim()] = momento.Peso;
                }
            }
            return conto;
        }

        /// <summary>Il giudizio con le soglie della config: alto dalla soglia alta in su, basso fino alla bassa, altrimenti pari.</summary>
        public static Giudizio Giudizio(int valore, ConfigConto config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (valore >= config.SogliaAlto) return OmbreDiBologna.Giudizio.Alto;
            if (valore <= config.SogliaBasso) return OmbreDiBologna.Giudizio.Basso;
            return OmbreDiBologna.Giudizio.Pari;
        }

        /// <summary>
        /// Quanto resta la battuta del conto a missione riuscita: almeno quanto il messaggio di riuscita, così il
        /// ricaricamento della scena non la taglia.
        /// </summary>
        public static float DurataDopoRiuscita(ConfigConto config, float durataMessaggio) =>
            Math.Max(config != null ? config.DurataBattutaConto : 0f, durataMessaggio);

        /// <summary>La battuta di Nerina per quella missione: alto, pari o basso secondo le soglie dei momenti; null se non c'è.</summary>
        public static string BattutaDopo(RegoleConto regole, string idMissione, int valore, ConfigConto config)
        {
            var regola = regole?.Di(idMissione);
            if (regola?.Battute == null) return null;
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (valore >= config.SogliaMomentoAlto) return regola.Battute.Alto;
            if (valore <= config.SogliaMomentoBasso) return regola.Battute.Basso;
            return regola.Battute.Pari;
        }
    }
}
