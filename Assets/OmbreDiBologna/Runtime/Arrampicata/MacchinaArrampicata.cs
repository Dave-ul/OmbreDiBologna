using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// A terra e In caduta lasciano il corpo alla fisica; Aggrappato tiene le mani su un appiglio;
    /// In salita è un tragitto a durata fissa (aggancio, passo, salto tra appigli o scavalco del bordo)
    /// durante il quale i comandi non contano. Dopo aver lasciato la presa Lucio non si riaggrappa
    /// finché non tocca terra; dopo un salto all'indietro solo per una breve pausa.
    /// </summary>
    public enum StatoArrampicata { ATerra, Aggrappato, InSalita, InCaduta }

    /// <summary>Comandi e dintorni di un fotogramma.</summary>
    public struct IngressoArrampicata
    {
        public bool ATerra;
        /// <summary>Posizione dei piedi quando il corpo è libero.</summary>
        public Vector3 Piedi;
        /// <summary>Dove guarda Lucio quando il corpo è libero.</summary>
        public Vector3 Avanti;
        /// <summary>Comando sul piano del muro: x verso destra, y verso l'alto.</summary>
        public Vector2 Direzione;
        public bool SaltoPremuto;
        public bool LasciaPremuto;
        public IReadOnlyList<PresaAppiglio> Vicini;
    }

    /// <summary>Macchina a stati dell'arrampicata, senza dipendere da Unity a runtime.</summary>
    public sealed class MacchinaArrampicata
    {
        const float ScartoDirezione = 1e-3f;

        readonly ConfigArrampicata config;
        PresaAppiglio presa;
        float scostamento;
        Tragitto tragitto;
        float tempoTragitto;
        bool tragittoVersoSommita;
        PresaAppiglio presaInArrivo;
        float scostamentoInArrivo;
        float pausa;
        bool attendeTerra;
        int direzioneSpostamento;

        public MacchinaArrampicata(ConfigArrampicata config) => this.config = config;

        public StatoArrampicata Stato { get; private set; }
        /// <summary>Vero quando il corpo segue la macchina e non la fisica.</summary>
        public bool Appeso => Stato is StatoArrampicata.Aggrappato or StatoArrampicata.InSalita;
        public PresaAppiglio Presa => presa;
        /// <summary>Piedi di Lucio mentre è appeso.</summary>
        public Vector3 PosizioneCorpo { get; private set; }
        /// <summary>Gradi attorno all'asse verticale: 0 guarda verso +Z.</summary>
        public float Imbardata { get; private set; }
        /// <summary>Vero nel solo fotogramma in cui il corpo torna alla fisica.</summary>
        public bool AppenaLiberata { get; private set; }
        /// <summary>Velocità del corpo quando torna alla fisica.</summary>
        public Vector3 VelocitaRilascio { get; private set; }

        /// <summary>Avanzo del tragitto in corso da 0 a 1; zero quando è aggrappato o non sale.</summary>
        public float Progresso
        {
            get
            {
                if (Stato != StatoArrampicata.InSalita) return 0f;
                if (tragitto.Durata <= 0f) return 1f;
                return Mathf.Clamp01(tempoTragitto / tragitto.Durata);
            }
        }

        /// <summary>Vero se il tragitto in corso finisce in piedi sul bordo, cioè durante lo scavalco.</summary>
        public bool VersoSommita => Stato == StatoArrampicata.InSalita && tragittoVersoSommita;

        /// <summary>Direzione lungo il muro: -1 a sinistra, 0 fermo o in verticale, 1 a destra.</summary>
        public int DirezioneSpostamento
        {
            get
            {
                if (Stato == StatoArrampicata.InSalita)
                {
                    var destra = (tragittoVersoSommita ? presa : presaInArrivo).Destra;
                    var scarto = Vector3.Dot(tragitto.A - tragitto.Da, destra);
                    return Mathf.Abs(scarto) > ScartoDirezione ? (int)Mathf.Sign(scarto) : 0;
                }
                return Stato == StatoArrampicata.Aggrappato ? direzioneSpostamento : 0;
            }
        }

        /// <summary>Dopo aver lasciato la presa ci si può riaggrappare senza toccare terra (es. a nuoto).</summary>
        public void PermettiPresa() => attendeTerra = false;

        /// <summary>Lascia la presa senza spinta, per un teletrasporto o un cambio di scena.</summary>
        public void Interrompi()
        {
            tragitto = default;
            presa = default;
            presaInArrivo = default;
            tragittoVersoSommita = false;
            tempoTragitto = 0f;
            direzioneSpostamento = 0;
            Stato = StatoArrampicata.ATerra;
            AppenaLiberata = false;
        }

        /// <summary>
        /// Il rampino: porta il corpo alla presa con un tragitto dritto alla velocità data (più alta dei passi a mano) e lo
        /// lascia aggrappato, come se l'avesse presa da solo. Falso se è già appeso.
        /// </summary>
        public bool AggrappatiA(in PresaAppiglio presa, float velocita)
        {
            if (Appeso) return false;
            var mani = PosizioneCorpo + Vector3.up * config.AltezzaMani;
            var scostamento = presa.ScostamentoPiuVicino(mani);
            var arrivo = CorpoAppeso(presa, scostamento);
            var distanza = Vector3.Distance(PosizioneCorpo, arrivo);
            var durata = Mathf.Max(distanza / Mathf.Max(velocita, 0.01f), config.DurataMinimaPasso);
            VersoPresa(Tragitto.Dritto(PosizioneCorpo, arrivo, durata), presa, scostamento);
            return true;
        }

        public void Aggiorna(in IngressoArrampicata ingresso, float dt)
        {
            AppenaLiberata = false;
            switch (Stato)
            {
                case StatoArrampicata.Aggrappato:
                    AggiornaAggrappato(ingresso, dt);
                    break;
                case StatoArrampicata.InSalita:
                    AvanzaTragitto(dt);
                    break;
                default:
                    AggiornaLibera(ingresso, dt);
                    break;
            }
        }

        void AggiornaLibera(in IngressoArrampicata ingresso, float dt)
        {
            pausa = Mathf.Max(0f, pausa - dt);
            PosizioneCorpo = ingresso.Piedi;
            Stato = ingresso.ATerra ? StatoArrampicata.ATerra : StatoArrampicata.InCaduta;
            if (ingresso.ATerra) attendeTerra = false;
            if (ingresso.ATerra || attendeTerra || pausa > 0f || ingresso.Vicini == null) return;
            var mani = ingresso.Piedi + Vector3.up * config.AltezzaMani;
            if (!RicercaAppigli.PiuVicino(mani, ingresso.Avanti, ingresso.Vicini, config.RaggioPresa, config.AngoloPresa,
                    out var scelta, out var s)) return;
            VersoPresa(Tragitto.Dritto(ingresso.Piedi, CorpoAppeso(scelta, s), config.DurataAggancio), scelta, s);
        }

        void AggiornaAggrappato(in IngressoArrampicata ingresso, float dt)
        {
            if (ingresso.LasciaPremuto)
            {
                Libera(Vector3.zero, Imbardata);
                attendeTerra = true;
            }
            else if (ingresso.SaltoPremuto)
                Salta(ingresso);
            else
                Muovi(ingresso, dt);
        }

        void Salta(in IngressoArrampicata ingresso)
        {
            var direzione = ingresso.Direzione;
            if (direzione.y <= -config.SogliaComando)
            {
                var spinta = presa.Normale * config.SpintaIndietro + Vector3.up * config.SpintaSu;
                Libera(spinta, ImbardataVerso(presa.Normale));
                return;
            }
            var voluta = direzione.magnitude < config.SogliaComando ? Vector2.up : direzione;
            if (CercaProssimo(ingresso, voluta, config.RaggioSalto, out var scelta, out var s))
            {
                var arco = Tragitto.AdArco(PosizioneCorpo, CorpoAppeso(scelta, s), config.AltezzaArcoSalto, config.DurataSalto);
                VersoPresa(arco, scelta, s);
            }
            else if (voluta.y >= config.SogliaComando && presa.Sommita)
                Scavalca();
        }

        void Muovi(in IngressoArrampicata ingresso, float dt)
        {
            var direzione = ingresso.Direzione;
            if (direzione.magnitude < config.SogliaComando)
            {
                direzioneSpostamento = 0;
                return;
            }
            direzioneSpostamento = Mathf.Abs(direzione.x) > ScartoDirezione ? (int)Mathf.Sign(direzione.x) : 0;
            var laterale = Mathf.Abs(direzione.x) > Mathf.Abs(direzione.y);
            if (laterale && ScivolaDiLato(Mathf.Sign(direzione.x), dt)) return;
            if (CercaProssimo(ingresso, direzione, config.PassoMassimo, out var scelta, out var s))
            {
                var arrivo = CorpoAppeso(scelta, s);
                var durata = Mathf.Max(Vector3.Distance(PosizioneCorpo, arrivo) / config.VelocitaArrampicata, config.DurataMinimaPasso);
                VersoPresa(Tragitto.Dritto(PosizioneCorpo, arrivo, durata), scelta, s);
            }
            else if (direzione.y >= config.SogliaComando && presa.Sommita)
                Scavalca();
        }

        /// <summary>Scorre lungo la cornice; falso se è già alla fine dalla parte voluta.</summary>
        bool ScivolaDiLato(float segno, float dt)
        {
            var nuovo = presa.Limita(scostamento + segno * config.VelocitaLaterale * dt);
            if (Mathf.Approximately(nuovo, scostamento)) return false;
            scostamento = nuovo;
            PosizioneCorpo = CorpoAppeso(presa, scostamento);
            return true;
        }

        bool CercaProssimo(in IngressoArrampicata ingresso, Vector2 direzione, float portata, out PresaAppiglio scelta, out float s)
        {
            scelta = default;
            s = 0f;
            return ingresso.Vicini != null && RicercaAppigli.Prossimo(presa, presa.Punto(scostamento), direzione,
                ingresso.Vicini, portata, config.ConoDirezione, config.AngoloTraMuri, out scelta, out s);
        }

        void Scavalca()
        {
            var arrivo = presa.Punto(scostamento) - presa.Normale * config.ProfonditaScavalco;
            Parti(Tragitto.Scavalco(PosizioneCorpo, arrivo, config.SollevamentoScavalco, config.DurataScavalco));
            tragittoVersoSommita = true;
        }

        void VersoPresa(Tragitto percorso, PresaAppiglio scelta, float s)
        {
            Parti(percorso);
            tragittoVersoSommita = false;
            presaInArrivo = scelta;
            scostamentoInArrivo = s;
            Imbardata = ImbardataVerso(-scelta.Normale);
        }

        void Parti(Tragitto percorso)
        {
            tragitto = percorso;
            tempoTragitto = 0f;
            Stato = StatoArrampicata.InSalita;
        }

        void AvanzaTragitto(float dt)
        {
            tempoTragitto += dt;
            PosizioneCorpo = tragitto.Punto(tempoTragitto);
            if (!tragitto.Finito(tempoTragitto)) return;
            if (tragittoVersoSommita)
            {
                Libera(Vector3.zero, Imbardata);
                Stato = StatoArrampicata.ATerra;
                return;
            }
            presa = presaInArrivo;
            scostamento = scostamentoInArrivo;
            direzioneSpostamento = 0;
            Stato = StatoArrampicata.Aggrappato;
        }

        void Libera(Vector3 velocita, float imbardata)
        {
            direzioneSpostamento = 0;
            Stato = StatoArrampicata.InCaduta;
            AppenaLiberata = true;
            VelocitaRilascio = velocita;
            Imbardata = imbardata;
            pausa = config.PausaDopoRilascio;
        }

        Vector3 CorpoAppeso(in PresaAppiglio scelta, float s) =>
            scelta.Punto(s) + scelta.Normale * config.DistanzaDalMuro - Vector3.up * config.AltezzaMani;

        static float ImbardataVerso(Vector3 direzione) => Mathf.Atan2(direzione.x, direzione.z) * Mathf.Rad2Deg;
    }
}
