using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Forme tornite attorno all'asse verticale: botte con la pancia e due cerchi, sacco legato in cima. Il profilo
    /// è una lista di (raggio, quota) dal basso verso l'alto, in parti del raggio e dell'altezza dell'oggetto.
    /// </summary>
    public static class FormeTornite
    {
        const int LatiBotte = 10;
        const int LatiSacco = 8;
        const float SporgenzaCerchio = 0.02f;

        static readonly Vector2[] ProfiloBotte =
        {
            new(0f, 0f), new(0.8f, 0f), new(0.96f, 0.3f), new(1f, 0.5f), new(0.96f, 0.7f), new(0.8f, 1f),
            new(0.72f, 1f), new(0.72f, 0.95f), new(0f, 0.95f),
        };

        static readonly Vector2[] ProfiloSacco =
        {
            new(0f, 0f), new(0.85f, 0f), new(1f, 0.14f), new(0.94f, 0.5f), new(0.66f, 0.74f), new(0.22f, 0.82f),
            new(0.36f, 1f), new(0f, 0.96f),
        };

        /// <summary>Fasce dei due cerchi: quota di inizio e di fine, in parti dell'altezza.</summary>
        static readonly Vector2[] Cerchi = { new(0.16f, 0.22f), new(0.78f, 0.84f) };

        public static void Botte(DatiMesh mesh, float x, float raggio, float altezza)
        {
            Tornisci(mesh, x, raggio, altezza, ProfiloBotte, LatiBotte);
            foreach (var cerchio in Cerchi)
            {
                var basso = RaggioA(ProfiloBotte, cerchio.x) - SporgenzaCerchio;
                var alto = RaggioA(ProfiloBotte, cerchio.y) - SporgenzaCerchio;
                Tornisci(mesh, x, raggio, altezza, new[]
                {
                    new Vector2(basso, cerchio.x), new Vector2(basso + SporgenzaCerchio * 3f, cerchio.x),
                    new Vector2(alto + SporgenzaCerchio * 3f, cerchio.y), new Vector2(alto, cerchio.y),
                }, LatiBotte);
            }
        }

        public static void Sacco(DatiMesh mesh, float raggio, float altezza) =>
            Tornisci(mesh, 0f, raggio, altezza, ProfiloSacco, LatiSacco);

        static void Tornisci(DatiMesh mesh, float x, float raggio, float altezza, Vector2[] profilo, int lati)
        {
            var apotema = Mathf.Cos(Mathf.PI / lati);
            var lato = 2f * raggio * Mathf.Sin(Mathf.PI / lati);
            for (var p = 0; p + 1 < profilo.Length; p++)
            {
                var da = new Vector2(profilo[p].x * raggio, profilo[p].y * altezza);
                var a = new Vector2(profilo[p + 1].x * raggio, profilo[p + 1].y * altezza);
                var pendenza = new Vector2(a.y - da.y, (da.x - a.x) * apotema).normalized;
                for (var i = 0; i < lati; i++)
                {
                    var a0 = Mathf.PI * 2f * i / lati;
                    var a1 = Mathf.PI * 2f * (i + 1) / lati;
                    var medio = (a0 + a1) * 0.5f;
                    var normale = new Vector3(Mathf.Cos(medio) * pendenza.x, pendenza.y, Mathf.Sin(medio) * pendenza.x);
                    Faccia(mesh, Punto(x, da, a0), Punto(x, da, a1), Punto(x, a, a1), Punto(x, a, a0), da.x, a.x, normale,
                        lato * i, lato);
                }
            }
        }

        static void Faccia(DatiMesh mesh, Vector3 basso0, Vector3 basso1, Vector3 alto1, Vector3 alto0, float raggioBasso,
            float raggioAlto, Vector3 normale, float u, float lato)
        {
            var v0 = basso0.y + raggioBasso;
            var v1 = alto0.y + raggioAlto;
            if (raggioBasso <= 0f)
                mesh.Triangolo(basso0, alto1, alto0, normale, new Vector2(u, v0), new Vector2(u + lato, v1), new Vector2(u, v1));
            else if (raggioAlto <= 0f)
                mesh.Triangolo(basso0, basso1, alto0, normale, new Vector2(u, v0), new Vector2(u + lato, v0), new Vector2(u, v1));
            else
                mesh.Quadrilatero(basso0, basso1, alto1, alto0, normale, new Vector2(u, v0), new Vector2(u + lato, v0),
                    new Vector2(u + lato, v1), new Vector2(u, v1));
        }

        static Vector3 Punto(float x, Vector2 profilo, float angolo) =>
            new(x + Mathf.Cos(angolo) * profilo.x, profilo.y, Mathf.Sin(angolo) * profilo.x);

        static float RaggioA(Vector2[] profilo, float quota)
        {
            for (var i = 1; i + 1 < profilo.Length; i++)
                if (quota >= profilo[i].y && quota <= profilo[i + 1].y && profilo[i + 1].y > profilo[i].y)
                    return Mathf.Lerp(profilo[i].x, profilo[i + 1].x, Mathf.InverseLerp(profilo[i].y, profilo[i + 1].y, quota));
            return 1f;
        }
    }
}
