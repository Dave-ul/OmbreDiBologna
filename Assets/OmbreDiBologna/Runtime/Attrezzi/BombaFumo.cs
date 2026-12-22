using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La bomba di fumo: vola ad arco, all'arrivo lascia una <see cref="NubeFumo"/> nel registro (che acceca le guardie), fa un
    /// rumore leggero e una sfera grigia semitrasparente che sparisce alla fine della durata.
    /// </summary>
    public sealed class BombaFumo : MonoBehaviour
    {
        /// <summary>Il centro della nube visibile sta a questa frazione del raggio sopra il punto d'arrivo.</summary>
        const float QuotaNube = 0.6f;

        ConfigAttrezzi config;
        LayerMask ostacoli;
        VoloLancio volo;
        bool scoppiata;

        public void Parti(ConfigAttrezzi config, Vector3 velocita, LayerMask ostacoli, Material materialeFumo)
        {
            this.config = config;
            this.ostacoli = ostacoli;
            volo = new VoloLancio(transform.position, velocita, config.Nube.Gravita);
        }

        void Update()
        {
            if (volo == null || scoppiata) return;
            var prima = volo.Posizione;
            volo.Avanza(Time.deltaTime);
            if (Physics.Linecast(prima, volo.Posizione, out var colpo, ostacoli, QueryTriggerInteraction.Ignore))
            {
                Scoppia(colpo.point);
                return;
            }
            transform.position = volo.Posizione;
        }

        void Scoppia(Vector3 punto)
        {
            scoppiata = true;
            volo = null;
            transform.position = punto;
            NubiFumo.Pulisci(Time.time);
            NubiFumo.Aggiungi(new NubeFumo
            {
                Centro = punto + Vector3.up * (config.Nube.Raggio * QuotaNube),
                Raggio = config.Nube.Raggio,
                Nata = Time.time,
                Durata = config.Nube.Durata,
            });
            CanaleRumori.Emetti(new Rumore { Posizione = punto, Raggio = config.Nube.RaggioRumore, Distrazione = false });
            EffettiScena.Istanza?.NubeFumo(punto + Vector3.up * (config.Nube.Raggio * QuotaNube), config.Nube.Raggio,
                config.Nube.Durata, punto.y);
            Destroy(gameObject, config.Nube.Durata);
        }
    }
}
