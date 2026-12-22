using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Posa una figura del 9.4 dentro un genitore, sotto un figlio vuoto "Figura" (che altro codice cerca per scalarne o
    /// alzarne la figura). Il prefab ha già l'Animator e il controller delle animazioni; qui si aggiunge il ponte
    /// <see cref="AnimatoreFigura"/> con la configurazione e la scala vera. Dal passo B non ci sono più perni di spalle
    /// e anche: i gesti li fa lo scheletro animato, le armi stanno sull'osso della mano.
    /// </summary>
    public static class FigureInScena
    {
        /// <summary>Crea "Figura" sotto <paramref name="genitore"/> con dentro il prefab del ruolo e il suo animatore.</summary>
        public static Transform Metti(Transform genitore, RuoloFigura ruolo, int seme, float altezza = 0f)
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

            var animazioni = AssetGenerati.Configurazione<ConfigAnimazioni>("ConfigAnimazioni");
            if (animazioni != null)
            {
                // Il ponte sta nel prefab (vedi CostruttoreFigure); qui prende configurazione e scala vere.
                if (!istanza.TryGetComponent<AnimatoreFigura>(out var ponte)) ponte = istanza.AddComponent<AnimatoreFigura>();
                ponte.Imposta(animazioni, scala);
            }
            return figura;
        }

        /// <summary>L'animatore della figura appena messa, per chi deve collegarlo a un <c>Anima*</c>.</summary>
        public static AnimatoreFigura Animatore(Transform figura) =>
            figura != null ? figura.GetComponentInChildren<AnimatoreFigura>(true) : null;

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
