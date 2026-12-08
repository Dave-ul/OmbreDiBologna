using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti della missione 2 in metri di scena (x, y, z).</summary>
    public sealed class PostiMissioneFuga
    {
        public Vector3 PartenzaLucio;
        public Vector3 Cortile;
        public Vector3 Ermes;
        public Vector3 Studio;
        public Vector3 Registro;
        public Vector3 Canale;
        public Vector3 BersaglioTuffo;
        public Vector3 Vasche;
        public Vector3 Nerina;
        public Vector3 IngressoOrdine;
        public TappaRonda[][] RondeCortile = Array.Empty<TappaRonda[]>();
        public TappaRonda[][] PercorsoOrdine = Array.Empty<TappaRonda[]>();
    }

    /// <summary>
    /// Dove mettere la missione 2 sulla pianta vera: il cortile e lo studio davanti al palazzo Bentivoglio, Ermes alle
    /// scuderie, il canale e le vasche alla tintoria più vicina al palazzo. Tutto in pianta, come le distanze delle missioni.
    /// </summary>
    public static class PianoMissioneFuga
    {
        public const float LatoCortile = 22f;
        public const float ProfonditaStudio = 6f;
        public const float LarghezzaStudio = 8f;
        public const float DistanzaCortileDallaFacciata = 14f;
        public const float DistanzaPartenza = 10f;
        public const float DistanzaErmesDallaFacciata = 3f;
        public const float SostaRonda = 2f;
        /// <summary>Il tuffo sta oltre la tintoria, sulla riva libera.</summary>
        public const float DistanzaTuffoDallaTintoria = 4f;
        /// <summary>Distanza in pianta fra il tuffo e le vasche: più del raggio dell'obiettivo, così si nuota davvero.</summary>
        public const float DistanzaVascheDalTuffo = 20f;
        public const float DistanzaNerinaDallaRiva = 1f;
        /// <summary>
        /// Da dove arrivano gli uomini dell'Ordine: dalla strada, fuori dalla vista dello studio (22 m). Se partissero dal
        /// varco vedevano il registro dal primo fotogramma e la missione non si poteva fare senza allarme.
        /// </summary>
        public const float DistanzaIngressoOrdine = 17f;
        /// <summary>
        /// Le ronde del cortile corrono lungo i muri laterali: devono restare fuori dalla vista periferica delle guardie
        /// (7 m) da Ermes, che a scala 1 aspetta alle scuderie dentro il cortile. Con la ronda in mezzo al cortile lo
        /// vedevano subito e la missione non si poteva fare senza allarme.
        /// </summary>
        public const float DistanzaMinimaDaErmes = 8f;
        /// <summary>Distanza delle ronde dai muri laterali del cortile (m).</summary>
        const float MargineRondeDaiMuri = 1f;
        /// <summary>
        /// Mezza lunghezza del tratto che percorre una ronda: corto, così il tratto resta di traverso a Ermes e le guardie,
        /// guardando avanti, non lo hanno nel cono (con il tratto lungo lo vedevano dal capo opposto).
        /// </summary>
        const float MezzaLunghezzaRonda = 2f;
        const float ScostamentoOrdine = 1.2f;

        public static PostiMissioneFuga Calcola(ImprontaLuogo palazzo, ImprontaLuogo scuderie, Tintoria tintoria,
            ConfigCanali canali, ConfigAcqua acqua, float scalaPianta)
        {
            if (canali == null) throw new ArgumentNullException(nameof(canali));
            if (acqua == null) throw new ArgumentNullException(nameof(acqua));
            var cortile = palazzo.Facciata + palazzo.Avanti * DistanzaCortileDallaFacciata;
            var studio = cortile - palazzo.Avanti * (LatoCortile * 0.5f - ProfonditaStudio * 0.5f);
            var uscitaStudio = studio + palazzo.Avanti * (ProfonditaStudio * 0.5f + 1f);
            var ingresso = cortile + palazzo.Avanti * (LatoCortile * 0.5f + DistanzaIngressoOrdine);
            var ermes = scuderie.Facciata + scuderie.Avanti * DistanzaErmesDallaFacciata;
            var posti = new PostiMissioneFuga
            {
                PartenzaLucio = A3(cortile + palazzo.Avanti * (LatoCortile * 0.5f + DistanzaPartenza)),
                Cortile = A3(cortile),
                Ermes = A3(ermes),
                Studio = A3(studio),
                Registro = A3(studio),
                IngressoOrdine = A3(ingresso),
                RondeCortile = RondeCortile(cortile, ermes, palazzo),
                PercorsoOrdine = PercorsoOrdine(ingresso, uscitaStudio, palazzo.Destra),
            };
            if (tintoria != null)
            {
                var centroCanale = Canale(tintoria, canali, scalaPianta);
                var filo = canali.LarghezzaDi(canali.CanaleOpifici) * scalaPianta * 0.5f + canali.SpessoreSponda;
                var tuffo = centroCanale + tintoria.Lungo * (canali.LunghezzaTintoria * 0.5f + DistanzaTuffoDallaTintoria);
                posti.Canale = A3(tuffo + tintoria.Lato * (filo + 0.5f));
                posti.BersaglioTuffo = A3(tuffo, canali.Superficie);
                var vasche = tuffo + tintoria.Lungo * DistanzaVascheDalTuffo;
                posti.Vasche = A3(vasche, canali.Superficie - acqua.ProfonditaGalleggiamento);
                posti.Nerina = A3(vasche + tintoria.Lato * (filo + DistanzaNerinaDallaRiva));
            }
            return posti;
        }

        /// <summary>
        /// La distanza minima in pianta fra una tappa di ronda del cortile ed Ermes: deve avanzare a
        /// <see cref="DistanzaMinimaDaErmes"/>, se no le guardie lo vedono e la missione non si fa senza allarme.
        /// </summary>
        public static float DistanzaMinimaRondeDaErmes(PostiMissioneFuga posti)
        {
            if (posti == null) return 0f;
            var ermes = new Vector2(posti.Ermes.x, posti.Ermes.z);
            var minima = float.PositiveInfinity;
            foreach (var ronda in posti.RondeCortile)
                foreach (var tappa in ronda)
                {
                    var punto = new Vector2(tappa.Posizione.x, tappa.Posizione.z);
                    minima = Mathf.Min(minima, Vector2.Distance(punto, ermes));
                }
            return float.IsInfinity(minima) ? 0f : minima;
        }

        /// <summary>Il centro dell'acqua davanti alla tintoria, ricavato dall'impronta del cortile dei tintori.</summary>
        public static Vector2 Canale(Tintoria tintoria, ConfigCanali canali, float scalaPianta)
        {
            var larghezza = canali.LarghezzaDi(canali.CanaleOpifici) * scalaPianta;
            var filo = larghezza * 0.5f + canali.SpessoreSponda;
            return tintoria.Centro - tintoria.Lato * (filo + canali.ProfonditaTintoria * 0.5f);
        }

        /// <summary>
        /// Due ronde lungo i muri laterali del cortile, una per lato, con le spalle ai muri: la distanza laterale le tiene
        /// fuori dalla vista di Ermes. Se un lato passa troppo vicino a lui la ronda si sposta in fondo, verso lo studio.
        /// </summary>
        static TappaRonda[][] RondeCortile(Vector2 cortile, Vector2 ermes, ImprontaLuogo palazzo)
        {
            var destra = palazzo.Destra.normalized;
            var avanti = palazzo.Avanti.normalized;
            var scostamento = LatoCortile * 0.5f - MargineRondeDaiMuri;
            var ronde = new TappaRonda[2][];
            for (var i = 0; i < ronde.Length; i++)
            {
                var lato = i == 0 ? -1f : 1f;
                var fila = cortile + destra * (lato * scostamento);
                // Il tratto sta di traverso a Ermes: la ronda lo guarda di fianco, non in faccia.
                var lungo = Mathf.Clamp(Vector2.Dot(ermes - cortile, avanti),
                    -(scostamento - MezzaLunghezzaRonda), scostamento - MezzaLunghezzaRonda);
                var centro = fila + avanti * lungo;
                var a = centro + avanti * MezzaLunghezzaRonda;
                var b = centro - avanti * MezzaLunghezzaRonda;
                ronde[i] = new[] { Tappa(a, Imbardata(a, b)), Tappa(b, Imbardata(b, a)) };
            }
            return ronde;
        }

        /// <summary>Tre uomini dell'Ordine entrano dalla strada e vanno verso la porta dello studio.</summary>
        static TappaRonda[][] PercorsoOrdine(Vector2 ingresso, Vector2 uscitaStudio, Vector2 destra)
        {
            var percorsi = new TappaRonda[3][];
            for (var i = 0; i < percorsi.Length; i++)
            {
                var scostamento = (i - 1) * ScostamentoOrdine;
                var a = ingresso + destra * scostamento;
                var b = uscitaStudio + destra * (scostamento * 0.6f);
                percorsi[i] = new[] { Tappa(a, Imbardata(a, b)), Tappa(b, Imbardata(b, a)) };
            }
            return percorsi;
        }

        static TappaRonda Tappa(Vector2 punto, float imbardata) =>
            new() { Posizione = A3(punto), Sosta = SostaRonda, Orienta = true, Imbardata = imbardata };

        static float Imbardata(Vector2 da, Vector2 a) => Mathf.Atan2(a.x - da.x, a.y - da.y) * Mathf.Rad2Deg;

        static Vector3 A3(Vector2 punto, float quota = 0f) => new(punto.x, quota, punto.y);
    }
}
