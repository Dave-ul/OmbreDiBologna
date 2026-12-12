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

        /// <summary>Quanto l'area della NavMesh supera il lato del cortile.</summary>
        public const float EstensioneNavMeshFuga = 60f;

        /// <summary>Quanto l'area della NavMesh esce dai punti estremi dei cammini: nessun agente nasce sul bordo.</summary>
        public const float MargineAreaNavMesh = 10f;
        /// <summary>La larghezza del cammino dei tetti e l'area cotta lassù.</summary>
        public const float LarghezzaCammino = 6f;
        /// <summary>Quanto il cammino dei tetti entra nel palazzo rispetto alla facciata.</summary>
        public const float ScostamentoCamminoDallaFacciata = 0.8f;

        /// <summary>Oltre il fondo del palazzo, sul tetto della casa dopo.</summary>
        public const float DistanzaNerinaDalPalazzo = 8f;
        public const float DistanzaPuntoFugaDaNerina = 2f;
        public const float MargineUscitaTetti = 2f;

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
            };
            piano.CamminoFerracane = CamminoFerracane(palazzo, cortile, destra);
            piano.Ferracane = piano.CamminoFerracane[^1].Posizione;
            var area = AreaNavMesh(piano);
            piano.CentroNavMesh = area.Centro;
            piano.DimensioneNavMesh = area.Dimensione;
            return piano;
        }

        /// <summary>
        /// Il riquadro della NavMesh a terra: deve contenere ogni punto dove camminano Lucio, la serva, Ferracane e le
        /// guardie, cioè anche la via d'uscita di Ferracane, che sta 60 m oltre il fianco del palazzo. Con il vecchio
        /// quadrato fisso di 82 m attorno al cortile Ferracane nasceva 27 m fuori e l'agente non si creava.
        /// </summary>
        public static (Vector3 Centro, Vector2 Dimensione) AreaNavMesh(PostiMissioneGuasto piano)
        {
            if (piano == null) return (Vector3.zero, Vector2.zero);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            void Segna(Vector3 punto)
            {
                var p = new Vector2(punto.x, punto.z);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Segna(piano.PartenzaLucio);
            Segna(piano.Folla);
            Segna(piano.Marescotti);
            Segna(piano.Cortile);
            Segna(piano.Studio);
            Segna(piano.Cappella);
            Segna(piano.Serva);
            foreach (var tappa in piano.CamminoFerracane) Segna(tappa.Posizione);
            var centro = (min + max) * 0.5f;
            var dimensione = new Vector2(Mathf.Max(max.x - min.x, EstensioneNavMeshFuga) + MargineAreaNavMesh * 2f,
                Mathf.Max(max.y - min.y, EstensioneNavMeshFuga) + MargineAreaNavMesh * 2f);
            return (new Vector3(centro.x, 0f, centro.y), dimensione);
        }

        /// <summary>
        /// Il cammino dei tetti sul palazzo: centro alla quota dei piedi, larghezza, lunghezza e imbardata dell'asse.
        /// È la scatola su cui si cammina lassù, e da cui si cota la NavMesh dei tetti.
        /// </summary>
        public readonly struct CamminoTetti
        {
            public CamminoTetti(Vector3 centro, float larghezza, float lunghezza, float rotazione)
            {
                Centro = centro;
                Larghezza = larghezza;
                Lunghezza = lunghezza;
                Rotazione = rotazione;
            }

            public Vector3 Centro { get; }
            public float Larghezza { get; }
            public float Lunghezza { get; }
            /// <summary>Imbardata dell'asse del cammino, in gradi: la lunghezza corre lungo la Z locale.</summary>
            public float Rotazione { get; }

            /// <summary>Vero se il punto, visto in pianta, sta dentro il rettangolo del cammino.</summary>
            public bool Contiene(Vector3 punto)
            {
                var scarto = new Vector2(punto.x - Centro.x, punto.z - Centro.z);
                var radiante = Rotazione * Mathf.Deg2Rad;
                var seno = Mathf.Sin(radiante);
                var coseno = Mathf.Cos(radiante);
                // Assi locali del cammino: la larghezza lungo la destra, la lunghezza lungo lo Z ruotato dell'imbardata.
                var locale = new Vector2(scarto.x * coseno - scarto.y * seno, scarto.x * seno + scarto.y * coseno);
                return Mathf.Abs(locale.x) <= Larghezza * 0.5f && Mathf.Abs(locale.y) <= Lunghezza * 0.5f;
            }
        }

        /// <summary>
        /// Il cammino dei tetti che va dalla facciata all'uscita in fondo al palazzo: la facciata è dove sta la folla, meno
        /// <see cref="DistanzaFollaDallaFacciata"/>, e il cammino entra nel palazzo di <see cref="ScostamentoCamminoDallaFacciata"/>.
        /// </summary>
        public static CamminoTetti CamminoDeiTetti(PostiMissioneGuasto piano, float altezzaPalazzo)
        {
            if (piano == null) throw new ArgumentNullException(nameof(piano));
            // Folla e cortile stanno davanti alla facciata: la facciata è quattro metri indietro rispetto alla folla.
            var versoCortile = piano.Cortile - piano.Folla;
            versoCortile.y = 0f;
            versoCortile = versoCortile.sqrMagnitude > 1e-4f ? versoCortile.normalized : Vector3.forward;
            var facciata = piano.Folla - versoCortile * DistanzaFollaDallaFacciata;
            var inizio = facciata + versoCortile * ScostamentoCamminoDallaFacciata;
            var verso = new Vector2(piano.UscitaTetti.x - inizio.x, piano.UscitaTetti.z - inizio.z);
            var lunghezza = Mathf.Max(verso.magnitude, LarghezzaCammino);
            var centro = new Vector3((inizio.x + piano.UscitaTetti.x) * 0.5f, QuotaCamminoTetti(altezzaPalazzo),
                (inizio.z + piano.UscitaTetti.z) * 0.5f);
            var rotazione = Mathf.Atan2(verso.x, verso.y) * Mathf.Rad2Deg;
            return new CamminoTetti(centro, LarghezzaCammino, lunghezza, rotazione);
        }

        /// <summary>
        /// I due punti della ronda dell'uomo di Ferracane: stanno sull'asse del cammino dei tetti, alla quota dei piedi, così
        /// la NavMesh cotta dal cammino li prende tutti e due.
        /// </summary>
        public static (Vector3 A, Vector3 B) RondaSuiTetti(PostiMissioneGuasto piano, float altezzaPalazzo)
        {
            var cammino = CamminoDeiTetti(piano, altezzaPalazzo);
            var quota = QuotaCamminoTetti(altezzaPalazzo);
            var direzione = Quaternion.Euler(0f, cammino.Rotazione, 0f) * Vector3.forward;
            var meta = cammino.Lunghezza * 0.5f;
            var a = cammino.Centro + direzione * (-meta * 0.2f);
            var b = cammino.Centro + direzione * (meta * 0.1f);
            a.y = quota;
            b.y = quota;
            return (a, b);
        }

        /// <summary>La quota dei piedi sul cammino dei tetti: cinque centimetri sopra il piano del tetto.</summary>
        public static float QuotaCamminoTetti(float altezzaPalazzo) => altezzaPalazzo + 0.05f;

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
