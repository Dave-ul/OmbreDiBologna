using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Mesh dei pannelli ad arco del portico.</summary>
    public static class MeshArco
    {
        const float AngoliUguali = 1e-4f;
        const float AreaDegenere = 1e-6f;

        /// <summary>
        /// Muro di luce <paramref name="luce"/> e altezza <paramref name="altezza"/> con un arco a tutto sesto
        /// aperto dal basso. L'origine è al centro dell'imposta sulla faccia esterna (Z = 0); il muro va indietro
        /// fino a Z = -spessore. Le facce sono la facciata, il retro e l'intradosso; i fianchi e la cima toccano
        /// pilastri e muro e restano aperti.
        /// </summary>
        public static DatiMesh Pannello(float luce, float altezza, float spessore, int segmenti)
        {
            var raggio = luce * 0.5f;
            if (luce <= 0f || spessore <= 0f || segmenti < 2 || altezza < raggio)
                throw new ArgumentException(
                    $"Arco di luce {luce} m in un pannello alto {altezza} m, spesso {spessore} m, con {segmenti} segmenti: " +
                    "servono luce e spessore positivi, almeno due segmenti e altezza non sotto il raggio.");

            var angoli = Angoli(raggio, altezza, segmenti);
            var mesh = new DatiMesh();
            Faccia(mesh, angoli, raggio, altezza, 0f, Vector3.forward);
            Faccia(mesh, angoli, raggio, altezza, -spessore, Vector3.back);
            Intradosso(mesh, angoli, raggio, spessore);
            return mesh;
        }

        /// <summary>Angoli dell'arco da destra (0) a sinistra (π), con quelli che puntano agli spigoli in alto.</summary>
        static List<float> Angoli(float raggio, float altezza, int segmenti)
        {
            var spigolo = Mathf.Atan2(altezza, raggio);
            var angoli = new List<float> { spigolo, Mathf.PI - spigolo };
            for (var i = 0; i <= segmenti; i++) angoli.Add(Mathf.PI * i / segmenti);
            angoli.Sort();
            for (var i = angoli.Count - 1; i > 0; i--)
                if (angoli[i] - angoli[i - 1] < AngoliUguali) angoli.RemoveAt(i);
            return angoli;
        }

        static Vector2 Direzione(float angolo) => new(Mathf.Cos(angolo), Mathf.Sin(angolo));

        /// <summary>Dove il raggio dal centro dell'imposta esce dal rettangolo del pannello.</summary>
        static Vector2 Bordo(float angolo, float raggio, float altezza)
        {
            var direzione = Direzione(angolo);
            var finoAlFianco = Mathf.Abs(direzione.x) > AngoliUguali ? raggio / Mathf.Abs(direzione.x) : float.MaxValue;
            var finoAllaCima = direzione.y > AngoliUguali ? altezza / direzione.y : float.MaxValue;
            return direzione * Mathf.Min(finoAlFianco, finoAllaCima);
        }

        /// <summary>Faccia piana a quota Z: strisce tra l'arco e il bordo del rettangolo, angolo per angolo.</summary>
        static void Faccia(DatiMesh mesh, List<float> angoli, float raggio, float altezza, float z, Vector3 normale)
        {
            for (var i = 0; i + 1 < angoli.Count; i++)
            {
                var interno = Direzione(angoli[i]) * raggio;
                var internoDopo = Direzione(angoli[i + 1]) * raggio;
                var esterno = Bordo(angoli[i], raggio, altezza);
                var esternoDopo = Bordo(angoli[i + 1], raggio, altezza);
                TriangoloSeNonDegenere(mesh, interno, internoDopo, esternoDopo, z, normale);
                TriangoloSeNonDegenere(mesh, interno, esternoDopo, esterno, z, normale);
            }
        }

        static void TriangoloSeNonDegenere(DatiMesh mesh, Vector2 a, Vector2 b, Vector2 c, float z, Vector3 normale)
        {
            var area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
            if (area < AreaDegenere) return;
            mesh.Triangolo(new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(c.x, c.y, z), normale, a, b, c);
        }

        /// <summary>Sotto dell'arco, rivolto verso il centro; u è la lunghezza lungo l'arco.</summary>
        static void Intradosso(DatiMesh mesh, List<float> angoli, float raggio, float spessore)
        {
            for (var i = 0; i + 1 < angoli.Count; i++)
            {
                var a = Direzione(angoli[i]) * raggio;
                var b = Direzione(angoli[i + 1]) * raggio;
                var medio = Direzione((angoli[i] + angoli[i + 1]) * 0.5f);
                var u = angoli[i] * raggio;
                var uDopo = angoli[i + 1] * raggio;
                mesh.Quadrilatero(new Vector3(a.x, a.y, 0f), new Vector3(b.x, b.y, 0f), new Vector3(b.x, b.y, -spessore),
                    new Vector3(a.x, a.y, -spessore), new Vector3(-medio.x, -medio.y, 0f),
                    new Vector2(u, 0f), new Vector2(uDopo, 0f), new Vector2(uDopo, spessore), new Vector2(u, spessore));
            }
        }
    }
}
