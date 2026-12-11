using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Una voce della striscia della bussola: angolo relativo alla telecamera, posizione, distanza in pianta.</summary>
    public struct VoceBussola
    {
        /// <summary>Gradi tra la mira della telecamera e il punto, in [-180, 180): positivo a destra.</summary>
        public float Angolo;
        /// <summary>Posizione orizzontale sulla striscia: 0 a sinistra, 1 a destra. Dentro 0..1 solo se visibile.</summary>
        public float X;
        /// <summary>Distanza in pianta dal giocatore (m).</summary>
        public float Distanza;
        /// <summary>Dentro l'ampiezza della striscia e entro la distanza massima.</summary>
        public bool Visibile;
        /// <summary>Indice del punto nell'elenco dato a <see cref="CalcoloBussola.SullaStriscia"/>.</summary>
        public int Indice;
    }

    /// <summary>
    /// La bussola dell'HUD: dove cadono i punti d'interesse sulla striscia. Nord è +z ed est è +x, come sulla pianta;
    /// l'imbardata è quella della telecamera, in gradi.
    /// </summary>
    public static class CalcoloBussola
    {
        /// <summary>
        /// Angolo del punto rispetto alla mira, in gradi e in [-180, 180): 0 davanti, +90 a destra, -90 a sinistra.
        /// </summary>
        public static float AngoloRelativo(float imbardata, Vector2 giocatore, Vector2 punto)
        {
            var verso = punto - giocatore;
            var assoluto = Mathf.Atan2(verso.x, verso.y) * Mathf.Rad2Deg;
            return Normalizza(assoluto - imbardata);
        }

        /// <summary>Riporta i gradi in [-180, 180): 181 diventa -179, -181 diventa 179.</summary>
        public static float Normalizza(float angolo) => Mathf.Repeat(angolo + 180f, 360f) - 180f;

        /// <summary>
        /// Posizione 0..1 sulla striscia di un'imbardata assoluta (0 = nord, 90 = est), data quella della telecamera.
        /// Fuori dall'ampiezza il valore esce da 0..1.
        /// </summary>
        public static float PosizioneAssoluta(float imbardataPunto, float imbardataTelecamera, float ampiezza) =>
            0.5f + Normalizza(imbardataPunto - imbardataTelecamera) / ampiezza;

        /// <summary>La voce del punto: angolo, posizione sulla striscia, distanza e se va mostrata.</summary>
        public static VoceBussola Calcola(Vector2 giocatore, Vector2 punto, float imbardata, ConfigHud config)
        {
            var angolo = AngoloRelativo(imbardata, giocatore, punto);
            var distanza = (punto - giocatore).magnitude;
            return new VoceBussola
            {
                Angolo = angolo,
                X = 0.5f + angolo / config.AmpiezzaBussola,
                Distanza = distanza,
                Visibile = Mathf.Abs(angolo) <= config.AmpiezzaBussola * 0.5f && distanza <= config.DistanzaMassimaPunti,
            };
        }

        /// <summary>
        /// Il segno dell'obiettivo attivo: entra nella striscia solo se l'angolo è dentro l'ampiezza, senza il tetto di
        /// distanza dei punti d'interesse (un obiettivo lontano conta lo stesso).
        /// </summary>
        public static VoceBussola CalcolaObiettivo(Vector2 giocatore, Vector2 obiettivo, float imbardata, ConfigHud config)
        {
            var voce = Calcola(giocatore, obiettivo, imbardata, config);
            voce.Visibile = Mathf.Abs(voce.Angolo) <= config.AmpiezzaBussola * 0.5f;
            return voce;
        }

        /// <summary>
        /// Le voci da disegnare: i punti più vicini che stanno nella striscia, saltando quelli che si accavallerebbero con un
        /// segno della stessa fila (distanza in X sotto <see cref="ConfigHud.SeparazionePunti"/>). I segni sono su due file
        /// alternate, come i nomi dei punti nei libri: due segni vicini finiscono uno sopra l'altro.
        /// </summary>
        public static List<VoceBussola> SullaStriscia(IReadOnlyList<Vector2> punti, Vector2 giocatore, float imbardata,
            ConfigHud config)
        {
            var voci = new List<VoceBussola>();
            foreach (var indice in PiuVicini(punti, giocatore, config))
            {
                var voce = Calcola(giocatore, punti[indice], imbardata, config);
                if (!voce.Visibile) continue;
                var fila = voci.Count % 2;
                var occupato = false;
                for (var i = fila; i < voci.Count; i += 2)
                    if (Mathf.Abs(voci[i].X - voce.X) < config.SeparazionePunti) occupato = true;
                if (occupato) continue;
                voce.Indice = indice;
                voci.Add(voce);
            }
            return voci;
        }

        /// <summary>
        /// Gli indici dei punti più vicini in pianta, entro la distanza massima e fino al numero massimo della configurazione:
        /// a parità di distanza vince l'indice più basso, così l'ordine è sempre lo stesso.
        /// </summary>
        public static List<int> PiuVicini(IReadOnlyList<Vector2> punti, Vector2 giocatore, ConfigHud config)
        {
            var scelti = new List<int>();
            var massima = config.DistanzaMassimaPunti * config.DistanzaMassimaPunti;
            for (var i = 0; i < punti.Count; i++)
                if ((punti[i] - giocatore).sqrMagnitude <= massima) scelti.Add(i);
            scelti.Sort((a, b) =>
            {
                var confronto = (punti[a] - giocatore).sqrMagnitude.CompareTo((punti[b] - giocatore).sqrMagnitude);
                return confronto != 0 ? confronto : a.CompareTo(b);
            });
            if (scelti.Count > config.NumeroMassimoPunti)
                scelti.RemoveRange(config.NumeroMassimoPunti, scelti.Count - config.NumeroMassimoPunti);
            return scelti;
        }
    }
}
