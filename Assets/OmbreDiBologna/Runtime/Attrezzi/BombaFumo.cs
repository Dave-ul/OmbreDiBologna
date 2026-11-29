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
        Material materialeFumo;
        LayerMask ostacoli;
        VoloLancio volo;
        bool scoppiata;

        public void Parti(ConfigAttrezzi config, Vector3 velocita, LayerMask ostacoli, Material materialeFumo)
        {
            this.config = config;
            this.ostacoli = ostacoli;
            this.materialeFumo = materialeFumo;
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
            CreaNube(punto);
            Destroy(gameObject, config.Nube.Durata);
        }

        void CreaNube(Vector3 punto)
        {
            var sfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sfera.name = "Nube di fumo";
            Destroy(sfera.GetComponent<Collider>());
            sfera.transform.SetParent(transform, true);
            sfera.transform.position = punto + Vector3.up * (config.Nube.Raggio * QuotaNube);
            sfera.transform.localScale = Vector3.one * (config.Nube.Raggio * 2f);
            if (materialeFumo != null) sfera.GetComponent<Renderer>().sharedMaterial = materialeFumo;
        }
    }
}
