using System;
using System.IO;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il salvataggio su un file JSON: all'avvio lo legge e, se non torna, lo mette da parte come .rotto e riparte vuoto; a
    /// ogni salvataggio fonde i dati nuovi con quelli del file, così chi salva solo le scoperte non azzera soldi e scorte.
    /// In gioco il percorso è <see cref="PercorsoPredefinito"/>.
    /// </summary>
    public sealed class FileSalvataggio : ISalvataggio
    {
        public const string NomeFile = "salvataggio.json";

        readonly string percorso;
        readonly ConfigAttrezzi attrezzi;

        public FileSalvataggio(string percorso, ConfigAttrezzi attrezzi)
        {
            if (string.IsNullOrWhiteSpace(percorso)) throw new ArgumentException("manca il percorso", nameof(percorso));
            this.percorso = percorso;
            this.attrezzi = attrezzi != null ? attrezzi : throw new ArgumentNullException(nameof(attrezzi));
        }

        public static string PercorsoPredefinito => PercorsiDati.Salvataggio;

        public string Percorso => percorso;

        public bool Carica(out DatiSalvataggio dati)
        {
            dati = Leggi(out var migrato);
            if (dati == null) return false;
            if (migrato) FileJson.Scrivi(percorso, CodiceSalvataggio.Scrivi(dati));
            return true;
        }

        /// <summary>Legge e fonde con il file che c'è; un file rotto si mette da parte prima di scrivere.</summary>
        public void Salva(DatiSalvataggio dati)
        {
            if (dati == null) throw new ArgumentNullException(nameof(dati));
            var unito = CodiceSalvataggio.Unisci(Leggi(out _), dati);
            FileJson.Scrivi(percorso, CodiceSalvataggio.Scrivi(unito));
        }

        /// <summary>Mette da parte il salvataggio come .vecchio, per cominciare una nuova partita; falso se non ce n'era uno.</summary>
        public bool MettiDaParteVecchio() => FileJson.MettiDaParteVecchio(percorso) != null;

        /// <summary>I dati del file, null se non c'è o se è stato rifiutato (e messo da parte).</summary>
        DatiSalvataggio Leggi(out bool migrato)
        {
            migrato = false;
            var testo = FileJson.Leggi(percorso);
            if (testo == null) return null;
            var esito = CodiceSalvataggio.Leggi(testo, attrezzi);
            if (!esito.Riuscito)
            {
                MettiDaParte(esito.Motivo);
                return null;
            }
            migrato = esito.Stato == StatoCaricamento.Migrato;
            return esito.Dati;
        }

        void MettiDaParte(string motivo)
        {
            var rotto = FileJson.MettiDaParte(percorso);
            Debug.LogWarning($"{NomeFile} illeggibile in {percorso}: {motivo}. Spostato in {rotto}.");
        }
    }
}
