using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Barra del sospetto sopra la testa della guardia, sempre girata verso la telecamera: si riempie da sinistra col sospetto e
    /// prende il colore dello stato. Da tranquilla e senza sospetto non si vede; abbattuta sparisce.
    /// </summary>
    public sealed class BarraSospetto : MonoBehaviour
    {
        static readonly int ColoreBase = Shader.PropertyToID("_BaseColor");

        [SerializeField] Guardia guardia;
        [SerializeField] Renderer sfondo;
        [SerializeField] Renderer riempimento;

        MaterialPropertyBlock blocco;
        Camera telecamera;

        public void Imposta(Guardia guardia, Renderer sfondo, Renderer riempimento)
        {
            this.guardia = guardia;
            this.sfondo = sfondo;
            this.riempimento = riempimento;
        }

        /// <summary>Scala e scostamento del riempimento, nella larghezza della barra, per il sospetto dato.</summary>
        public static (float Scala, float Scostamento) Riempimento(float sospetto, float larghezza)
        {
            var scala = Mathf.Clamp01(sospetto);
            return (scala, -(1f - scala) * larghezza * 0.5f);
        }

        void Awake() => blocco = new MaterialPropertyBlock();

        void LateUpdate()
        {
            var config = guardia.Config;
            var visibile = !guardia.Abbattuta && (guardia.Stato != StatoGuardia.Tranquilla || guardia.Sospetto > 0f);
            sfondo.enabled = visibile;
            riempimento.enabled = visibile;
            if (!visibile) return;
            var (scala, scostamento) = Riempimento(guardia.Sospetto, config.DimensioniBarra.x);
            var pezzo = riempimento.transform;
            pezzo.localScale = new Vector3(config.DimensioniBarra.x * scala, config.DimensioniBarra.y, 1f);
            pezzo.localPosition = new Vector3(scostamento, 0f, pezzo.localPosition.z);
            blocco.SetColor(ColoreBase, config.ColoreBarra(guardia.Stato));
            riempimento.SetPropertyBlock(blocco);
            if (telecamera == null) telecamera = Camera.main;
            if (telecamera != null) transform.rotation = telecamera.transform.rotation;
        }
    }
}
