using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Sceglie dove atterrare saltando in corsa libera e corregge la velocità orizzontale perché la
    /// parabola finisca lì: il più vicino, in avanti, tra i punti oltre il primo vuoto che il salto raggiunge.
    /// </summary>
    public static class SaltoTraTetti
    {
        /// <summary>Campione senza un appoggio: tra il tetto di partenza e quello d'arrivo.</summary>
        public static readonly Vector3 Vuoto = new(0f, float.NegativeInfinity, 0f);

        public static bool EVuoto(Vector3 campione) => float.IsNegativeInfinity(campione.y);

        /// <param name="campioni">Appoggi in avanti dal più vicino al più lontano, con <see cref="Vuoto"/> dove manca il tetto.</param>
        public static bool Scegli(Vector3 partenza, Vector3 avanti, IReadOnlyList<Vector3> campioni,
            ConfigParkour config, float gravita, out Vector3 velocita)
        {
            velocita = Vector3.zero;
            var dritto = Vector3.ProjectOnPlane(avanti, Vector3.up).normalized;
            var vy = Traiettoria.VelocitaPerAltezza(config.AltezzaSalto, gravita);
            var migliore = float.MaxValue;
            var oltreIlVuoto = false;
            foreach (var punto in campioni)
            {
                if (EVuoto(punto)) oltreIlVuoto = true;
                if (!oltreIlVuoto || EVuoto(punto)) continue;
                if (!Raggiungibile(partenza, dritto, punto, vy, config, gravita, out var orizzontale)) continue;
                var distanza = Vector3.Dot(punto - partenza, dritto);
                if (distanza >= migliore) continue;
                migliore = distanza;
                velocita = orizzontale + Vector3.up * vy;
            }
            return migliore < float.MaxValue;
        }

        /// <summary>
        /// Quando nessun tetto è raggiungibile: salto alla velocità massima verso il tetto più vicino oltre il
        /// vuoto, se arrivando al suo bordo le mani sono almeno alla quota della cima e Nerina può aggrapparsi.
        /// </summary>
        public static bool VersoUnBordo(Vector3 partenza, Vector3 avanti, IReadOnlyList<Vector3> campioni,
            ConfigParkour config, float gravita, float altezzaMani, out Vector3 velocita)
        {
            velocita = Vector3.zero;
            var dritto = Vector3.ProjectOnPlane(avanti, Vector3.up).normalized;
            var vy = Traiettoria.VelocitaPerAltezza(config.AltezzaSalto, gravita);
            var oltreIlVuoto = false;
            foreach (var punto in campioni)
            {
                if (EVuoto(punto)) oltreIlVuoto = true;
                if (!oltreIlVuoto || EVuoto(punto)) continue;
                var orizzontale = Vector3.ProjectOnPlane(punto - partenza, Vector3.up);
                if (Vector3.Dot(orizzontale, dritto) < config.DistanzaMinimaSalto) continue;
                var lancio = orizzontale.normalized * config.VelocitaSaltoMassima + Vector3.up * vy;
                var tempo = orizzontale.magnitude / config.VelocitaSaltoMassima;
                var mani = Traiettoria.Punto(partenza, lancio, gravita, tempo).y + altezzaMani;
                if (mani < punto.y) return false;
                velocita = lancio;
                return true;
            }
            return false;
        }

        static bool Raggiungibile(Vector3 partenza, Vector3 dritto, Vector3 punto, float vy, ConfigParkour config,
            float gravita, out Vector3 orizzontale)
        {
            orizzontale = Vector3.zero;
            var dislivello = punto.y - partenza.y;
            if (dislivello > config.SalitaMassima || dislivello < -config.DiscesaMassima) return false;
            if (Vector3.Dot(punto - partenza, dritto) < config.DistanzaMinimaSalto) return false;
            if (!Traiettoria.TempoDiDiscesa(vy, gravita, dislivello, out var tempo)) return false;
            var bersaglio = punto + dritto * config.MargineAtterraggio;
            orizzontale = Vector3.ProjectOnPlane(bersaglio - partenza, Vector3.up) / tempo;
            return orizzontale.magnitude <= config.VelocitaSaltoMassima;
        }
    }
}
