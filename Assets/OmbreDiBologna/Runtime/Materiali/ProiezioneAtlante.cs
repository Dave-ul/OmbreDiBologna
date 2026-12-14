using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Coordinate di texture dei pezzi che non si ripetono (finestre, portoni): ogni faccia prende un riquadro
    /// dell'atlante. Le facce davanti e dietro, quelle che guardano lungo Z locale del pezzo, prendono il disegno
    /// del seme; i fianchi e le facce sopra e sotto un riquadro neutro.
    /// </summary>
    public static class ProiezioneAtlante
    {
        const float SogliaZ = 0.5f;

        public static Vector2[] Riquadri(Vector3[] vertici, Vector3[] normali, int[] triangoli, AtlanteEdifici atlante,
            string riquadroFinestra)
        {
            Controlla(vertici, normali, triangoli, atlante, riquadroFinestra);
            var mappate = new Vector2[vertici.Length];
            foreach (var isola in ProiezioneUv.Isole(triangoli, vertici.Length))
            {
                var normale = NormaleMedia(isola, normali);
                var riquadro = Mathf.Abs(normale.z) >= SogliaZ ? riquadroFinestra : SceltaUv.RiquadroNeutro;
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

        /// <summary>Normale della faccia: media delle normali, arrotondata all'asse dominante.</summary>
        static Vector3 NormaleMedia(List<int> isola, Vector3[] normali)
        {
            var somma = Vector3.zero;
            foreach (var indice in isola) somma += normali[indice];
            if (somma == Vector3.zero) return Vector3.up;
            var (x, y, z) = (Mathf.Abs(somma.x), Mathf.Abs(somma.y), Mathf.Abs(somma.z));
            if (x >= y && x >= z) return new Vector3(Mathf.Sign(somma.x), 0f, 0f);
            if (y >= z) return new Vector3(0f, Mathf.Sign(somma.y), 0f);
            return new Vector3(0f, 0f, Mathf.Sign(somma.z));
        }

        /// <summary>Coordinate 0-1 della faccia: gli assi che la normale non usa, normalizzati sul suo riquadro.</summary>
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
            var (x, y, z) = (Mathf.Abs(normale.x), Mathf.Abs(normale.y), Mathf.Abs(normale.z));
            if (x >= y && x >= z) return new Vector2(normale.x >= 0f ? -vertice.z : vertice.z, vertice.y);
            if (y >= z) return new Vector2(vertice.x, normale.y >= 0f ? vertice.z : -vertice.z);
            return new Vector2(normale.z >= 0f ? vertice.x : -vertice.x, vertice.y);
        }
    }
}
