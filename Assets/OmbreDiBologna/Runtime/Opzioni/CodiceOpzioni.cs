using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le opzioni come testo JSON: scrittura e lettura validata come il salvataggio (JSON rotto o vuoto, versione mancante o
    /// fuori posto rifiutati; campi mancanti ai predefiniti; NaN ai predefiniti; valori fuori dai limiti riportati dentro).
    /// </summary>
    public static class CodiceOpzioni
    {
        const string CampoVersione = "Versione";
        const int VersioneMinima = 1;

        static readonly JsonSerializerSettings Scrittura = new() { Formatting = Formatting.Indented };

        public static string Scrivi(DatiOpzioni dati)
        {
            if (dati == null) throw new ArgumentNullException(nameof(dati));
            return JsonConvert.SerializeObject(dati, Scrittura);
        }

        public static EsitoCaricamento<DatiOpzioni> Leggi(string json, ConfigOpzioni config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (string.IsNullOrWhiteSpace(json)) return EsitoCaricamento<DatiOpzioni>.Rifiutato("il file è vuoto");
            int versione;
            try
            {
                if (JObject.Parse(json).Value<int?>(CampoVersione) is not { } trovata)
                    return EsitoCaricamento<DatiOpzioni>.Rifiutato("manca la versione");
                versione = trovata;
            }
            catch (Exception errore) when (errore is JsonException or FormatException or InvalidCastException)
            {
                return EsitoCaricamento<DatiOpzioni>.Rifiutato($"JSON non leggibile: {errore.Message}");
            }
            if (versione < VersioneMinima || versione > DatiOpzioni.VersioneAttuale)
                return EsitoCaricamento<DatiOpzioni>.Rifiutato(
                    $"versione {versione}: questo gioco legge dalla {VersioneMinima} alla {DatiOpzioni.VersioneAttuale}");
            var dati = DatiOpzioni.Predefinite(config);
            try
            {
                JsonConvert.PopulateObject(json, dati);
            }
            catch (Exception errore) when (errore is JsonException or FormatException or InvalidCastException)
            {
                return EsitoCaricamento<DatiOpzioni>.Rifiutato($"JSON non leggibile: {errore.Message}");
            }
            dati.Versione = DatiOpzioni.VersioneAttuale;
            RiportaNeiLimiti(dati, config);
            var note = versione < DatiOpzioni.VersioneAttuale ? $"versione {versione} migrata alla {DatiOpzioni.VersioneAttuale}" : "";
            var stato = versione < DatiOpzioni.VersioneAttuale ? StatoCaricamento.Migrato : StatoCaricamento.Ok;
            return EsitoCaricamento<DatiOpzioni>.Accettato(dati, stato, note);
        }

        /// <summary>NaN (e infiniti) tornano ai predefiniti; il resto si limita tra minimo e massimo della config.</summary>
        static void RiportaNeiLimiti(DatiOpzioni dati, ConfigOpzioni config)
        {
            dati.Sensibilita = NeiLimiti(dati.Sensibilita, config.SensibilitaMinima, config.SensibilitaMassima,
                config.SensibilitaPredefinita);
            dati.Volume = NeiLimiti(dati.Volume, config.VolumeMinimo, config.VolumeMassimo, config.VolumePredefinito);
            dati.DimensioneTesti = NeiLimiti(dati.DimensioneTesti, config.DimensioneTestiMinima,
                config.DimensioneTestiMassima, config.DimensioneTestiPredefinita);
        }

        static float NeiLimiti(float valore, float minimo, float massimo, float predefinito) =>
            float.IsNaN(valore) ? predefinito : Mathf.Clamp(valore, minimo, massimo);
    }
}
