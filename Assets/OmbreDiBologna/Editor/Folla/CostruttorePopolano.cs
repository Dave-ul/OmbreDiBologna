using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Popolano della folla: collider a capsula e NavMeshAgent, figura del 9.4 con spalle e anche come perni per l'andatura.
    /// Le folle ferme le fa <see cref="FollaFerma"/>.
    /// </summary>
    public static class CostruttorePopolano
    {
        /// <summary>Quanti semi diversi al massimo per le figure ricavate dall'aspetto.</summary>
        public const int SemiFigura = 8;

        /// <summary>Come appare un popolano: altezza, gonna e velo o calze e berretta, colori, fase del passo.</summary>
        public readonly struct Aspetto
        {
            public readonly float Altezza;
            public readonly bool Donna;
            public readonly int Veste;
            public readonly int Berretta;
            public readonly float Fase;

            public Aspetto(float altezza, bool donna, int veste, int berretta, float fase)
            {
                Altezza = altezza;
                Donna = donna;
                Veste = veste;
                Berretta = berretta;
                Fase = fase;
            }
        }

        public static Popolano Crea(string nome, Transform genitore, Vector3 piedi, float imbardata, in Aspetto aspetto, ConfigFolla config, int livello)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.SetPositionAndRotation(piedi, Quaternion.Euler(0f, imbardata, 0f));
            var collider = go.AddComponent<CapsuleCollider>();
            collider.radius = config.Raggio;
            collider.height = aspetto.Altezza;
            collider.center = Vector3.up * (aspetto.Altezza * 0.5f);
            var agente = go.AddComponent<NavMeshAgent>();
            Popolano.AdattaAgente(agente, config, aspetto.Altezza);
            // Spento nella scena: si accende nello Start, dopo la NavMeshSurface (vedi AgenteNavMesh).
            agente.enabled = false;
            var popolano = go.AddComponent<Popolano>();
            var perni = CreaFigura(go.transform, aspetto);
            popolano.Imposta(config, perni.Figura, perni.SpallaSinistra, perni.SpallaDestra, perni.AncaSinistra, perni.AncaDestra, aspetto.Fase);
            LivelliFisici.ImpostaRicorsivo(go, livello);
            return popolano;
        }

        /// <summary>La figura con i perni di spalle e anche, per chi la anima.</summary>
        public readonly struct Perni
        {
            public readonly Transform Figura, SpallaSinistra, SpallaDestra, AncaSinistra, AncaDestra;

            public Perni(Transform figura, Transform spallaSinistra, Transform spallaDestra, Transform ancaSinistra, Transform ancaDestra)
            {
                Figura = figura;
                SpallaSinistra = spallaSinistra;
                SpallaDestra = spallaDestra;
                AncaSinistra = ancaSinistra;
                AncaDestra = ancaDestra;
            }
        }

        /// <summary>Figura del 9.4 ricavata dall'aspetto: ruolo e seme vengono dai campi, in modo deterministico.</summary>
        public static Perni CreaFigura(Transform genitore, in Aspetto aspetto)
        {
            var ruolo = RuoloDaAspetto(aspetto, out var seme);
            return CreaFigura(genitore, ruolo, seme, aspetto.Altezza);
        }

        /// <summary>Figura del 9.4 di un ruolo preciso, con il seme dato e, se chi lo chiede, l'altezza voluta.</summary>
        public static Perni CreaFigura(Transform genitore, RuoloFigura ruolo, int seme, float altezza = 0f) =>
            FigureInScena.Metti(genitore, ruolo, seme, altezza);

        /// <summary>Ruolo e seme (sotto SemiFigura) ricavati in modo deterministico dai campi dell'aspetto.</summary>
        public static RuoloFigura RuoloDaAspetto(in Aspetto aspetto, out int seme)
        {
            unchecked
            {
                var stato = 2166136261u;
                uint Mischia(uint valore) => stato = (stato ^ valore) * 16777619u;
                Mischia((uint)Mathf.RoundToInt(aspetto.Altezza * 1000f));
                Mischia(aspetto.Donna ? 1u : 2u);
                Mischia((uint)aspetto.Veste);
                Mischia((uint)aspetto.Berretta);
                Mischia((uint)Mathf.RoundToInt(aspetto.Fase * 10000f));
                seme = (int)(stato % SemiFigura);
                var scelta = (stato / SemiFigura) % 8u;
                if (aspetto.Donna) return scelta == 0 ? RuoloFigura.Anziana : RuoloFigura.Popolana;
                return scelta switch
                {
                    0 => RuoloFigura.Anziano,
                    1 or 2 => RuoloFigura.MestiereMercato,
                    3 => RuoloFigura.MestiereCanali,
                    _ => RuoloFigura.Popolano,
                };
            }
        }
    }
}
