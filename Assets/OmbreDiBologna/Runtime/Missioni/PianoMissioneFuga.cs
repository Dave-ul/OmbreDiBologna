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
        const float RaggioRonda = 6f;
        const float ScostamentoOrdine = 1.2f;

        public static PostiMissioneFuga Calcola(ImprontaLuogo palazzo, ImprontaLuogo scuderie, Tintoria tintoria,
            ConfigCanali canali, ConfigAcqua acqua, float scalaPianta)
        {
            if (canali == null) throw new ArgumentNullException(nameof(canali));
            if (acqua == null) throw new ArgumentNullException(nameof(acqua));
            var cortile = palazzo.Facciata + palazzo.Avanti * DistanzaCortileDallaFacciata;
            var studio = cortile - palazzo.Avanti * (LatoCortile * 0.5f - ProfonditaStudio * 0.5f);
            var uscitaStudio = studio + palazzo.Avanti * (ProfonditaStudio * 0.5f + 1f);
            var ingresso = cortile + palazzo.Avanti * (LatoCortile * 0.5f + 2f);
            var posti = new PostiMissioneFuga
            {
                PartenzaLucio = A3(cortile + palazzo.Avanti * (LatoCortile * 0.5f + DistanzaPartenza)),
                Cortile = A3(cortile),
                Ermes = A3(scuderie.Facciata + scuderie.Avanti * DistanzaErmesDallaFacciata),
                Studio = A3(studio),
                Registro = A3(studio),
                IngressoOrdine = A3(ingresso),
                RondeCortile = RondeCortile(cortile, palazzo),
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

        /// <summary>Il centro dell'acqua davanti alla tintoria, ricavato dall'impronta del cortile dei tintori.</summary>
        public static Vector2 Canale(Tintoria tintoria, ConfigCanali canali, float scalaPianta)
        {
            var larghezza = canali.LarghezzaDi(canali.CanaleOpifici) * scalaPianta;
            var filo = larghezza * 0.5f + canali.SpessoreSponda;
            return tintoria.Centro - tintoria.Lato * (filo + canali.ProfonditaTintoria * 0.5f);
        }

        /// <summary>Due ronde corte nel cortile, una per lato, con le spalle allo studio.</summary>
        static TappaRonda[][] RondeCortile(Vector2 cortile, ImprontaLuogo palazzo)
        {
            var ronde = new TappaRonda[2][];
            for (var i = 0; i < ronde.Length; i++)
            {
                var lato = i == 0 ? -1f : 1f;
                var a = cortile + palazzo.Destra * (lato * RaggioRonda) + palazzo.Avanti * 3f;
                var b = cortile + palazzo.Destra * (lato * RaggioRonda) - palazzo.Avanti * 3f;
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
