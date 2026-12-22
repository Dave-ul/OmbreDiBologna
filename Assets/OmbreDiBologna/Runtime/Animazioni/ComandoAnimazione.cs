using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Quale tratto di una clip guidata dal progresso si sta percorrendo: l'intera azione, il caricamento o il recupero.</summary>
    public enum SegmentoAnimazione { Intero, Anticipo, Recupero }

    /// <summary>Quello che una figura deve mostrare in questo fotogramma: lo stato, la velocità (m/s) e il progresso (0-1).</summary>
    public struct ComandoAnimazione
    {
        public AnimazioneFigura Quale;
        public float Velocita;
        /// <summary>Progresso della macchina pura per gli stati guidati dal progresso; zero altrimenti.</summary>
        public float Progresso;
        /// <summary>Tratto della clip per gli stati guidati dal progresso (Anticipo e Recupero si dividono al MomentoColpo).</summary>
        public SegmentoAnimazione Segmento;

        public ComandoAnimazione(AnimazioneFigura quale, float velocita = 0f, float progresso = 0f,
            SegmentoAnimazione segmento = SegmentoAnimazione.Intero)
        {
            Quale = quale;
            Velocita = Mathf.Max(0f, velocita);
            Progresso = Mathf.Clamp01(progresso);
            Segmento = segmento;
        }

        public static ComandoAnimazione Di(AnimazioneFigura quale, float velocita = 0f, float progresso = 0f,
            SegmentoAnimazione segmento = SegmentoAnimazione.Intero) =>
            new ComandoAnimazione(quale, velocita, progresso, segmento);
    }
}
