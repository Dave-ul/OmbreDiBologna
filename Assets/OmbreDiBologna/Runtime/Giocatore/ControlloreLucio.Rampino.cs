using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il rampino di Lucio: cerca un bordo davanti alla telecamera con <see cref="MiraRampino"/>, lo aggancia con
    /// <see cref="MacchinaArrampicata.AggrappatiA"/> (dal suolo o in aria, non da appeso, in acqua o in combattimento) e mostra
    /// la corda dalle mani alla presa finché la salita non è finita.
    /// </summary>
    public sealed partial class ControlloreLucio
    {
        const float LarghezzaCorda = 0.03f;
        const float DirezioneMinima = 1e-8f;

        [SerializeField] ConfigAttrezzi configRampino;
        [Tooltip("Livelli che fermano il rampino: tutto tranne Lucio, le guardie e i popolani.")]
        [SerializeField] LayerMask ostacoliRampino = Physics.DefaultRaycastLayers;
        [SerializeField] Material materialeCorda;

        readonly List<PresaAppiglio> candidatiRampino = new();
        LineRenderer corda;
        Vector3[] puntiCorda;
        Vector3 puntoPresaCorda;
        float tempoCorda;
        bool cordaTesa;

        /// <summary>Vero mentre la corda del rampino è tesa.</summary>
        public bool CordaTesa => cordaTesa;
        /// <summary>Avanzo della salita con il rampino da 0 a 1; zero a corda non tesa.</summary>
        public float ProgressoCorda => cordaTesa && arrampicata != null ? arrampicata.Progresso : 0f;

        public void ImpostaRampino(ConfigAttrezzi config, LayerMask ostacoli, Material materiale)
        {
            configRampino = config;
            ostacoliRampino = ostacoli;
            materialeCorda = materiale;
        }

        /// <summary>
        /// Mira e aggancia un bordo; vero solo se la presa è stata trovata e la macchina è partita. Da appeso, in acqua o in
        /// combattimento non fa niente.
        /// </summary>
        public bool LanciaRampino(Vector3 direzioneMira)
        {
            if (configRampino == null) return false;
            if (arrampicata.Appeso || parkour.Attiva || nuoto.Attivo || InAttaccoFurtivo || combatte) return false;
            var mani = transform.position + Vector3.up * configArrampicata.AltezzaMani;
            candidatiRampino.Clear();
            Appiglio.Vicini(mani, configRampino.Corda.Portata, candidatiRampino);
            AggiungiBordoSenzaAppiglio(mani, direzioneMira);
            if (!MiraRampino.Scegli(mani, direzioneMira, candidatiRampino, configRampino, LineaLibera, out var presa,
                    out var scostamento)) return false;

            // La macchina parte dalla posizione dei piedi che ha in questo fotogramma.
            arrampicata.Aggiorna(new IngressoArrampicata { Piedi = transform.position, Avanti = transform.forward }, 0f);
            if (!arrampicata.AggrappatiA(presa, configRampino.Corda.VelocitaSalita)) return false;
            ApplicaAltezza(config.AltezzaInPiedi);
            corpo.enabled = false;
            caduta.Interrompi();
            MostraCorda(presa.Punto(scostamento));
            return true;
        }

        /// <summary>Un muro davanti senza <see cref="Appiglio"/> vale lo stesso, se ha un piano sopra.</summary>
        void AggiungiBordoSenzaAppiglio(Vector3 mani, Vector3 direzioneMira)
        {
            var orizzontale = Orizzontale(direzioneMira);
            if (orizzontale.sqrMagnitude < DirezioneMinima) return;
            orizzontale.Normalize();
            if (sensori.Bordo(mani, orizzontale, out var bordo)) candidatiRampino.Add(bordo);
        }

        bool LineaLibera(Vector3 da, Vector3 a) =>
            !Physics.Linecast(da, a, ostacoliRampino, QueryTriggerInteraction.Ignore);

        void MostraCorda(Vector3 punto)
        {
            puntoPresaCorda = punto;
            if (corda == null) PreparaCorda();
            corda.enabled = true;
            cordaTesa = true;
            tempoCorda = 0f;
            AggiornaCorda();
        }

        void PreparaCorda()
        {
            var go = new GameObject("Corda del rampino");
            go.transform.SetParent(transform, false);
            corda = go.AddComponent<LineRenderer>();
            puntiCorda = new Vector3[Mathf.Max(2, EffettiScena.ConfigCorrente.PuntiCorda)];
            corda.positionCount = puntiCorda.Length;
            corda.useWorldSpace = true;
            corda.widthMultiplier = LarghezzaCorda;
            corda.numCapVertices = 2;
            corda.shadowCastingMode = ShadowCastingMode.Off;
            corda.receiveShadows = false;
            if (materialeCorda != null) corda.sharedMaterial = materialeCorda;
            corda.enabled = false;
        }

        /// <summary>La corda si vede solo durante la salita del rampino: all'arrivo sulla presa sparisce.</summary>
        void AggiornaRampino()
        {
            if (corda == null || !cordaTesa) return;
            if (!arrampicata.Appeso || arrampicata.Stato != StatoArrampicata.InSalita)
            {
                corda.enabled = false;
                cordaTesa = false;
                return;
            }
            tempoCorda += Time.deltaTime;
            AggiornaCorda();
        }

        void AggiornaCorda()
        {
            var cfg = EffettiScena.ConfigCorrente;
            var punti = Mathf.Max(2, cfg.PuntiCorda);
            if (puntiCorda == null || puntiCorda.Length != punti)
            {
                puntiCorda = new Vector3[punti];
                corda.positionCount = punti;
            }
            var mani = transform.position + Vector3.up * configArrampicata.AltezzaMani;
            var portata = configRampino != null ? configRampino.Corda.Portata : 0f;
            var tensione = CordaOscillante.Tensione(Vector3.Distance(mani, puntoPresaCorda), portata);
            CordaOscillante.Riempi(puntiCorda, mani, puntoPresaCorda, tempoCorda, tensione, cfg.PanciaCorda,
                cfg.AmpiezzaOndaCorda, cfg.FrequenzaOndaCorda, cfg.SmorzamentoCorda);
            corda.SetPositions(puntiCorda);
        }
    }
}
