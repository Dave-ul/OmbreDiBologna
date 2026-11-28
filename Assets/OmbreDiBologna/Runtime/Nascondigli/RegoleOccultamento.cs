using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Che cosa nasconde Lucio in questo fotogramma.</summary>
    public enum Copertura { Nessuna, Folla, Tenda, PozzoDiLuce, Acqua }

    /// <summary>I nascondigli segnati nella scena con un volume.</summary>
    public enum TipoNascondiglio { Nessuno, Tenda, PozzoDiLuce }

    /// <summary>Quello che serve sapere di Lucio per dire se è nascosto.</summary>
    public struct SituazioneLucio
    {
        /// <summary>Con i piedi a terra: né appeso, né in un movimento di parkour, né in acqua.</summary>
        public bool ATerra;
        public StatoMovimento Movimento;
        /// <summary>Velocità orizzontale (m/s).</summary>
        public float Velocita;
        /// <summary>A nuoto.</summary>
        public bool InAcqua;
        public bool Immerso;
        /// <summary>Il colore della vasca dei tintori lo copre anche a galla.</summary>
        public bool AcquaCopre;
        /// <summary>Il nascondiglio che contiene il busto.</summary>
        public TipoNascondiglio Nascondiglio;
        public int PopolaniVicini;
        /// <summary>In un'azione di combattimento (attacco, parata, schivata, barcollo): chi combatte non si confonde e non si nasconde.</summary>
        public bool Combatte;
    }

    /// <summary>
    /// Regole di occultamento, senza dipendere dalla scena: nell'acqua se è immerso o nel colore di una vasca; nel pozzo di luce
    /// comunque; nella tenda di un banco solo accovacciato; nella folla con almeno <see cref="ConfigOccultamento.MinimoGruppo"/>
    /// popolani vicini, a terra, fermo o camminando non più svelto di <see cref="ConfigOccultamento.VelocitaMassimaConfuso"/>.
    /// Chi combatte non è mai nascosto. Nell'ordine: combattimento, acqua, pozzo, tenda, folla.
    /// </summary>
    public static class RegoleOccultamento
    {
        public static Copertura Calcola(in SituazioneLucio situazione, ConfigOccultamento config)
        {
            if (situazione.Combatte) return Copertura.Nessuna;
            if (NascostoInAcqua(situazione.InAcqua, situazione.Immerso, situazione.AcquaCopre)) return Copertura.Acqua;
            if (situazione.Nascondiglio == TipoNascondiglio.PozzoDiLuce) return Copertura.PozzoDiLuce;
            if (situazione.Nascondiglio == TipoNascondiglio.Tenda && NellaTenda(situazione)) return Copertura.Tenda;
            return ConfusoNellaFolla(situazione, config) ? Copertura.Folla : Copertura.Nessuna;
        }

        public static bool NascostoInAcqua(bool inAcqua, bool immerso, bool acquaCopre) => inAcqua && (immerso || acquaCopre);

        /// <summary>Dietro il banco la tenda copre solo chi sta accovacciato: in piedi la testa sporge sopra il piano.</summary>
        static bool NellaTenda(in SituazioneLucio situazione) =>
            situazione.ATerra && situazione.Movimento == StatoMovimento.Accovacciata;

        static bool ConfusoNellaFolla(in SituazioneLucio situazione, ConfigOccultamento config) =>
            situazione.ATerra && CamminaOSta(situazione.Movimento) && situazione.Velocita <= config.VelocitaMassimaConfuso &&
            situazione.PopolaniVicini >= config.MinimoGruppo;

        static bool CamminaOSta(StatoMovimento movimento) => movimento is StatoMovimento.Fermo or StatoMovimento.Camminata;

        /// <summary>Vero se il popolano è abbastanza vicino, in pianta e di quota, da fare gruppo con Lucio.</summary>
        public static bool Vicino(Vector3 lucio, Vector3 popolano, ConfigOccultamento config)
        {
            if (Mathf.Abs(popolano.y - lucio.y) > config.DislivelloGruppo) return false;
            var dx = popolano.x - lucio.x;
            var dz = popolano.z - lucio.z;
            return dx * dx + dz * dz <= config.RaggioGruppo * config.RaggioGruppo;
        }

        public static int ContaVicini(Vector3 lucio, IReadOnlyList<Vector3> popolani, ConfigOccultamento config)
        {
            var vicini = 0;
            foreach (var popolano in popolani)
                if (Vicino(lucio, popolano, config)) vicini++;
            return vicini;
        }

        /// <summary>
        /// La velocità massima della camminata di Lucio in mezzo al gruppo: quella media dei vicini, tra
        /// <see cref="ConfigOccultamento.PassoMinimoInFolla"/> e <see cref="ConfigOccultamento.VelocitaMassimaConfuso"/>; 0 (nessun
        /// limite) se i vicini sono meno del minimo.
        /// </summary>
        public static float PassoInGruppo(int vicini, float velocitaMedia, ConfigOccultamento config)
        {
            if (vicini < config.MinimoGruppo) return 0f;
            return Mathf.Clamp(velocitaMedia, config.PassoMinimoInFolla, config.VelocitaMassimaConfuso);
        }
    }
}
