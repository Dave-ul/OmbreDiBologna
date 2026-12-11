using System;
using System.IO;
using System.Text.RegularExpressions;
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
        readonly RegoleConto regole;

        /// <summary>Con le regole del conto la migrazione dalla versione 4 ricava i momenti facoltativo del Guasto.</summary>
        public FileSalvataggio(string percorso, ConfigAttrezzi attrezzi, RegoleConto regole = null)
        {
            if (string.IsNullOrWhiteSpace(percorso)) throw new ArgumentException("manca il percorso", nameof(percorso));
            this.percorso = percorso;
            this.attrezzi = attrezzi != null ? attrezzi : throw new ArgumentNullException(nameof(attrezzi));
            this.regole = regole;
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
            var esito = CodiceSalvataggio.Leggi(testo, attrezzi, regole);
            if (!esito.Riuscito)
            {
                MettiDaParte(esito.Motivo);
                return null;
            }
            migrato = esito.Stato == StatoCaricamento.Migrato;
            // Un file v4 senza le regole del conto NON si riscrive: il menu o il salvataggio lo leggerebbero senza i pesi dei
            // facoltativi e il conto di Nerina perso non si ricostruisce più. Il gestore della missione, che le regole le ha,
            // lo migra quando si entra in gioco.
            if (migrato && regole == null && EraVersioneQuattro(testo))
                migrato = false;
            return esito.Dati;
        }

        static readonly Regex VersioneQuattro = new("\"Versione\"\\s*:\\s*4\\b", RegexOptions.Compiled);

        static bool EraVersioneQuattro(string testo) => VersioneQuattro.IsMatch(testo ?? "");

        void MettiDaParte(string motivo)
        {
            var rotto = FileJson.MettiDaParte(percorso);
            Debug.LogWarning($"{NomeFile} illeggibile in {percorso}: {motivo}. Spostato in {rotto}.");
        }
    }
}
