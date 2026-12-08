using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il salvataggio come testo JSON: scrittura, lettura validata (versione, nomi, soldi, scorte, notorietà) e fusione di due
    /// salvataggi, così chi salva solo le scoperte non azzera soldi e scorte.
    /// </summary>
    public static class CodiceSalvataggio
    {
        const string CampoVersione = "Versione";
        const int VersioneMinima = 1;

        static readonly JsonSerializerSettings Scrittura = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        public static string Scrivi(DatiSalvataggio dati)
        {
            if (dati == null) throw new ArgumentNullException(nameof(dati));
            return JsonConvert.SerializeObject(dati, Scrittura);
        }

        /// <summary>
        /// Legge un salvataggio: JSON rotto, vuoto, senza versione, di versione futura o troppo vecchia viene rifiutato con il
        /// motivo; la versione 1 si migra alla 2 (senza progressi); nomi nulli, vuoti o doppi si scartano; soldi, scorte e
        /// notorietà si riportano nei limiti della config.
        /// </summary>
        public static EsitoCaricamento<DatiSalvataggio> Leggi(string json, ConfigAttrezzi attrezzi)
        {
            if (attrezzi == null) throw new ArgumentNullException(nameof(attrezzi));
            if (string.IsNullOrWhiteSpace(json)) return EsitoCaricamento<DatiSalvataggio>.Rifiutato("il file è vuoto");
            JObject radice;
            int versione;
            try
            {
                radice = JObject.Parse(json);
                if (radice.Value<int?>(CampoVersione) is not { } trovata)
                    return EsitoCaricamento<DatiSalvataggio>.Rifiutato("manca la versione");
                versione = trovata;
            }
            catch (Exception errore) when (errore is JsonException or FormatException or InvalidCastException)
            {
                return EsitoCaricamento<DatiSalvataggio>.Rifiutato($"JSON non leggibile: {errore.Message}");
            }
            if (versione < VersioneMinima || versione > DatiSalvataggio.VersioneAttuale)
                return EsitoCaricamento<DatiSalvataggio>.Rifiutato(
                    $"versione {versione}: questo gioco legge dalla {VersioneMinima} alla {DatiSalvataggio.VersioneAttuale}");
            DatiSalvataggio dati;
            try
            {
                dati = radice.ToObject<DatiSalvataggio>();
            }
            catch (Exception errore) when (errore is JsonException or FormatException or InvalidCastException)
            {
                return EsitoCaricamento<DatiSalvataggio>.Rifiutato($"JSON non leggibile: {errore.Message}");
            }
            if (dati == null) return EsitoCaricamento<DatiSalvataggio>.Rifiutato("il file è vuoto");
            dati.Versione = DatiSalvataggio.VersioneAttuale;
            var scartati = 0;
            dati.TorriScoperte = Pulisci(dati.TorriScoperte, ref scartati);
            dati.PuntiScoperti = Pulisci(dati.PuntiScoperti, ref scartati);
            RipulisciMissione(dati);
            RipulisciFacoltativi(dati, ref scartati);
            if (dati.Progressi != null) RiportaNeiLimiti(dati.Progressi, attrezzi);
            var note = new List<string>();
            if (versione < DatiSalvataggio.VersioneAttuale)
                note.Add($"versione {versione} migrata alla {DatiSalvataggio.VersioneAttuale}");
            if (scartati > 0) note.Add($"{scartati} nomi scartati");
            var stato = versione < DatiSalvataggio.VersioneAttuale ? StatoCaricamento.Migrato : StatoCaricamento.Ok;
            return EsitoCaricamento<DatiSalvataggio>.Accettato(dati, stato, string.Join("; ", note));
        }

        /// <summary>
        /// Unisce due salvataggi: le scoperte si sommano, i progressi sono quelli nuovi se li dichiarano, altrimenti quelli
        /// già salvati. Così <see cref="MappaCitta.Registra"/> non azzera soldi e scorte.
        /// </summary>
        public static DatiSalvataggio Unisci(DatiSalvataggio salvato, DatiSalvataggio nuovi)
        {
            if (nuovi == null) throw new ArgumentNullException(nameof(nuovi));
            return new DatiSalvataggio
            {
                Versione = DatiSalvataggio.VersioneAttuale,
                TorriScoperte = Unione(salvato?.TorriScoperte, nuovi.TorriScoperte),
                PuntiScoperti = Unione(salvato?.PuntiScoperti, nuovi.PuntiScoperti),
                MissioneId = MissioneUnita(salvato, nuovi),
                IndiceObiettivo = ObiettivoUnito(salvato, nuovi),
                Progressi = (nuovi.Progressi ?? salvato?.Progressi)?.Copia(),
                Facoltativi = FacoltativiUniti(salvato?.Facoltativi, nuovi.Facoltativi),
            };
        }

        /// <summary>
        /// I facoltativi delle due partite si sommano missione per missione: chi salva solo l'indice non cancella quelli
        /// già presi prima del checkpoint.
        /// </summary>
        static Dictionary<string, List<string>> FacoltativiUniti(Dictionary<string, List<string>> salvati,
            Dictionary<string, List<string>> nuovi)
        {
            var uniti = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var fonte in new[] { salvati, nuovi })
            {
                if (fonte == null) continue;
                foreach (var coppia in fonte)
                {
                    var missione = coppia.Key?.Trim();
                    if (string.IsNullOrEmpty(missione)) continue;
                    if (!uniti.TryGetValue(missione, out var lista))
                    {
                        lista = new List<string>();
                        uniti[missione] = lista;
                    }
                    foreach (var id in coppia.Value ?? new List<string>())
                    {
                        var pulito = id?.Trim();
                        if (string.IsNullOrEmpty(pulito) || lista.Contains(pulito)) continue;
                        lista.Add(pulito);
                    }
                }
            }
            return uniti;
        }

        /// <summary>Missioni senza id, id vuoti o doppi si scartano: lo stesso stato dà sempre lo stesso file.</summary>
        static void RipulisciFacoltativi(DatiSalvataggio dati, ref int scartati)
        {
            var puliti = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            if (dati.Facoltativi == null)
            {
                dati.Facoltativi = puliti;
                return;
            }
            foreach (var coppia in dati.Facoltativi)
            {
                var missione = coppia.Key?.Trim();
                if (string.IsNullOrEmpty(missione))
                {
                    scartati++;
                    continue;
                }
                if (!puliti.TryGetValue(missione, out var lista))
                {
                    lista = new List<string>();
                    puliti[missione] = lista;
                }
                foreach (var id in coppia.Value ?? new List<string>())
                {
                    var pulito = id?.Trim();
                    if (string.IsNullOrEmpty(pulito) || lista.Contains(pulito))
                    {
                        scartati++;
                        continue;
                    }
                    lista.Add(pulito);
                }
            }
            dati.Facoltativi = puliti;
        }

        /// <summary>Chi salva solo le scoperte non tocca la missione; chi ne dichiara una la sostituisce.</summary>
        static string MissioneUnita(DatiSalvataggio salvato, DatiSalvataggio nuovi) =>
            string.IsNullOrWhiteSpace(nuovi.MissioneId) ? salvato?.MissioneId?.Trim() ?? "" : nuovi.MissioneId.Trim();

        static int ObiettivoUnito(DatiSalvataggio salvato, DatiSalvataggio nuovi)
        {
            if (string.IsNullOrWhiteSpace(nuovi.MissioneId)) return salvato?.IndiceObiettivo ?? 0;
            return nuovi.IndiceObiettivo;
        }

        /// <summary>I nomi in ordine alfabetico, senza doppi: lo stesso stato dà sempre lo stesso file.</summary>
        static List<string> Unione(IEnumerable<string> primo, IEnumerable<string> secondo)
        {
            var visti = new HashSet<string>(StringComparer.Ordinal);
            foreach (var nome in (primo ?? Enumerable.Empty<string>()).Concat(secondo ?? Enumerable.Empty<string>()))
                if (!string.IsNullOrWhiteSpace(nome)) visti.Add(nome.Trim());
            return visti.OrderBy(n => n, StringComparer.Ordinal).ToList();
        }

        /// <summary>L'id si ripulisce dagli spazi; senza missione l'indice torna a zero e non è mai negativo.</summary>
        static void RipulisciMissione(DatiSalvataggio dati)
        {
            dati.MissioneId = string.IsNullOrWhiteSpace(dati.MissioneId) ? "" : dati.MissioneId.Trim();
            if (dati.MissioneId.Length == 0) dati.IndiceObiettivo = 0;
            else if (dati.IndiceObiettivo < 0) dati.IndiceObiettivo = 0;
        }

        static List<string> Pulisci(IEnumerable<string> nomi, ref int scartati)
        {
            var visti = new HashSet<string>(StringComparer.Ordinal);
            var tenuti = new List<string>();
            foreach (var nome in nomi ?? Enumerable.Empty<string>())
            {
                var pulito = nome?.Trim();
                if (string.IsNullOrEmpty(pulito) || !visti.Add(pulito))
                {
                    scartati++;
                    continue;
                }
                tenuti.Add(pulito);
            }
            return tenuti;
        }

        /// <summary>Soldi mai negativi, scorte tra zero e i massimi della config (quelle che mancano partono dalle iniziali).</summary>
        static void RiportaNeiLimiti(ProgressiPartita progressi, ConfigAttrezzi attrezzi)
        {
            progressi.Soldi = Math.Max(0, progressi.Soldi);
            var scorte = new Dictionary<TipoAttrezzo, int>();
            foreach (var tipo in TipiAttrezzo.Tutti)
            {
                var parametri = attrezzi.Parametri(tipo);
                scorte[tipo] = parametri.Iniziali;
                if (progressi.Scorte != null && progressi.Scorte.TryGetValue(tipo, out var quanti))
                    scorte[tipo] = Mathf.Clamp(quanti, 0, parametri.Massimi);
            }
            progressi.Scorte = scorte;
            progressi.PuntiNotorieta = float.IsNaN(progressi.PuntiNotorieta) ? 0f : Mathf.Max(0f, progressi.PuntiNotorieta);
        }
    }
}
