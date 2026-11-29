using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum StatoGuardia { Tranquilla, Sospettosa, InAllerta, InCaccia, Ricerca }

    /// <summary>Che cosa fa il corpo della guardia: lo traduce il MonoBehaviour in NavMesh e rotazione.</summary>
    public enum AzioneGuardia
    {
        /// <summary>Segue la ronda.</summary>
        Ronda,
        /// <summary>Ferma, girata verso il punto.</summary>
        Guarda,
        /// <summary>Va al punto e, arrivata, si guarda intorno.</summary>
        Controlla,
        /// <summary>Corre verso Lucio.</summary>
        Insegui,
        /// <summary>Visita i punti di ricerca.</summary>
        Cerca,
    }

    /// <summary>Quello che la guardia percepisce in questo fotogramma.</summary>
    public struct PercezioneGuardia
    {
        /// <summary>Da <see cref="CampoVisivo.Visibilita"/>: 0 se non lo vede.</summary>
        public float Visibilita;
        public Vector3 PosizioneBersaglio;
        public bool Sentito;
        public Vector3 PuntoRumore;
        /// <summary>Il rumore sentito è una distrazione: fa sospettare e controllare, ma non sposta la caccia.</summary>
        public bool Distrazione;
        /// <summary>Arrivata al punto (o il punto non si raggiunge).</summary>
        public bool AlPunto;
    }

    /// <summary>
    /// Stati della guardia guidati dal sospetto, da 0 a 1. Vederlo lo fa salire secondo la visibilità, un rumore lo porta almeno a
    /// <see cref="ConfigGuardie.SospettoDaRumore"/> (una distrazione a <see cref="ConfigGuardie.SospettoDaDistrazione"/>, sotto l'allerta:
    /// la guardia va a controllare sospettosa). Da tranquilla cala sempre, da sospettosa o in allerta solo arrivata al punto da
    /// controllare. Le soglie salgono e scendono con isteresi: in allerta torna sospettosa sotto la soglia di sospetto, sospettosa
    /// torna tranquilla a zero. A 1 è in caccia; dopo <see cref="ConfigGuardie.TempoPerditaVista"/> senza vederlo passa alla ricerca
    /// attorno all'ultimo punto, che dura <see cref="ConfigGuardie.DurataRicerca"/> e finisce tranquilla.
    /// </summary>
    public sealed class MacchinaGuardia
    {
        readonly ConfigGuardie config;
        readonly int seme;
        readonly List<Vector3> puntiDiRicerca = new();
        float senzaVista;
        int prossimoPuntoRicerca;
        int ricerche;
        bool pausaFinita;

        public MacchinaGuardia(ConfigGuardie config, int seme = 0)
        {
            this.config = config;
            this.seme = seme;
        }

        public StatoGuardia Stato { get; private set; }
        public float Sospetto { get; private set; }
        public AzioneGuardia Azione { get; private set; }
        /// <summary>Dove guardare, andare o inseguire; vale se <see cref="HaPunto"/>.</summary>
        public Vector3 Punto { get; private set; }
        public bool HaPunto { get; private set; }
        public float TempoNelloStato { get; private set; }
        /// <summary>Secondi senza vedere Lucio, per le prove.</summary>
        public float SenzaVista => senzaVista;
        /// <summary>Quante volte è stata richiamata, per le prove.</summary>
        public int Richiami { get; private set; }
        /// <summary>I punti della ricerca in corso, intorno all'ultimo avvistamento.</summary>
        public IReadOnlyList<Vector3> PuntiDiRicerca => puntiDiRicerca;
        /// <summary>In allerta, in caccia e in ricerca la vista si allunga.</summary>
        public bool Attenta => Stato >= StatoGuardia.InAllerta;

        /// <summary>
        /// Un'altra guardia l'ha visto: questa va in caccia verso il punto (o, se lo è già, lo aggiorna) e non lo perde di vista
        /// finché i compagni lo vedono.
        /// </summary>
        public void Richiama(Vector3 punto)
        {
            Richiami++;
            Cambia(StatoGuardia.InCaccia);
            Segna(punto);
            senzaVista = 0f;
        }

        /// <summary>La fuga di Lucio è riuscita: la caccia è chiusa e la guardia torna alla ronda.</summary>
        public void Calma() => TornaTranquilla();

        /// <summary>
        /// Ha trovato il corpo di una compagna: se non sta cacciando comincia a cercare attorno a quel punto, come dopo aver
        /// perso Lucio. In caccia lo ignora, perché è già dietro a lui. Vero se la ricerca è cominciata.
        /// </summary>
        public bool TrovaCorpo(Vector3 punto)
        {
            if (Stato == StatoGuardia.InCaccia) return false;
            IniziaRicerca(punto);
            return true;
        }

        public StatoGuardia Aggiorna(in PercezioneGuardia percezione, float dt)
        {
            TempoNelloStato += dt;
            var vede = percezione.Visibilita > 0f;
            senzaVista = vede ? 0f : senzaVista + dt;
            switch (Stato)
            {
                case StatoGuardia.InCaccia:
                    AggiornaCaccia(percezione, vede);
                    break;
                case StatoGuardia.Ricerca:
                    AggiornaRicerca(percezione, vede, dt);
                    break;
                default:
                    AggiornaSospetto(percezione, vede, dt);
                    break;
            }
            Azione = ScegliAzione(vede);
            return Stato;
        }

        void AggiornaCaccia(in PercezioneGuardia percezione, bool vede)
        {
            if (vede) Segna(percezione.PosizioneBersaglio);
            else if (percezione.Sentito && !percezione.Distrazione) Segna(percezione.PuntoRumore);
            if (senzaVista >= config.TempoPerditaVista) IniziaRicerca(Punto);
        }

        void AggiornaRicerca(in PercezioneGuardia percezione, bool vede, float dt)
        {
            if (vede)
            {
                Segna(percezione.PosizioneBersaglio);
                Sospetto = Mathf.Min(1f, Sospetto + percezione.Visibilita * config.TassoSospetto * config.FattoreRicerca * dt);
                if (Sospetto >= 1f) Cambia(StatoGuardia.InCaccia);
                return;
            }
            if (percezione.Sentito) PreparaRicerca(percezione.PuntoRumore);
            else if (percezione.AlPunto) Segna(puntiDiRicerca[prossimoPuntoRicerca++ % puntiDiRicerca.Count]);
            if (TempoNelloStato >= config.DurataRicerca) TornaTranquilla();
        }

        void AggiornaSospetto(in PercezioneGuardia percezione, bool vede, float dt)
        {
            if (vede)
            {
                Segna(percezione.PosizioneBersaglio);
                Sospetto += percezione.Visibilita * config.TassoSospetto * dt;
            }
            else if (percezione.Sentito)
            {
                Segna(percezione.PuntoRumore);
                Sospetto = Mathf.Max(Sospetto, percezione.Distrazione ? config.SospettoDaDistrazione : config.SospettoDaRumore);
            }
            else if (Stato == StatoGuardia.Tranquilla || percezione.AlPunto || !HaPunto)
                Sospetto -= config.CaloSospetto * dt;
            Sospetto = Mathf.Clamp01(Sospetto);
            ApplicaSoglie();
        }

        /// <summary>Sale alla soglia raggiunta; scende di uno stato sotto la soglia di quello prima (isteresi).</summary>
        void ApplicaSoglie()
        {
            if (Sospetto >= 1f) Cambia(StatoGuardia.InCaccia);
            else if (Sospetto >= config.SogliaAllerta) Sali(StatoGuardia.InAllerta);
            else if (Sospetto >= config.SogliaSospettosa) Sali(StatoGuardia.Sospettosa);
            else if (Stato == StatoGuardia.InAllerta)
            {
                pausaFinita = true;
                Cambia(StatoGuardia.Sospettosa);
            }
            if (Stato == StatoGuardia.Sospettosa && Sospetto <= 0f) TornaTranquilla();
        }

        void Sali(StatoGuardia stato)
        {
            if (Stato >= stato) return;
            pausaFinita = Stato != StatoGuardia.Tranquilla;
            Cambia(stato);
        }

        AzioneGuardia ScegliAzione(bool vede)
        {
            switch (Stato)
            {
                case StatoGuardia.InCaccia:
                    return AzioneGuardia.Insegui;
                case StatoGuardia.Ricerca:
                    return AzioneGuardia.Cerca;
                case StatoGuardia.Tranquilla:
                    return vede && Sospetto > 0f ? AzioneGuardia.Guarda : AzioneGuardia.Ronda;
                case StatoGuardia.Sospettosa:
                    if (vede) return AzioneGuardia.Guarda;
                    if (!pausaFinita && TempoNelloStato < config.PausaSospetto) return AzioneGuardia.Guarda;
                    pausaFinita = true;
                    return AzioneGuardia.Controlla;
                default:
                    return AzioneGuardia.Controlla;
            }
        }

        void IniziaRicerca(Vector3 centro)
        {
            Cambia(StatoGuardia.Ricerca);
            Sospetto = config.SogliaAllerta;
            PreparaRicerca(centro);
        }

        /// <summary>Prima l'ultimo punto, poi i punti attorno, in giro.</summary>
        void PreparaRicerca(Vector3 centro)
        {
            Segna(centro);
            puntiDiRicerca.Clear();
            puntiDiRicerca.AddRange(PuntiRicerca.Genera(centro, config.PuntiRicerca, config.RaggioRicerca, seme + ricerche++));
            prossimoPuntoRicerca = 0;
        }

        void TornaTranquilla()
        {
            Cambia(StatoGuardia.Tranquilla);
            Sospetto = 0f;
            HaPunto = false;
            puntiDiRicerca.Clear();
        }

        void Segna(Vector3 punto)
        {
            Punto = punto;
            HaPunto = true;
        }

        void Cambia(StatoGuardia stato)
        {
            if (stato == Stato) return;
            Stato = stato;
            TempoNelloStato = 0f;
            if (stato == StatoGuardia.InCaccia) Sospetto = 1f;
        }
    }
}
