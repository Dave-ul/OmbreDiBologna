using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I sottotitoli dell'HUD: un testo che resta per tot secondi, e niente se l'opzione dei sottotitoli è spenta. Il testo
    /// arriva dai dialoghi del 5.4; qui c'è solo quando si vede.
    /// </summary>
    public sealed class Sottotitoli
    {
        public string Testo { get; private set; } = "";

        /// <summary>Secondi che restano al testo.</summary>
        public float Resta { get; private set; }

        public bool Visibile => Resta > 0f && !string.IsNullOrEmpty(Testo);

        /// <summary>Mostra un testo per i secondi dati; con i sottotitoli spenti non mostra niente.</summary>
        public void Mostra(string testo, float secondi, bool attivi)
        {
            if (!attivi || secondi <= 0f || string.IsNullOrWhiteSpace(testo))
            {
                Pulisci();
                return;
            }
            Testo = testo.Trim();
            Resta = secondi;
        }

        public void Aggiorna(float dt)
        {
            if (Resta <= 0f) return;
            Resta = Mathf.Max(0f, Resta - dt);
            if (Resta <= 0f) Testo = "";
        }

        public void Pulisci()
        {
            Testo = "";
            Resta = 0f;
        }
    }
}
