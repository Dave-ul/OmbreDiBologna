using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Coordinate di texture dei pezzi che non si ripetono (finestre, portoni): ogni faccia prende un riquadro
    /// dell'atlante. Le facce verticali hanno U lungo il muro (destra vedendo la faccia da fuori) e V verso l'alto,
    /// qualunque sia la direzione della parete; i fianchi e le facce sopra e sotto un riquadro neutro.
    /// I triangoli di DatiMesh non condividono vertici: le isole si riconoscono dalla posizione uguale, così i due
    /// triangoli di un pannello formano un unico riquadro.
    /// </summary>
    public static class ProiezioneAtlante
    {
        const float Verticale = 0.5f;

        public static Vector2[] Riquadri(Vector3[] vertici, Vector3[] normali, int[] triangoli, AtlanteEdifici atlante,
            string riquadroFinestra)
        {
            Controlla(vertici, normali, triangoli, atlante, riquadroFinestra);
            var mappate = new Vector2[vertici.Length];
            foreach (var isola in Isole(triangoli, vertici, normali))
            {
                var normale = NormaleMedia(isola, normali);
                var riquadro = Mathf.Abs(normale.y) < Verticale ? riquadroFinestra : SceltaUv.RiquadroNeutro;
                var piane = Piane(isola, vertici, normale);
                var mappateIsola = atlante.Mappa(piane, riquadro);
                for (var i = 0; i < isola.Count; i++) mappate[isola[i]] = mappateIsola[i];
            }
            return mappate;
        }

        static void Controlla(Vector3[] vertici, Vector3[] normali, int[] triangoli, AtlanteEdifici atlante, string riquadro)
        {
            if (vertici == null) throw new ArgumentException("Servono i vertici.", nameof(vertici));
            if (normali == null) throw new ArgumentException("Servono le normali.", nameof(normali));
            if (triangoli == null) throw new ArgumentException("Servono i triangoli.", nameof(triangoli));
            if (atlante == null) throw new ArgumentException("Serve l'atlante.", nameof(atlante));
            if (string.IsNullOrEmpty(riquadro)) throw new ArgumentException("Serve un riquadro di finestra.", nameof(riquadro));
            if (normali.Length != vertici.Length)
                throw new ArgumentException($"{normali.Length} normali per {vertici.Length} vertici.", nameof(normali));
        }

        /// <summary>Vertici uguali (anche se ripetuti da DatiMesh) appartengono alla stessa isola.</summary>
        static List<List<int>> Isole(int[] triangoli, Vector3[] vertici, Vector3[] normali)
        {
            var quante = vertici.Length;
            var padre = new int[quante];
            for (var i = 0; i < quante; i++) padre[i] = i;
            for (var t = 0; t + 2 < triangoli.Length; t += 3)
            {
                Unisci(padre, triangoli[t], triangoli[t + 1]);
                Unisci(padre, triangoli[t + 1], triangoli[t + 2]);
            }
            var perPosizione = new Dictionary<(long x, long y, long z, long nx, long ny, long nz), int>(quante);
            for (var i = 0; i < quante; i++)
            {
                var p = vertici[i];
                var n = normali[i];
                var chiave = ((long)Math.Round(p.x * 10000.0), (long)Math.Round(p.y * 10000.0), (long)Math.Round(p.z * 10000.0),
                    (long)Math.Round(n.x * 1000.0), (long)Math.Round(n.y * 1000.0), (long)Math.Round(n.z * 1000.0));
                if (perPosizione.TryGetValue(chiave, out var primo)) Unisci(padre, primo, i);
                else perPosizione[chiave] = i;
            }
            var perRadice = new Dictionary<int, List<int>>();
            for (var i = 0; i < quante; i++)
            {
                var radice = Radice(padre, i);
                if (!perRadice.TryGetValue(radice, out var isola)) perRadice[radice] = isola = new List<int>();
                isola.Add(i);
            }
            return new List<List<int>>(perRadice.Values);
        }

        static int Radice(int[] padre, int i)
        {
            while (padre[i] != i)
            {
                padre[i] = padre[padre[i]];
                i = padre[i];
            }
            return i;
        }

        static void Unisci(int[] padre, int a, int b)
        {
            var ra = Radice(padre, a);
            var rb = Radice(padre, b);
            if (ra != rb) padre[ra] = rb;
        }

        /// <summary>Normale vera della faccia: media delle normali, normalizzata (non arrotondata agli assi).</summary>
        static Vector3 NormaleMedia(List<int> isola, Vector3[] normali)
        {
            var somma = Vector3.zero;
            foreach (var indice in isola) somma += normali[indice];
            return somma.sqrMagnitude > 1e-10f ? somma.normalized : Vector3.up;
        }

        /// <summary>Coordinate 0-1 della faccia: U lungo il muro (destra vista da fuori) e V verso l'alto.</summary>
        static Vector2[] Piane(List<int> isola, Vector3[] vertici, Vector3 normale)
        {
            var minimo = new Vector2(float.MaxValue, float.MaxValue);
            var massimo = new Vector2(float.MinValue, float.MinValue);
            var piane = new Vector2[isola.Count];
            for (var i = 0; i < isola.Count; i++)
            {
                piane[i] = Piana(vertici[isola[i]], normale);
                minimo = Vector2.Min(minimo, piane[i]);
                massimo = Vector2.Max(massimo, piane[i]);
            }
            var estensione = massimo - minimo;
            for (var i = 0; i < piane.Length; i++)
                piane[i] = new Vector2(
                    estensione.x > 1e-5f ? (piane[i].x - minimo.x) / estensione.x : 0.5f,
                    estensione.y > 1e-5f ? (piane[i].y - minimo.y) / estensione.y : 0.5f);
            return piane;
        }

        static Vector2 Piana(Vector3 vertice, Vector3 normale)
        {
            if (Mathf.Abs(normale.y) < Verticale)
            {
                var orizzontale = new Vector3(normale.x, 0f, normale.z).normalized;
                // Destra vedendo la faccia da fuori: con la normale su +Z dà +X, su -Z dà -X, su +X dà -Z.
                var destra = Vector3.Cross(Vector3.up, orizzontale);
                return new Vector2(Vector3.Dot(vertice, destra), vertice.y);
            }
            var (x, y, z) = (Mathf.Abs(normale.x), Mathf.Abs(normale.y), Mathf.Abs(normale.z));
            if (y >= z) return new Vector2(vertice.x, normale.y >= 0f ? vertice.z : -vertice.z);
            if (x >= z) return new Vector2(normale.x >= 0f ? -vertice.z : vertice.z, vertice.y);
            return new Vector2(normale.z >= 0f ? vertice.x : -vertice.x, vertice.y);
        }
    }
}
