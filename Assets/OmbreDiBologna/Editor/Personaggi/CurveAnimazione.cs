using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Riduzione delle curve delle clip umanoidi: meno chiavi possibile restando entro un errore dato.</summary>
    public static class CurveAnimazione
    {
        /// <summary>Frazione di un muscolo: circa un terzo di grado, mezzo centimetro sulla punta di una gamba.</summary>
        public const float TolleranzaMuscolo = 0.004f;
        public const float TolleranzaDita = 0.03f;
        public const float TolleranzaRadice = 0.0015f;

        /// <summary>I bersagli IK di mani e piedi che l'FBX porta con sé: il gioco non li usa.</summary>
        public static bool Inutile(string proprieta) =>
            proprieta.IndexOf("scale", StringComparison.OrdinalIgnoreCase) >= 0
            || proprieta.StartsWith("LeftFootT.", StringComparison.Ordinal) || proprieta.StartsWith("LeftFootQ.", StringComparison.Ordinal)
            || proprieta.StartsWith("RightFootT.", StringComparison.Ordinal) || proprieta.StartsWith("RightFootQ.", StringComparison.Ordinal)
            || proprieta.StartsWith("LeftHandT.", StringComparison.Ordinal) || proprieta.StartsWith("LeftHandQ.", StringComparison.Ordinal)
            || proprieta.StartsWith("RightHandT.", StringComparison.Ordinal) || proprieta.StartsWith("RightHandQ.", StringComparison.Ordinal);

        public static float Tolleranza(string proprieta)
        {
            if (proprieta.StartsWith("RootT.", StringComparison.Ordinal) || proprieta.StartsWith("RootQ.", StringComparison.Ordinal))
                return TolleranzaRadice;
            return proprieta.StartsWith("LeftHand.", StringComparison.Ordinal) || proprieta.StartsWith("RightHand.", StringComparison.Ordinal)
                ? TolleranzaDita : TolleranzaMuscolo;
        }

        /// <summary>Spezzata con meno punti che resta entro la tolleranza da tutti i campioni (Douglas-Peucker sui valori).</summary>
        public static AnimationCurve Riduci(float[] tempi, float[] valori, float tolleranza)
        {
            var tieni = new bool[tempi.Length];
            tieni[0] = tieni[^1] = true;
            var pila = new Stack<(int Da, int A)>();
            pila.Push((0, tempi.Length - 1));
            while (pila.Count > 0)
            {
                var (da, a) = pila.Pop();
                var peggiore = -1;
                var errore = tolleranza;
                for (var i = da + 1; i < a; i++)
                {
                    var atteso = Mathf.Lerp(valori[da], valori[a], (tempi[i] - tempi[da]) / (tempi[a] - tempi[da]));
                    if (Mathf.Abs(valori[i] - atteso) <= errore) continue;
                    errore = Mathf.Abs(valori[i] - atteso);
                    peggiore = i;
                }
                if (peggiore < 0) continue;
                tieni[peggiore] = true;
                pila.Push((da, peggiore));
                pila.Push((peggiore, a));
            }
            var chiavi = new List<Keyframe>();
            for (var i = 0; i < tempi.Length; i++) if (tieni[i]) chiavi.Add(new Keyframe(tempi[i], valori[i], 0f, 0f));
            for (var i = 0; i + 1 < chiavi.Count; i++)
            {
                var (da, a) = (chiavi[i], chiavi[i + 1]);
                da.outTangent = a.inTangent = (a.value - da.value) / (a.time - da.time);
                chiavi[i] = da;
                chiavi[i + 1] = a;
            }
            return new AnimationCurve(chiavi.ToArray());
        }

        public static float[] Tempi(float durata, float fps)
        {
            var passi = Mathf.Max(1, Mathf.RoundToInt(durata * fps));
            var tempi = new float[passi + 1];
            for (var i = 0; i <= passi; i++) tempi[i] = durata * i / passi;
            return tempi;
        }

        /// <summary>
        /// Lo spostamento della radice resta nella posa: con <c>applyRootMotion</c> spento il gioco lo butterebbe, e chi muore
        /// resterebbe disteso a mezz'aria. Il verso si prende dal corpo solo per gli FBX, che guardano all'indietro.
        /// </summary>
        public static void RadiceNellaPosa(AnimationClip clip, bool ciclo, bool versoOriginale)
        {
            var dati = AnimationUtility.GetAnimationClipSettings(clip);
            dati.loopTime = ciclo;
            dati.loopBlend = false;
            dati.loopBlendOrientation = dati.loopBlendPositionY = dati.loopBlendPositionXZ = true;
            dati.keepOriginalPositionY = true;
            dati.keepOriginalOrientation = dati.keepOriginalPositionXZ = versoOriginale;
            dati.heightFromFeet = false;
            AnimationUtility.SetAnimationClipSettings(clip, dati);
        }
    }
}
