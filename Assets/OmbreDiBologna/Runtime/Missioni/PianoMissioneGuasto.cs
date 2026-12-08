using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I posti della missione 5 in metri di scena (x, y, z), con l'uscita sui tetti e Nerina in quota.</summary>
    public sealed class PostiMissioneGuasto
    {
        public Vector3 PartenzaLucio;
        public Vector3 Folla;
        public Vector3 Marescotti;
        public Vector3 Cortile;
        public Vector3 Studio;
        public Vector3 Cappella;
        public Vector3 Serva;
        public Vector3 Carte;
        public Vector3 UscitaTetti;
        /// <summary>Dove finisce la fuga sui tetti, poco prima di Nerina.</summary>
        public Vector3 PuntoFuga;
        public Vector3 Nerina;
        /// <summary>Dove Ferracane si mette in salvo: lontano da Lucio e da quello che crolla.</summary>
        public Vector3 Ferracane;
        public TappaRonda[] CamminoFerracane = Array.Empty<TappaRonda>();
        public Vector3 CentroNavMesh;
        /// <summary>L'area della NavMesh della fuga, più larga del cortile (x in pianta, y in profondità).</summary>
        public Vector2 DimensioneNavMesh;
    }

    /// <summary>
    /// Dove mettere la missione 5 sulla pianta vera del palazzo Bentivoglio: la folla e Marescotti in Strada San Donato
    /// davanti alla facciata, il cortile e lo studio della missione 2, la cappella e la serva ai lati del cortile, le carte
    /// nello studiolo della missione 2, l'uscita sui tetti, Nerina sul tetto della casa accanto e la via di Ferracane.
    /// Le quote vengono dalle altezze vere del 1506, che passo B legge dalla tabella. La cappella, la serva e le carte stanno
    /// nel cortile e non dentro il corpo del palazzo: quello generato dalla città è un blocco pieno, senza stanze.
    /// </summary>
    public static class PianoMissioneGuasto
    {
        public const float DistanzaFollaDallaFacciata = 4f;
        public const float DistanzaMarescottiDallaFacciata = 3f;
        public const float DistanzaPartenzaDallaFacciata = 10f;
        public const float ScostamentoPartenza = 6f;
        public const float ScostamentoMarescotti = 2f;

        /// <summary>Quanto fuori dal centro del cortile stanno la cappella e la serva: restano dentro i suoi muri.</summary>
        public const float ScostamentoCappellaEServa = 7f;
        /// <summary>Mezzo lato dei volumi che crollano.</summary>
        public const float LatoTratto = 8f;

        /// <summary>Oltre il fondo del palazzo, sul tetto della casa dopo.</summary>
        public const float DistanzaNerinaDalPalazzo = 8f;
        public const float DistanzaPuntoFugaDaNerina = 2f;
        public const float MargineUscitaTetti = 2f;

        /// <summary>Quanto l'area della NavMesh supera il lato del cortile.</summary>
        public const float EstensioneNavMeshFuga = 60f;
        /// <summary>Ferracane esce dal fianco opposto a Lucio, oltre il palazzo.</summary>
        public const float DistanzaUscitaFerracane = 60f;
        public const float DistanzaMinimaUscitaFerracane = 40f;
        const float DistanzaTappaFerracane = 5f;

        public static PostiMissioneGuasto Calcola(ImprontaLuogo palazzo, float altezzaPalazzo, float altezzaTetti)
        {
            if (palazzo.Profondita <= 0f)
                throw new ArgumentOutOfRangeException(nameof(palazzo), "il palazzo non ha profondità");
            var avanti = palazzo.Avanti;
            var destra = palazzo.Destra;
            var facciata = palazzo.Facciata;
            var cortile = facciata + avanti * PianoMissioneFuga.DistanzaCortileDallaFacciata;
            var studio = cortile - avanti *
                (PianoMissioneFuga.LatoCortile * 0.5f - PianoMissioneFuga.ProfonditaStudio * 0.5f);

            var piano = new PostiMissioneGuasto
            {
                PartenzaLucio = A3(facciata + avanti * DistanzaPartenzaDallaFacciata + destra * ScostamentoPartenza),
                Folla = A3(facciata + avanti * DistanzaFollaDallaFacciata),
                Marescotti = A3(facciata + avanti * DistanzaMarescottiDallaFacciata +
                                destra * ScostamentoMarescotti),
                Cortile = A3(cortile),
                Studio = A3(studio),
                Cappella = A3(cortile - destra * ScostamentoCappellaEServa),
                Serva = A3(cortile + destra * ScostamentoCappellaEServa),
                Carte = A3(studio),
                UscitaTetti = A3(palazzo.Centro - avanti * (palazzo.Profondita * 0.5f - MargineUscitaTetti),
                    altezzaPalazzo),
                Nerina = A3(palazzo.Centro - avanti * (palazzo.Profondita * 0.5f + DistanzaNerinaDalPalazzo),
                    altezzaTetti),
                PuntoFuga = A3(palazzo.Centro - avanti *
                                   (palazzo.Profondita * 0.5f + DistanzaNerinaDalPalazzo - DistanzaPuntoFugaDaNerina),
                    altezzaTetti),
                CentroNavMesh = A3(cortile),
                DimensioneNavMesh = new Vector2(PianoMissioneFuga.LatoCortile + EstensioneNavMeshFuga,
                    PianoMissioneFuga.LatoCortile + EstensioneNavMeshFuga),
            };
            piano.CamminoFerracane = CamminoFerracane(palazzo, cortile, destra);
            piano.Ferracane = piano.CamminoFerracane[^1].Posizione;
            return piano;
        }

        /// <summary>
        /// Ferracane attraversa il palazzo e ne esce dal fianco opposto a Lucio: la sua uscita sta oltre il cortile e la
        /// strada, dove nessuna guardia né crollo lo tocca.
        /// </summary>
        static TappaRonda[] CamminoFerracane(ImprontaLuogo palazzo, Vector2 cortile, Vector2 destra)
        {
            var dentro = palazzo.Centro + destra * (palazzo.Larghezza * 0.5f - 2f);
            var fuoriCortile = cortile + destra * (PianoMissioneFuga.LatoCortile * 0.5f + DistanzaTappaFerracane);
            var uscita = palazzo.Centro + destra * (palazzo.Larghezza * 0.5f + DistanzaUscitaFerracane);
            return new[]
            {
                Tappa(dentro, Imbardata(dentro, fuoriCortile)),
                Tappa(fuoriCortile, Imbardata(fuoriCortile, uscita)),
                Tappa(uscita, Imbardata(uscita, fuoriCortile)),
            };
        }

        static TappaRonda Tappa(Vector2 punto, float imbardata) =>
            new() { Posizione = A3(punto), Sosta = 0f, Orienta = true, Imbardata = imbardata };

        static float Imbardata(Vector2 da, Vector2 a) => Mathf.Atan2(a.x - da.x, a.y - da.y) * Mathf.Rad2Deg;

        static Vector3 A3(Vector2 punto, float quota = 0f) => new(punto.x, quota, punto.y);
    }
}
