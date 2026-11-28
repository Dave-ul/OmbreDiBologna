using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Che cosa sta facendo Lucio con l'arma in questo momento.</summary>
    public enum FaseLucio { Pronto, Anticipo, Recupero, Parata, RecuperoParata, Schivata, Barcollo }

    /// <summary>Come finisce un colpo di guardia su Lucio.</summary>
    public enum EsitoDifesa { Parato, Schivato, Colpito }

    /// <summary>Le pressioni di questo fotogramma: <see cref="PuoAgire"/> vuol dire a terra e libero.</summary>
    public struct IngressoCombattimento
    {
        public bool Attacco;
        public bool Parata;
        public bool Schivata;
        public bool CambiaArma;
        public bool PuoAgire;
    }

    /// <summary>Il colpo che parte alla fine del caricamento, con quanto fa male e se è un contrattacco.</summary>
    public struct ColpoLucio
    {
        public bool Partito;
        public float Danno;
        public bool Contrattacco;
        public Arma Arma;
    }

    /// <summary>
    /// La macchina di Lucio in combattimento: caricamento e recupero dei colpi, parata con la sua finestra, schivata
    /// invulnerabile, barcollo quando lo prendono, contrattacco dopo una parata riuscita e memoria delle pressioni fatte
    /// mentre era occupato.
    /// </summary>
    public sealed class CombattenteLucio
    {
        readonly ConfigCombattimento config;

        float ricaricaAttacco;
        float ricaricaParata;
        float ricaricaSchivata;
        float finestraContrattacco;
        float memoriaAttacco;
        float memoriaParata;
        float memoriaSchivata;

        public CombattenteLucio(ConfigCombattimento config, Arma arma = Arma.Pugnale)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Arma = arma;
            Fase = FaseLucio.Pronto;
        }

        public FaseLucio Fase { get; private set; }
        public float TempoNellaFase { get; private set; }
        public float DurataFase { get; private set; }
        public float Progresso => DurataFase > 0f ? Mathf.Clamp01(TempoNellaFase / DurataFase) : 0f;
        public Arma Arma { get; private set; }
        public ParametriArma Parametri => config.Parametri(Arma);
        /// <summary>La finestra del contrattacco è aperta: un attacco che parte adesso è un contrattacco.</summary>
        public bool ContrattaccoPronto => finestraContrattacco > 0f;
        /// <summary>L'attacco in corso è un contrattacco.</summary>
        public bool InContrattacco { get; private set; }
        /// <summary>Non è né pronto né schivando: le pressioni restano in memoria.</summary>
        public bool Impegnato => Fase != FaseLucio.Pronto && Fase != FaseLucio.Schivata;
        public bool Invulnerabile => Fase == FaseLucio.Schivata && TempoNellaFase < config.InvulnerabilitaSchivata;
        public bool AttaccoIniziato { get; private set; }
        public bool ParataIniziata { get; private set; }
        public bool SchivataIniziata { get; private set; }

        public void ImpostaArma(Arma arma) => Arma = arma;

        public ColpoLucio Aggiorna(in IngressoCombattimento ingresso, float dt)
        {
            AttaccoIniziato = false;
            ParataIniziata = false;
            SchivataIniziata = false;
            TempoNellaFase += dt;
            ricaricaAttacco = Scendi(ricaricaAttacco, dt);
            ricaricaParata = Scendi(ricaricaParata, dt);
            ricaricaSchivata = Scendi(ricaricaSchivata, dt);
            finestraContrattacco = Scendi(finestraContrattacco, dt);
            memoriaAttacco = Scendi(memoriaAttacco, dt);
            memoriaParata = Scendi(memoriaParata, dt);
            memoriaSchivata = Scendi(memoriaSchivata, dt);

            if (!ingresso.PuoAgire)
            {
                AzzeraMemorie();
            }
            else
            {
                if (ingresso.Attacco) memoriaAttacco = config.MemoriaComando;
                if (ingresso.Parata) memoriaParata = config.MemoriaComando;
                if (ingresso.Schivata) memoriaSchivata = config.MemoriaComando;
                if (ingresso.CambiaArma && Fase == FaseLucio.Pronto) Arma = Altra(Arma);
            }

            var colpo = TempoNellaFase >= DurataFase ? ChiudiFase() : default;
            if (ProvaSchivata()) return colpo;
            if (ProvaParata()) return colpo;
            ProvaAttacco();
            return colpo;
        }

        /// <summary>Una guardia lo colpisce in questo momento: para dentro la finestra, schiva se invulnerabile, altrimenti barcolla.</summary>
        public EsitoDifesa RiceviColpo()
        {
            if (Fase == FaseLucio.Parata)
            {
                finestraContrattacco = config.FinestraContrattacco;
                CambiaFase(FaseLucio.Pronto, 0f);
                return EsitoDifesa.Parato;
            }
            if (Invulnerabile) return EsitoDifesa.Schivato;
            InContrattacco = false;
            finestraContrattacco = 0f;
            AzzeraMemorie();
            CambiaFase(FaseLucio.Barcollo, config.BarcolloLucio);
            return EsitoDifesa.Colpito;
        }

        /// <summary>Chiude per tempo la fase in corso (al massimo una per chiamata) e restituisce il colpo se ne parte uno.</summary>
        ColpoLucio ChiudiFase()
        {
            switch (Fase)
            {
                case FaseLucio.Anticipo:
                    return PartiIlColpo();
                case FaseLucio.Recupero:
                    InContrattacco = false;
                    CambiaFase(FaseLucio.Pronto, 0f);
                    return default;
                case FaseLucio.Parata:
                    CambiaFase(FaseLucio.RecuperoParata, config.RecuperoParata);
                    return default;
                case FaseLucio.RecuperoParata:
                case FaseLucio.Schivata:
                case FaseLucio.Barcollo:
                    CambiaFase(FaseLucio.Pronto, 0f);
                    return default;
                default:
                    return default;
            }
        }

        ColpoLucio PartiIlColpo()
        {
            var parametri = Parametri;
            var colpo = new ColpoLucio
            {
                Partito = true,
                Danno = parametri.Danno * (InContrattacco ? parametri.MoltiplicatoreContrattacco : 1f),
                Contrattacco = InContrattacco,
                Arma = Arma,
            };
            CambiaFase(FaseLucio.Recupero, parametri.Recupero);
            return colpo;
        }

        bool ProvaSchivata()
        {
            if (memoriaSchivata <= 0f || ricaricaSchivata > 0f) return false;
            if (Fase != FaseLucio.Pronto && Fase != FaseLucio.Recupero) return false;
            InContrattacco = false;
            CambiaFase(FaseLucio.Schivata, config.DurataSchivata);
            ricaricaSchivata = config.RicaricaSchivata;
            memoriaSchivata = 0f;
            SchivataIniziata = true;
            return true;
        }

        bool ProvaParata()
        {
            if (memoriaParata <= 0f || ricaricaParata > 0f || Fase != FaseLucio.Pronto) return false;
            CambiaFase(FaseLucio.Parata, Parametri.FinestraParata);
            ricaricaParata = config.RicaricaParata;
            memoriaParata = 0f;
            ParataIniziata = true;
            return true;
        }

        bool ProvaAttacco()
        {
            if (memoriaAttacco <= 0f || ricaricaAttacco > 0f || Fase != FaseLucio.Pronto) return false;
            InContrattacco = ContrattaccoPronto;
            finestraContrattacco = 0f;
            CambiaFase(FaseLucio.Anticipo, Parametri.Anticipo);
            ricaricaAttacco = Parametri.Ricarica;
            memoriaAttacco = 0f;
            AttaccoIniziato = true;
            return true;
        }

        void CambiaFase(FaseLucio fase, float durata)
        {
            Fase = fase;
            TempoNellaFase = 0f;
            DurataFase = durata;
        }

        void AzzeraMemorie()
        {
            memoriaAttacco = 0f;
            memoriaParata = 0f;
            memoriaSchivata = 0f;
        }

        static float Scendi(float valore, float dt) => Mathf.Max(0f, valore - dt);

        static Arma Altra(Arma arma) => arma == Arma.Spada ? Arma.Pugnale : Arma.Spada;
    }
}
