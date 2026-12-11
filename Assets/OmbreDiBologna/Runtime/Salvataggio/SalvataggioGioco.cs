using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// In Bologna il salvataggio su file: all'avvio legge soldi, notorietà e scorte di Lucio dai progressi, dà il file alla
    /// <see cref="MappaCitta"/> e risalva i progressi correnti a ogni torre scoperta e quando si preme "Salva" nella pausa.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SalvataggioGioco : MonoBehaviour
    {
        [SerializeField] MappaCitta mappa;
        [SerializeField] TaccuinoLucio taccuino;
        [SerializeField] NotorietaLucio notorieta;
        [SerializeField] AttrezziLucio attrezzi;
        [SerializeField] ConfigAttrezzi config;

        FileSalvataggio file;

        /// <summary>Come è andato l'ultimo salvataggio: "Salvato" o il motivo dell'errore.</summary>
        public string UltimoEsito { get; private set; } = "";

        public bool UltimoRiuscito { get; private set; }
        public string Percorso => file != null ? file.Percorso : "";

        public void Imposta(MappaCitta mappa, NotorietaLucio notorieta, AttrezziLucio attrezzi, ConfigAttrezzi config)
        {
            this.mappa = mappa;
            this.notorieta = notorieta;
            this.attrezzi = attrezzi;
            this.config = config;
        }

        void Start()
        {
            if (mappa == null) mappa = FindAnyObjectByType<MappaCitta>();
            if (taccuino == null) taccuino = FindAnyObjectByType<TaccuinoLucio>();
            if (notorieta == null) notorieta = FindAnyObjectByType<NotorietaLucio>();
            if (attrezzi == null) attrezzi = FindAnyObjectByType<AttrezziLucio>();
            if (config == null)
            {
                Debug.LogWarning("Salvataggio spento: manca ConfigAttrezzi.");
                enabled = false;
                return;
            }
            file = new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, config);
            if (file.Carica(out var dati)) ApplicaProgressi(dati != null ? dati.Progressi : null);
            if (mappa != null)
            {
                mappa.UsaSalvataggio(file);
                mappa.Osservata += SuOsservazione;
            }
            if (taccuino != null)
            {
                taccuino.UsaSalvataggio(file);
                taccuino.Scoperto += SuScoperta;
            }
        }

        void OnDestroy()
        {
            if (mappa != null) mappa.Osservata -= SuOsservazione;
            if (taccuino != null) taccuino.Scoperto -= SuScoperta;
        }

        /// <summary>Una torre scoperta scrive anche i progressi correnti: soldi spesi compresi.</summary>
        void SuOsservazione(CimaTorre torre, IReadOnlyList<PuntoInteresse> nuovi) => Salva();

        /// <summary>Un luogo del taccuino scoperto: anche i progressi correnti finiscono nel file.</summary>
        void SuScoperta(SchedaLuogo scheda) => Salva();

        /// <summary>Salva scoperte e progressi; falso (con il motivo in <see cref="UltimoEsito"/>) se non riesce.</summary>
        public bool Salva()
        {
            if (file == null)
            {
                UltimoRiuscito = false;
                UltimoEsito = "nessun file di salvataggio";
                return false;
            }
            try
            {
                file.Salva(new DatiSalvataggio { Progressi = ProgressiCorrenti() });
                UltimoRiuscito = true;
                UltimoEsito = "Salvato";
                return true;
            }
            catch (Exception errore)
            {
                UltimoRiuscito = false;
                UltimoEsito = errore.Message;
                Debug.LogWarning($"Salvataggio non riuscito: {errore.Message}");
                return false;
            }
        }

        ProgressiPartita ProgressiCorrenti()
        {
            var progressi = new ProgressiPartita
            {
                Soldi = notorieta != null ? notorieta.Soldi : 0,
                PuntiNotorieta = notorieta != null ? notorieta.Punti : 0f,
                Scorte = new Dictionary<TipoAttrezzo, int>(),
            };
            foreach (var tipo in TipiAttrezzo.Tutti)
                progressi.Scorte[tipo] = attrezzi != null && attrezzi.Scorta != null ? attrezzi.Scorta.Quanti(tipo) : 0;
            return progressi;
        }

        void ApplicaProgressi(ProgressiPartita progressi)
        {
            if (progressi == null) return;
            if (notorieta != null)
            {
                notorieta.ImpostaPunti(progressi.PuntiNotorieta);
                notorieta.ImpostaSoldi(progressi.Soldi);
            }
            if (attrezzi == null || attrezzi.Scorta == null || progressi.Scorte == null) return;
            foreach (var tipo in TipiAttrezzo.Tutti)
                if (progressi.Scorte.TryGetValue(tipo, out var quanti)) attrezzi.Scorta.Imposta(tipo, quanti);
        }
    }
}
