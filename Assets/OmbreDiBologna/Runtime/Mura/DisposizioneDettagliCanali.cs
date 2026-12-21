using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum TipoDettaglioCanale
    {
        Ponticello,
        Gradini,
        Lavatoio,
    }

    /// <summary>Un dettaglio posato su un tratto di canale scoperto: punto sull'asse, verso del canale e larghezza dell'acqua.</summary>
    public sealed class DettaglioCanale
    {
        public TipoDettaglioCanale Tipo;
        public string Canale = string.Empty;
        public Vector2 Centro;
        /// <summary>Direzione dell'asse del canale nel verso A -> B del tratto.</summary>
        public Vector2 Lungo;
        public float Larghezza;
    }

    /// <summary>
    /// Dove stanno gradini, lavatoi e ponticelli sui canali aperti: pochi in tutto, lontani da volti, mulini, tintorie,
    /// capi del canale, tuffi e fra loro, solo sui tratti dritti dentro le mura. Logica pura, da seme fisso.
    /// </summary>
    public static class DisposizioneDettagliCanali
    {
        public static List<DettaglioCanale> Disponi(ReteCanali rete, Opifici opifici, ConfigCanali config,
            IReadOnlyList<Vector2> esclusi = null)
        {
            var dettagli = new List<DettaglioCanale>();
            if (rete == null || config == null || config.MassimoDettagliCanali <= 0) return dettagli;
            var dentro = rete.Pezzi.Where(p => !p.Fuori).Select(p => p.Nome).ToHashSet();
            var puntiEsclusi = PuntiEsclusi(rete, opifici, esclusi);
            for (var i = 0; i < rete.Tratti.Count && dettagli.Count < config.MassimoDettagliCanali; i++)
            {
                var tratto = rete.Tratti[i];
                if (!dentro.Contains(tratto.Nome)) continue;
                var lungo = (tratto.B - tratto.A);
                var lunghezza = lungo.magnitude;
                if (lunghezza < config.PassoMinimoDettagli * 0.5f) continue;
                lungo /= lunghezza;
                var passo = Mathf.Max(config.PassoMinimoDettagli, 20f);
                // Si parte sfalsati secondo l'indice del tratto, così i dettagli non cadono tutti alla stessa distanza dai capi.
                var inizio = Mathf.Min(lunghezza * 0.5f, config.DistanzaDettagliLibera + ((i * 13) % 17) + 3f);
                for (var s = inizio; s <= lunghezza - config.DistanzaDettagliLibera; s += passo * 0.5f)
                {
                    if (dettagli.Count >= config.MassimoDettagliCanali) break;
                    var centro = tratto.A + lungo * s;
                    if (Vicino(centro, puntiEsclusi, config.DistanzaDettagliLibera)) continue;
                    if (Vicino(centro, dettagli.Select(d => d.Centro), config.PassoMinimoDettagli)) continue;
                    var tipo = (TipoDettaglioCanale)(dettagli.Count % 3);
                    dettagli.Add(new DettaglioCanale
                    {
                        Tipo = tipo, Canale = tratto.Nome, Centro = centro, Lungo = lungo, Larghezza = tratto.Larghezza,
                    });
                    s += passo * 0.5f;
                }
            }
            return dettagli;
        }

        static List<Vector2> PuntiEsclusi(ReteCanali rete, Opifici opifici, IReadOnlyList<Vector2> esclusi)
        {
            var punti = new List<Vector2>();
            foreach (var volta in rete.Volte) punti.Add(volta.Centro);
            foreach (var capo in rete.Capi) punti.Add(capo.Punto);
            foreach (var varco in rete.Varchi) punti.Add(varco.Punto);
            if (opifici != null)
            {
                foreach (var mulino in opifici.Mulini) punti.Add(mulino.Centro);
                foreach (var tintoria in opifici.Tintorie) punti.Add(tintoria.Centro);
            }
            if (esclusi != null) punti.AddRange(esclusi);
            return punti;
        }

        static bool Vicino(Vector2 punto, IEnumerable<Vector2> altri, float distanza)
        {
            foreach (var altro in altri)
                if ((altro - punto).sqrMagnitude < distanza * distanza) return true;
            return false;
        }
    }
}
