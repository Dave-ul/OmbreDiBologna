using System;
using System.IO;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le opzioni su un file JSON loro, separato dal salvataggio: se il file non torna si mette da parte come .rotto e si
    /// riparte dai predefiniti della config, senza toccare i progressi.
    /// </summary>
    public sealed class FileOpzioni
    {
        public const string NomeFile = "opzioni.json";

        readonly string percorso;
        readonly ConfigOpzioni config;

        public FileOpzioni(string percorso, ConfigOpzioni config)
        {
            if (string.IsNullOrWhiteSpace(percorso)) throw new ArgumentException("manca il percorso", nameof(percorso));
            this.percorso = percorso;
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        public static string PercorsoPredefinito => PercorsiDati.Opzioni;

        public string Percorso => percorso;

        public bool Carica(out DatiOpzioni dati)
        {
            dati = null;
            var testo = FileJson.Leggi(percorso);
            if (testo == null) return false;
            var esito = CodiceOpzioni.Leggi(testo, config);
            if (!esito.Riuscito)
            {
                MettiDaParte(esito.Motivo);
                return false;
            }
            dati = esito.Dati;
            return true;
        }

        public void Salva(DatiOpzioni dati)
        {
            if (dati == null) throw new ArgumentNullException(nameof(dati));
            FileJson.Scrivi(percorso, CodiceOpzioni.Scrivi(dati));
        }

        void MettiDaParte(string motivo)
        {
            var rotto = FileJson.MettiDaParte(percorso);
            Debug.LogWarning($"{NomeFile} illeggibile in {percorso}: {motivo}. Spostato in {rotto}.");
        }
    }
}
