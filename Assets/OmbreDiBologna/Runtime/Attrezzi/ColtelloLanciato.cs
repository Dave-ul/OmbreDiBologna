using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un coltello in volo: avanza sulla parabola di <see cref="VoloColtello"/> e cerca l'urto con un raggio tra due posizioni
    /// (Lucio, guardie e popolani esclusi). Sul muro si conficca, oltre la portata cade e sparisce; se il segmento tocca il
    /// busto di una guardia la colpisce mai parato, con i reati e i testimoni del colpo normale.
    /// </summary>
    public sealed class ColtelloLanciato : MonoBehaviour
    {
        const float RaggioLanterna = 0.3f;

        readonly List<Vector3> centri = new();
        readonly List<Guardia> guardie = new();
        readonly List<Vector3> centriLanterne = new();
        readonly List<LanternaRonda> lanterne = new();

        ConfigAttrezzi config;
        NotorietaLucio notorieta;
        LayerMask ostacoli;
        Vector3 velocita;
        Vector3 partenza;
        float percorso;
        float tempoFermo;
        float tempoCaduto;
        bool conficcato;
        bool caduto;

        /// <summary>L'ultimo coltello lanciato, per le prove.</summary>
        public static ColtelloLanciato Ultimo { get; private set; }
        /// <summary>Si è fermato su un ostacolo.</summary>
        public bool Conficcato => conficcato;
        /// <summary>Ha colpito una guardia.</summary>
        public bool HaColpito { get; private set; }
        public string Bersaglio { get; private set; } = "";

        public void Parti(ConfigAttrezzi config, Vector3 velocita, LayerMask ostacoli, NotorietaLucio notorieta)
        {
            this.config = config;
            this.velocita = velocita;
            this.ostacoli = ostacoli;
            this.notorieta = notorieta;
            partenza = transform.position;
            Ultimo = this;
        }

        void Update()
        {
            if (config == null) return;
            var dt = Time.deltaTime;
            if (conficcato)
            {
                tempoFermo += dt;
                if (tempoFermo >= config.Coltello.DurataConficcato) Destroy(gameObject);
                return;
            }
            if (caduto)
            {
                Avanza(dt);
                tempoCaduto += dt;
                if (tempoCaduto >= config.Coltello.DurataCaduta) Destroy(gameObject);
                return;
            }
            Vola(dt);
        }

        void Vola(float dt)
        {
            var prima = transform.position;
            var dopo = VoloColtello.Avanza(prima, velocita, dt, config);
            velocita += Vector3.down * (config.Coltello.Gravita * dt);

            var muro = Physics.Linecast(prima, dopo, out var colpo, ostacoli, QueryTriggerInteraction.Ignore);
            var distanzaMuro = muro ? Vector3.Distance(prima, colpo.point) : float.PositiveInfinity;
            var restante = Mathf.Max(0f, config.Coltello.PortataMassima - percorso);
            var raggioCorpo = RiempiGuardie();
            var indice = BersaglioColtello.Scegli(prima, dopo, centri, config.Coltello.RaggioColpo,
                Mathf.Min(distanzaMuro, restante), raggioCorpo);
            if (indice >= 0)
            {
                Colpisci(guardie[indice], dopo);
                return;
            }
            var lanterna = LanternaColpita(prima, dopo, Mathf.Min(distanzaMuro, restante));
            if (lanterna != null)
            {
                lanterna.Spegni(TipoSpegnimento.Coltello, partenza);
                Bersaglio = lanterna.name;
                transform.position = dopo;
                Conficca();
                return;
            }
            if (muro)
            {
                transform.position = colpo.point;
                Conficca();
                return;
            }
            transform.position = dopo;
            if (velocita.sqrMagnitude > Mathf.Epsilon) transform.rotation = Quaternion.LookRotation(velocita);
            percorso += Vector3.Distance(prima, dopo);
            if (percorso > config.Coltello.PortataMassima) caduto = true;
        }

        void Avanza(float dt)
        {
            transform.position = VoloColtello.Avanza(transform.position, velocita, dt, config);
            velocita += Vector3.down * (config.Coltello.Gravita * dt);
        }

        void Conficca()
        {
            conficcato = true;
            if (velocita.sqrMagnitude > Mathf.Epsilon) transform.rotation = Quaternion.LookRotation(velocita);
        }

        /// <summary>Le guardie che si possono colpire, con il centro del busto; torna il raggio del corpo più largo.</summary>
        float RiempiGuardie()
        {
            centri.Clear();
            guardie.Clear();
            var raggio = 0f;
            var attive = Guardia.Attive;
            for (var i = 0; i < attive.Count; i++)
            {
                var guardia = attive[i];
                if (guardia.Abbattuta || guardia.Afferrata || guardia.Config == null) continue;
                centri.Add(guardia.transform.position + Vector3.up * (guardia.Config.Altezza * 0.5f));
                guardie.Add(guardia);
                raggio = Mathf.Max(raggio, guardia.Config.Raggio);
            }
            return raggio;
        }

        /// <summary>La lanterna di ronda più vicina toccata dal segmento, se ce n'è una accesa.</summary>
        LanternaRonda LanternaColpita(Vector3 prima, Vector3 dopo, float distanzaMassima)
        {
            centriLanterne.Clear();
            lanterne.Clear();
            foreach (var lanterna in LanternaRonda.Attive)
            {
                if (lanterna == null || !lanterna.Accesa) continue;
                centriLanterne.Add(lanterna.Posizione);
                lanterne.Add(lanterna);
            }
            var indice = BersaglioColtello.Scegli(prima, dopo, centriLanterne, RaggioLanterna, distanzaMassima);
            return indice >= 0 ? lanterne[indice] : null;
        }

        void Colpisci(Guardia guardia, Vector3 dove)
        {
            HaColpito = true;
            Bersaglio = guardia.name;
            var primaFerita = !guardia.GiaFerita;
            var esito = guardia.RiceviColpo(config.Coltello.Danno, false, false, partenza);
            if (esito == EsitoColpo.Abbattuta)
            {
                if (notorieta != null) notorieta.Segnala(Reato.Uccisione);
            }
            else if (esito == EsitoColpo.Ferita && primaFerita && notorieta != null)
                notorieta.Segnala(Reato.Aggressione);
            transform.position = dove;
            Conficca();
        }
    }
}
