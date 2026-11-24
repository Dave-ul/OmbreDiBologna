using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Dopo l'unione delle mesh, un isolato tiene ancora un oggetto per ogni appiglio e per ogni blocco solido. Qui gli appigli
    /// diventano un solo <see cref="GruppoAppigli"/> sull'isolato e i box collider dritti passano al loro pezzo (la casa, il
    /// muro, la torre) come collider con il centro spostato; gli oggetti rimasti vuoti si tolgono.
    /// </summary>
    public static class CompattaIsolato
    {
        const float AngoloTrascurabile = 0.01f;

        public readonly struct Esito
        {
            public readonly int Appigli;
            public readonly int Collider;
            public readonly int OggettiTolti;

            public Esito(int appigli, int collider, int oggettiTolti)
            {
                Appigli = appigli;
                Collider = collider;
                OggettiTolti = oggettiTolti;
            }
        }

        public static Esito Compatta(Transform isolato)
        {
            var appigli = RaccogliAppigli(isolato);
            var collider = SpostaCollider(isolato);
            return new Esito(appigli, collider, UnioneIsolato.TogliVuoti(isolato));
        }

        static int RaccogliAppigli(Transform isolato)
        {
            var prese = new List<AppiglioLocale>();
            foreach (var appiglio in isolato.GetComponentsInChildren<Appiglio>(true))
            {
                var t = appiglio.transform;
                var fuori = isolato.InverseTransformDirection(t.forward);
                prese.Add(new AppiglioLocale
                {
                    Posizione = isolato.InverseTransformPoint(t.position),
                    Imbardata = Mathf.Atan2(fuori.x, fuori.z) * Mathf.Rad2Deg,
                    Larghezza = appiglio.Larghezza,
                    Sommita = appiglio.Sommita,
                });
                Object.DestroyImmediate(appiglio);
            }
            if (prese.Count > 0) isolato.gameObject.AddComponent<GruppoAppigli>().Imposta(prese);
            return prese.Count;
        }

        /// <summary>Un box collider su un figlio dritto rispetto al suo pezzo diventa un box collider del pezzo.</summary>
        static int SpostaCollider(Transform isolato)
        {
            var spostati = 0;
            foreach (var box in isolato.GetComponentsInChildren<BoxCollider>(true))
            {
                var t = box.transform;
                var pezzo = Pezzo(isolato, t);
                if (pezzo == null || pezzo == t) continue;
                var relativa = Quaternion.Inverse(pezzo.rotation) * t.rotation;
                if (Quaternion.Angle(relativa, Quaternion.identity) > AngoloTrascurabile) continue;
                var scala = Vector3.Scale(t.lossyScale, Inversa(pezzo.lossyScale));
                var nuovo = pezzo.gameObject.AddComponent<BoxCollider>();
                nuovo.center = pezzo.InverseTransformPoint(t.TransformPoint(box.center));
                nuovo.size = Vector3.Scale(box.size, new Vector3(Mathf.Abs(scala.x), Mathf.Abs(scala.y), Mathf.Abs(scala.z)));
                Object.DestroyImmediate(box);
                spostati++;
            }
            return spostati;
        }

        /// <summary>Il figlio diretto dell'isolato che contiene <paramref name="t"/>.</summary>
        static Transform Pezzo(Transform isolato, Transform t)
        {
            while (t != null && t.parent != isolato) t = t.parent;
            return t;
        }

        static Vector3 Inversa(Vector3 v) => new(1f / v.x, 1f / v.y, 1f / v.z);
    }
}
