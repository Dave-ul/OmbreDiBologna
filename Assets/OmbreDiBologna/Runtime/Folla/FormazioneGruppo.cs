using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Posti dei membri di un gruppo di popolani: da soli sulla guida, altrimenti in cerchio attorno a lei (due affiancati, tre con
    /// uno dietro, quattro a due a due), girati con la direzione del gruppo. La guida rallenta se qualcuno resta indietro; chi è
    /// lontano dal suo posto allunga il passo.
    /// </summary>
    public static class FormazioneGruppo
    {
        const float GiroCompleto = 360f;
        const float MezzoGiro = 180f;

        /// <summary>Il posto del membro <paramref name="indice"/> su <paramref name="numero"/>: x a destra, y avanti, in metri dalla guida.</summary>
        public static Vector2 Posto(int indice, int numero, ConfigFolla config)
        {
            if (numero <= 1) return Vector2.zero;
            // Dal davanti in senso orario, sfalsati di mezzo spicchio: in due uno a destra e uno a sinistra.
            var angolo = (MezzoGiro / numero + GiroCompleto * indice / numero) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angolo), Mathf.Cos(angolo)) * config.RaggioCrocchio;
        }

        /// <summary>Il posto nel mondo, con il gruppo girato di <paramref name="imbardata"/> gradi (0 verso +Z).</summary>
        public static Vector3 InMondo(Vector3 guida, float imbardata, Vector2 posto) =>
            guida + Quaternion.Euler(0f, imbardata, 0f) * new Vector3(posto.x, 0f, posto.y);

        /// <summary>Al passo fino a <see cref="ConfigFolla.RitardoTollerato"/> di ritardo, poi sempre più piano, ferma da <see cref="ConfigFolla.RitardoMassimo"/>.</summary>
        public static float VelocitaGuida(float ritardo, float passo, ConfigFolla config)
        {
            var fascia = config.RitardoMassimo - config.RitardoTollerato;
            if (fascia <= 0f) return ritardo < config.RitardoMassimo ? passo : 0f;
            return passo * (1f - Mathf.Clamp01((ritardo - config.RitardoTollerato) / fascia));
        }

        /// <summary>Il passo del gruppo più <see cref="ConfigFolla.GuadagnoRincorsa"/> per metro di distanza dal posto, fino alla rincorsa.</summary>
        public static float VelocitaMembro(float distanzaDalPosto, float passo, ConfigFolla config) =>
            Mathf.Min(passo + config.GuadagnoRincorsa * Mathf.Max(0f, distanzaDalPosto), Mathf.Max(passo, config.VelocitaRincorsa));
    }
}
