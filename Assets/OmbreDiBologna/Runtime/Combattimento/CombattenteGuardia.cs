using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Che cosa sta facendo una guardia in combattimento.</summary>
    public enum FaseCombattimento { Attesa, Anticipo, Recupero, Sbilanciata, Barcollo, Abbattuta }

    /// <summary>Come finisce un colpo di Lucio su una guardia.</summary>
    public enum EsitoColpo { Nessuno, Bloccato, Ferita, Abbattuta }

    /// <summary>Quello che la guardia fa in questo fotogramma, oltre a stare ferma.</summary>
    public enum EventoGuardia { Nessuno, Colpisce, AttaccoFinito }

    /// <summary>
    /// La macchina di una guardia in combattimento: carica il colpo, recupera, para di faccia i colpi semplici di Lucio
    /// mentre aspetta, barcolla se la prendono scoperta e si sbilancia se le parano il colpo.
    /// </summary>
    public sealed class CombattenteGuardia
    {
        readonly ConfigCombattimento config;

        public CombattenteGuardia(ConfigCombattimento config)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Salute = config.SaluteGuardia;
            Fase = FaseCombattimento.Attesa;
        }

        public ConfigCombattimento Config => config;
        public FaseCombattimento Fase { get; private set; }
        public float TempoNellaFase { get; private set; }
        public float DurataFase { get; private set; }
        public float Progresso => DurataFase > 0f ? Mathf.Clamp01(TempoNellaFase / DurataFase) : 0f;
        public float Salute { get; private set; }
        public float SaluteMassima => config.SaluteGuardia;
        public bool Abbattuta => Fase == FaseCombattimento.Abbattuta;
        /// <summary>Dal caricamento alla fine del recupero.</summary>
        public bool Attacca => Fase is FaseCombattimento.Anticipo or FaseCombattimento.Recupero;
        /// <summary>Aspetta il turno: può cominciare un attacco.</summary>
        public bool Pronta => Fase == FaseCombattimento.Attesa;
        /// <summary>Lucio le ha tolto salute almeno una volta.</summary>
        public bool GiaFerita { get; private set; }

        /// <summary>Comincia il caricamento del colpo, se sta aspettando.</summary>
        public bool IniziaAttacco()
        {
            if (!Pronta) return false;
            CambiaFase(FaseCombattimento.Anticipo, config.ArmaGuardia.Anticipo);
            return true;
        }

        public EventoGuardia Aggiorna(float dt)
        {
            if (Abbattuta) return EventoGuardia.Nessuno;
            TempoNellaFase += dt;
            if (TempoNellaFase < DurataFase) return EventoGuardia.Nessuno;
            switch (Fase)
            {
                case FaseCombattimento.Anticipo:
                    CambiaFase(FaseCombattimento.Recupero, config.ArmaGuardia.Recupero);
                    return EventoGuardia.Colpisce;
                case FaseCombattimento.Recupero:
                    CambiaFase(FaseCombattimento.Attesa, 0f);
                    return EventoGuardia.AttaccoFinito;
                case FaseCombattimento.Sbilanciata:
                case FaseCombattimento.Barcollo:
                    CambiaFase(FaseCombattimento.Attesa, 0f);
                    return EventoGuardia.Nessuno;
                default:
                    return EventoGuardia.Nessuno;
            }
        }

        /// <summary>Ha parato il colpo: si sbilancia e resta scoperta.</summary>
        public bool Parata()
        {
            if (!Attacca) return false;
            CambiaFase(FaseCombattimento.Sbilanciata, config.SbilanciamentoGuardia);
            return true;
        }

        /// <summary>
        /// Un colpo di Lucio: di faccia e semplice mentre aspetta è bloccato, se no toglie salute e la fa barcollare
        /// (chi sta caricando però continua a caricare; chi è già sbilanciata o barcolla non riparte).
        /// </summary>
        public EsitoColpo RiceviColpo(float danno, bool contrattacco, bool frontale)
        {
            if (Abbattuta) return EsitoColpo.Nessuno;
            if (frontale && !contrattacco && Pronta) return EsitoColpo.Bloccato;
            Salute = Mathf.Max(0f, Salute - Mathf.Max(0f, danno));
            GiaFerita = true;
            if (Salute <= 0f)
            {
                CambiaFase(FaseCombattimento.Abbattuta, 0f);
                return EsitoColpo.Abbattuta;
            }
            if (Fase is FaseCombattimento.Attesa or FaseCombattimento.Recupero)
                CambiaFase(FaseCombattimento.Barcollo, config.BarcolloGuardia);
            return EsitoColpo.Ferita;
        }

        /// <summary>
        /// L'attacco silenzioso: cade qualunque sia la salute, anche mentre carica il colpo o barcolla. Falso se era già
        /// abbattuta, così chi la trova a terra non la conta due volte.
        /// </summary>
        public bool AbbattiSubito()
        {
            if (Abbattuta) return false;
            Salute = 0f;
            GiaFerita = true;
            CambiaFase(FaseCombattimento.Abbattuta, 0f);
            return true;
        }

        void CambiaFase(FaseCombattimento fase, float durata)
        {
            Fase = fase;
            TempoNellaFase = 0f;
            DurataFase = durata;
        }
    }
}
