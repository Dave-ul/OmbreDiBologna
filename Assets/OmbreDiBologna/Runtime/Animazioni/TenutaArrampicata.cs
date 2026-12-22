using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Tiene l'ultima animazione di movimento fra un appiglio e il successivo: la macchina dell'arrampicata torna
    /// <see cref="StatoArrampicata.Aggrappato"/> per pochi fotogrammi e senza questa tenuta la figura passerebbe ad
    /// <see cref="AnimazioneFigura.Appeso"/> a ogni passo. Pura, perché la prova la scandisce senza scena.
    /// </summary>
    public sealed class TenutaArrampicata
    {
        float tempo;
        AnimazioneFigura ultima;
        bool valida;

        /// <summary>L'animazione di movimento tenuta, se ce n'è una.</summary>
        public bool InTenuta => valida && tempo < Tenuta;
        public AnimazioneFigura Ultima => ultima;
        public float Tempo => tempo;

        [System.NonSerialized] public float Tenuta = 0.15f;

        /// <summary>
        /// Il comando da mostrare: quello di movimento passa e diventa l'ultimo; <see cref="AnimazioneFigura.Appeso"/>
        /// entro la tenuta resta sull'ultimo movimento; qualunque altro comando chiude la tenuta.
        /// </summary>
        public ComandoAnimazione Applica(in ComandoAnimazione comando, float durataTenuta, float dt)
        {
            Tenuta = Mathf.Max(0f, durataTenuta);
            if (comando.Quale is AnimazioneFigura.SpostamentoAppeso or AnimazioneFigura.Pioli)
            {
                tempo = 0f;
                ultima = comando.Quale;
                valida = true;
                return comando;
            }
            if (comando.Quale == AnimazioneFigura.Appeso && valida)
            {
                tempo += Mathf.Max(0f, dt);
                if (tempo < Tenuta) return ComandoAnimazione.Di(ultima);
            }
            valida = false;
            tempo = Tenuta;
            return comando;
        }
    }

    /// <summary>
    /// Le regole in scena del passo B che non dipendono dalla macchina: quando mostrare l'atterraggio, quando il lancio,
    /// e di quanto alzare la figura in acqua. Pure, così si provano senza scena.
    /// </summary>
    public static class RegoleAnimazioneFigura
    {
        /// <summary>Atterraggio solo dopo una caduta oltre il minimo, finché dura il gesto e se Lucio non si muove.</summary>
        public static bool Atterraggio(float tempoDaAtterraggio, float altezzaCaduta, float velocitaOrizzontale, in ConfigAnimazioni config) =>
            config != null && tempoDaAtterraggio < config.DurataAtterraggio &&
            altezzaCaduta > config.AltezzaMinimaAtterraggio &&
            velocitaOrizzontale <= config.SogliaFermo;

        /// <summary>Lancio nella finestra dopo un tiro, solo da fermo o in cammino.</summary>
        public static bool Lancio(float tempoDaUltimoLancio, float velocitaOrizzontale, in ConfigAnimazioni config) =>
            config != null && tempoDaUltimoLancio < config.DurataLancio &&
            velocitaOrizzontale <= config.VelocitaMassimaLancio;

        /// <summary>Lo scostamento verticale della sola figura in acqua: a galla, nuotando o immersa.</summary>
        public static float ScostamentoAcqua(bool inAcqua, bool immersa, float velocita, in ConfigAnimazioni config)
        {
            if (config == null || !inAcqua) return 0f;
            if (immersa) return config.ScostamentoImmerso;
            return velocita > config.SogliaFermo ? config.ScostamentoNuoto : config.ScostamentoGalleggiamento;
        }
    }
}
