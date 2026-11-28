using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un sasso o una manciata di monete in volo: avanza sulla <see cref="VoloLancio"/> e cerca l'urto con un raggio tra due posizioni
    /// (Lucio, guardie e popolani esclusi): sui muri rimbalza, a terra si ferma. Dove si ferma fa una distrazione sul <see cref="CanaleRumori"/>; le monete richiamano i popolani
    /// vicini (<see cref="RichiamoMonete"/>). Poi resta a terra e sparisce.
    /// </summary>
    public sealed class Lanciato : MonoBehaviour
    {
        ConfigDistrazioni config;
        TipoLancio tipo;
        LayerMask ostacoli;
        VoloLancio volo;
        float aTerra = -1f;
        int rimbalzi;

        public TipoLancio Tipo => tipo;
        public bool Arrivato => aTerra >= 0f;
        /// <summary>Quanti popolani sono corsi alle monete (0 per un sasso).</summary>
        public int Richiamati { get; private set; }

        /// <summary>L'ultimo lancio arrivato, per le prove.</summary>
        public static Lanciato Ultimo { get; private set; }

        public void Parti(ConfigDistrazioni config, TipoLancio tipo, Vector3 velocita, LayerMask ostacoli)
        {
            this.config = config;
            this.tipo = tipo;
            this.ostacoli = ostacoli;
            volo = new VoloLancio(transform.position, velocita, config.Gravita);
        }

        void Update()
        {
            if (volo == null) return;
            if (Arrivato)
            {
                aTerra += Time.deltaTime;
                if (aTerra >= config.DurataATerra) Destroy(gameObject);
                return;
            }
            Vola(Time.deltaTime);
        }

        void Vola(float dt)
        {
            var prima = volo.Posizione;
            volo.Avanza(dt);
            if (Physics.Linecast(prima, volo.Posizione, out var colpo, ostacoli, QueryTriggerInteraction.Ignore))
            {
                if (VoloLancio.Appoggia(colpo.normal, config) || rimbalzi >= config.RimbalziMassimi)
                {
                    Arriva(colpo.point);
                    return;
                }
                rimbalzi++;
                volo.Rimbalza(colpo.point, colpo.normal, config.SmorzamentoRimbalzo);
            }
            transform.position = volo.Posizione;
            if (volo.Tempo > config.VoloMassimo) Destroy(gameObject);
        }

        void Arriva(Vector3 punto)
        {
            transform.position = punto;
            aTerra = 0f;
            var parametri = tipo == TipoLancio.Sasso ? config.Sasso : config.Monete;
            CanaleRumori.Emetti(new Rumore { Posizione = punto, Raggio = parametri.RaggioRumore, Distrazione = true });
            if (tipo == TipoLancio.Monete) Richiamati = RichiamaPopolani(punto);
            Ultimo = this;
        }

        int RichiamaPopolani(Vector3 punto)
        {
            var liberi = new List<Popolano>();
            foreach (var popolano in Popolano.Attivi)
                if (!popolano.Attratto) liberi.Add(popolano);
            var posizioni = liberi.ConvertAll(p => p.transform.position);
            var scelti = RichiamoMonete.Scegli(posizioni, punto, config);
            var richiamati = 0;
            for (var i = 0; i < scelti.Length; i++)
                if (liberi[scelti[i]].Richiama(RichiamoMonete.Posto(i, scelti.Length, punto, config), punto, config)) richiamati++;
            return richiamati;
        }
    }
}
