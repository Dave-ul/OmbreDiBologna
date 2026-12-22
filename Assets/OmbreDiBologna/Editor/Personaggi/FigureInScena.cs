using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Posa una figura del 9.4 dentro un genitore, sotto un figlio vuoto "Figura" (che altro codice cerca per scalarne,
    /// inclinarla o sdraiarla), con i perni di spalle e anche collegati agli ossi veri da <see cref="OssaDaPerni"/>.
    /// </summary>
    public static class FigureInScena
    {
        /// <summary>Crea "Figura" sotto <paramref name="genitore"/> con dentro il prefab del ruolo e quattro perni.</summary>
        public static CostruttorePopolano.Perni Metti(Transform genitore, RuoloFigura ruolo, int seme, float altezza = 0f)
        {
            var figura = new GameObject("Figura").transform;
            figura.SetParent(genitore, false);
            figura.localPosition = Vector3.zero;
            figura.localRotation = Quaternion.identity;
            figura.localScale = Vector3.one;
            // Istanza del prefab, non una copia: nella scena restano solo le differenze, non tutto lo scheletro.
            var istanza = (GameObject)PrefabUtility.InstantiatePrefab(CostruttoreFigure.Crea(ruolo, seme), figura);
            istanza.transform.localPosition = Vector3.zero;
            istanza.transform.localRotation = Quaternion.identity;
            var config = CostruttoreFigure.Config();
            var altezzaFigura = Mathf.Max(0.01f, SceltaFigura.Di(ruolo, seme, config).Altezza);
            var scala = altezza > 0f ? altezza / altezzaFigura : 1f;
            istanza.transform.localScale = Vector3.one * scala;
            if (ruolo == RuoloFigura.Lucio) MaiCullare(istanza);

            var ossa = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var t in istanza.GetComponentsInChildren<Transform>(true))
                if (!ossa.ContainsKey(t.name)) ossa[t.name] = t;

            Transform CreaPerno(string nome, string osso)
            {
                var perno = new GameObject(nome).transform;
                perno.SetParent(figura, false);
                perno.localRotation = Quaternion.identity;
                perno.localScale = Vector3.one;
                perno.localPosition = ossa.TryGetValue(osso, out var os)
                    ? figura.InverseTransformPoint(os.position)
                    : Vector3.zero;
                return perno;
            }

            var spallaSinistra = CreaPerno("Spalla sinistra", "upperarm_l");
            var spallaDestra = CreaPerno("Spalla destra", "upperarm_r");
            var ancaSinistra = CreaPerno("Anca sinistra", "thigh_l");
            var ancaDestra = CreaPerno("Anca destra", "thigh_r");

            var coppie = new List<OssaDaPerni.Coppia>();
            void Aggiungi(Transform perno, string nomeOsso)
            {
                if (!ossa.TryGetValue(nomeOsso, out var osso)) return;
                coppie.Add(new OssaDaPerni.Coppia
                {
                    Perno = perno, Osso = osso, Scarto = PernoOsso.Scarto(perno.rotation, osso.rotation),
                });
            }
            Aggiungi(spallaSinistra, "upperarm_l");
            Aggiungi(spallaDestra, "upperarm_r");
            Aggiungi(ancaSinistra, "thigh_l");
            Aggiungi(ancaDestra, "thigh_r");
            figura.gameObject.AddComponent<OssaDaPerni>().Imposta(coppie.ToArray());
            return new CostruttorePopolano.Perni(figura, spallaSinistra, spallaDestra, ancaSinistra, ancaDestra);
        }

        /// <summary>L'ultimo livello del LODGroup non si culli mai: anche lontano la figura resta visibile.</summary>
        static void MaiCullare(GameObject istanza)
        {
            var gruppo = istanza.GetComponent<LODGroup>();
            if (gruppo == null) return;
            var lodi = gruppo.GetLODs();
            if (lodi.Length == 0) return;
            lodi[lodi.Length - 1].screenRelativeTransitionHeight = 0f;
            gruppo.SetLODs(lodi);
        }
    }
}
