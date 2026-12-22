using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// La posa di riposo costruita (prompt 9.4, giro A3, punto 3): gambe dritte sotto le anche con le caviglie a circa
    /// 11 cm dall'asse, piante a terra leggermente aperte, braccia lungo i fianchi con i gomiti piegati di 12 gradi,
    /// testa dritta. Non è più il primo fotogramma di Idle_Loop, che ha le gambe divaricate da combattimento.
    /// </summary>
    public static class FiguraPosa
    {
        /// <summary>Distanza dell'anca dall'asse, misurata sullo scheletro.</summary>
        public static float DistanzaAnche(Dictionary<string, Transform> ossa) =>
            ossa.TryGetValue("thigh_l", out var anca) ? Mathf.Abs(anca.position.x) : 0.11f;

        public static void Metti(Dictionary<string, Transform> ossa)
        {
            // Gambe: coscia e polpaccio dritti verso il basso, caviglia sotto l'anca.
            foreach (var lato in new[] { "_l", "_r" })
            {
                Dirigi(ossa, "thigh" + lato, Vector3.down);
                Dirigi(ossa, "calf" + lato, Vector3.down);
            }
            // Piedi: pianta a terra, punte aperte verso l'esterno.
            var apertura = ossa.TryGetValue("thigh_l", out var sinistra) && sinistra.position.x >= 0f ? 1f : -1f;
            foreach (var lato in new[] { "_l", "_r" })
            {
                var segno = lato == "_l" ? apertura : -apertura;
                var direzione = Quaternion.AngleAxis(segno * 8f, Vector3.up) * Vector3.forward;
                Dirigi(ossa, "foot" + lato, direzione);
                Dirigi(ossa, "ball" + lato, direzione);
            }
            // Braccia: lungo i fianchi, gomiti piegati di 12 gradi in avanti, mani che seguono l'avambraccio.
            foreach (var lato in new[] { "_l", "_r" })
            {
                var segno = lato == "_l" ? apertura : -apertura;
                var spalla = (Vector3.down + Vector3.right * segno * 0.06f).normalized;
                Dirigi(ossa, "upperarm" + lato, spalla);
                var avambraccio = Quaternion.AngleAxis(-12f, Vector3.right) * Vector3.down;
                Dirigi(ossa, "lowerarm" + lato, avambraccio);
                Dirigi(ossa, "hand" + lato, avambraccio);
            }
            // Testa e collo dritti.
            Dirigi(ossa, "neck_01", Vector3.up);
            Dirigi(ossa, "Head", Vector3.up);
        }

        /// <summary>Le pose delle figure ferme partono da quella di riposo e muovono solo le braccia: le clip in piedi hanno le gambe da combattimento.</summary>
        public static void MettiInPosa(Transform figura, PosaFigura posa)
        {
            var ossa = new Dictionary<string, Transform>();
            foreach (var t in figura.GetComponentsInChildren<Transform>(true)) ossa.TryAdd(t.name, t);
            var sinistra = ossa["thigh_l"].position.x >= 0f ? 1f : -1f;
            if (posa == PosaFigura.InSella) InSella(ossa, sinistra);
            foreach (var lato in new[] { "_l", "_r" })
            {
                var fuori = Vector3.right * (lato == "_l" ? sinistra : -sinistra);
                switch (posa)
                {
                    case PosaFigura.Parla when lato == "_r":
                        Braccio(ossa, lato, Vector3.down + Vector3.forward * 0.3f + fuori * 0.2f, Vector3.forward + Vector3.up * 0.5f + fuori * 0.2f);
                        break;
                    case PosaFigura.BracciaConserte:
                        Braccio(ossa, lato, Vector3.down + Vector3.forward * 0.45f + fuori * 0.1f, -fuori + Vector3.forward * 0.45f + Vector3.up * (lato == "_l" ? 0.22f : 0.05f));
                        break;
                    case PosaFigura.BracciaAlzate:
                        Braccio(ossa, lato, Vector3.up * 0.8f + fuori * 0.6f + Vector3.forward * 0.3f, Vector3.up + Vector3.forward * 0.2f);
                        break;
                }
            }
        }

        static void Braccio(Dictionary<string, Transform> ossa, string lato, Vector3 sopra, Vector3 sotto)
        {
            Dirigi(ossa, "upperarm" + lato, sopra);
            Dirigi(ossa, "lowerarm" + lato, sotto);
            Dirigi(ossa, "hand" + lato, sotto);
        }

        /// <summary>A cavalcioni, con una mano alle redini e la destra alzata a benedire; il bacino finisce nell'origine.</summary>
        static void InSella(Dictionary<string, Transform> ossa, float sinistra)
        {
            foreach (var lato in new[] { "_l", "_r" })
            {
                var fuori = Vector3.right * (lato == "_l" ? sinistra : -sinistra);
                Dirigi(ossa, "thigh" + lato, fuori * 0.75f + Vector3.forward * 0.5f + Vector3.down * 0.6f);
                Dirigi(ossa, "calf" + lato, Vector3.down + fuori * 0.05f + Vector3.back * 0.1f);
                Dirigi(ossa, "foot" + lato, Vector3.forward + fuori * 0.2f + Vector3.down * 0.2f);
            }
            var destra = Vector3.right * -sinistra;
            Dirigi(ossa, "upperarm_l", Vector3.down + Vector3.forward * 0.35f - destra * 0.15f);
            Dirigi(ossa, "lowerarm_l", Vector3.forward + destra * 0.35f);
            Dirigi(ossa, "upperarm_r", Vector3.down + Vector3.forward * 0.5f + destra * 0.35f);
            Dirigi(ossa, "lowerarm_r", Vector3.up + Vector3.forward * 0.5f + destra * 0.1f);
            Dirigi(ossa, "hand_r", Vector3.up + Vector3.forward * 0.2f);
            ossa["Corpo"].position -= ossa["pelvis"].position;
        }

        /// <summary>
        /// Gira un osso in modo che la direzione verso il suo primo figlio sia quella voluta (nello spazio del mondo).
        /// Va chiamato dal padre al figlio: la rotazione del padre sposta il figlio.
        /// </summary>
        static void Dirigi(Dictionary<string, Transform> ossa, string nome, Vector3 direzioneVoluta)
        {
            if (!ossa.TryGetValue(nome, out var osso)) return;
            var figlio = PrimoFiglio(osso);
            if (figlio == null) return;
            var attuale = figlio.position - osso.position;
            if (attuale.sqrMagnitude < 1e-8f || direzioneVoluta.sqrMagnitude < 1e-8f) return;
            var rotazione = Quaternion.FromToRotation(attuale.normalized, direzioneVoluta.normalized);
            osso.rotation = rotazione * osso.rotation;
        }

        static Transform PrimoFiglio(Transform osso) => osso.childCount > 0 ? osso.GetChild(0) : null;
    }
}
