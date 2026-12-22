using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una voce della configurazione delle animazioni: lo stato dell'Animator (nome uguale all'<see cref="AnimazioneFigura"/>),
    /// la clip, se gira in ciclo, la dissolvenza d'ingresso, se il tempo lo guida il progresso (0-1) della macchina pura
    /// oppure scorre da sé, il tratto della clip (inizio-fine in secondi, ammette fine minore di inizio per le clip al
    /// contrario) e la velocità naturale in m/s per la locomozione.
    /// </summary>
    [Serializable]
    public class VoceAnimazione
    {
        public string NomeStato = "";
        public AnimationClip Clip;
        public bool InCiclo;
        [Min(0f)] public float DissolvenzaIngresso = 0.15f;
        public bool GuidataDalProgresso;
        [Min(0f)] public float Inizio;
        [Min(0f)] public float Fine;
        /// <summary>Punto della clip (0-1) in cui arriva il colpo: dove la mano destra è più avanti.</summary>
        [Range(0f, 1f)] public float MomentoColpo = 0.5f;
        /// <summary>
        /// Punto dell'azione (0-1) in cui arriva il colpo quando il progresso copre tutta l'azione (furtivo):
        /// la clip si fa scorrere ad arte perché il suo <see cref="MomentoColpo"/> cada qui. Zero = non si usa.
        /// </summary>
        [Range(0f, 1f)] public float FrazioneColpo = 0f;
        /// <summary>Velocità in m/s a cui la clip cammina senza scivolare (solo per la locomozione).</summary>
        [Min(0f)] public float VelocitaNaturale;

        /// <summary>Quanto della clip si usa, da 0 a 1, fra <see cref="Inizio"/> e <see cref="Fine"/>.</summary>
        public float FrazioneClip => Mathf.Clamp01(Mathf.Abs(Fine > 0f || Inizio > 0f ? Fine - Inizio : DurataClip) / Mathf.Max(1e-4f, DurataClip));

        float DurataClip => Clip != null && Clip.length > 0f ? Clip.length : 1f;

        /// <summary>La parte dell'azione (0-1) che si vede al progresso dato, dividendo la clip al colpo.</summary>
        public float Azione(float progresso, SegmentoAnimazione segmento)
        {
            var p = Mathf.Clamp01(progresso);
            var colpo = Mathf.Clamp01(MomentoColpo);
            switch (segmento)
            {
                case SegmentoAnimazione.Anticipo: return Mathf.Lerp(0f, colpo, p);
                case SegmentoAnimazione.Recupero: return Mathf.Lerp(colpo, 1f, p);
                default:
                    var frazione = Mathf.Clamp01(FrazioneColpo);
                    if (frazione <= 1e-4f || frazione >= 1f - 1e-4f) return p;
                    return p <= frazione
                        ? Mathf.Lerp(0f, colpo, p / frazione)
                        : Mathf.Lerp(colpo, 1f, (p - frazione) / (1f - frazione));
            }
        }

        /// <summary>Frazione (0-1) della clip intera che si vede all'azione data, tenendo conto di Inizio e Fine.</summary>
        public float FrazioneInClip(float azione)
        {
            var a = Mathf.Clamp01(azione);
            if (Inizio == 0f && Fine == 0f) return a;
            var durata = DurataClip;
            return Mathf.Clamp01(Mathf.Lerp(Inizio, Fine, a) / Mathf.Max(1e-4f, durata));
        }

        /// <summary>Secondi dentro la clip per il progresso dato (0-1), per le voci guidate dal progresso.</summary>
        public float TempoDaProgresso(float progresso, float durataClip) =>
            TempoDaProgresso(progresso, durataClip, SegmentoAnimazione.Intero);

        /// <summary>Secondi dentro la clip per il progresso dato (0-1) e per il tratto scelto.</summary>
        public float TempoDaProgresso(float progresso, float durataClip, SegmentoAnimazione segmento)
        {
            var azione = Azione(progresso, segmento);
            // Inizio e Fine sono già secondi: vale la durata data, anche se la voce non ha ancora la clip.
            return Inizio == 0f && Fine == 0f ? azione * durataClip : Mathf.Clamp(Mathf.Lerp(Inizio, Fine, azione), 0f, durataClip);
        }

        /// <summary>Tempo normalizzato (0-1) nella clip per il progresso dato.</summary>
        public float TempoNormalizzato(float progresso) => TempoNormalizzato(progresso, SegmentoAnimazione.Intero);

        /// <summary>Tempo normalizzato (0-1) nella clip per il progresso e il tratto dati, per il Motion Time dell'Animator.</summary>
        public float TempoNormalizzato(float progresso, SegmentoAnimazione segmento) =>
            FrazioneInClip(Azione(progresso, segmento));
    }

    /// <summary>Una voce di miscela: un nome, la clip e la velocità naturale a cui cammina senza scivolare.</summary>
    [Serializable]
    public class VoceLocomozione
    {
        public string NomeStato = "";
        public AnimationClip Clip;
        [Min(0f)] public float VelocitaNaturale;
    }
}
