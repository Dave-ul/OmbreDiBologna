using System.Collections.Generic;
using UnityEngine;
using static OmbreDiBologna.Editor.PezziOrientati;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Costruisce in scena i dettagli dei canali del passo D: ponticelli di legno con collider e parapetto basso,
    /// gradini di pietra sull'acqua e lavatoi con piano inclinato sotto una tettoia di legno e coppi. Non toccano
    /// le sponde né gli appigli, così la sponda resta aggrappabile e si esce dall'acqua come prima.
    /// </summary>
    public static class DettagliCanali
    {
        const float SpessoreAsse = 0.12f;
        const float SpessoreParapetto = 0.08f;
        const float SpessoreGradino = 0.35f;

        /// <summary>
        /// Costruisce i dettagli nel gruppo da unire e, in <paramref name="segnalibri"/> (fuori dall'unione, se no
        /// il nome si perde), un oggetto vuoto per dettaglio col nome che cerca <see cref="FotografieBologna"/>.
        /// </summary>
        public static int Costruisci(Transform gruppo, IReadOnlyList<DettaglioCanale> dettagli, ConfigCanali config,
            CostruttoreCanali.Materiali materiali, Transform segnalibri = null)
        {
            var conta = new Dictionary<TipoDettaglioCanale, int>();
            foreach (var dettaglio in dettagli)
            {
                switch (dettaglio.Tipo)
                {
                    case TipoDettaglioCanale.Ponticello:
                        Ponticello(gruppo, dettaglio, config, materiali);
                        break;
                    case TipoDettaglioCanale.Gradini:
                        Gradini(gruppo, dettaglio, config, materiali);
                        break;
                    default:
                        Lavatoio(gruppo, dettaglio, config, materiali);
                        break;
                }
                if (segnalibri == null) continue;
                conta.TryGetValue(dettaglio.Tipo, out var indice);
                conta[dettaglio.Tipo] = indice + 1;
                var segno = new GameObject($"{dettaglio.Tipo} {indice}");
                segno.transform.SetParent(segnalibri, false);
                segno.transform.position = In3D(dettaglio.Centro, 0.8f);
            }
            return dettagli.Count;
        }

        static void Ponticello(Transform gruppo, DettaglioCanale d, ConfigCanali config, CostruttoreCanali.Materiali m)
        {
            var traverso = Facciate.Sinistra(d.Lungo);
            var lunghezza = d.Larghezza + 2f * config.SpessoreSponda + 2f * config.SbalzoPonticello;
            var da = config.AltezzaCordolo - 0.08f;
            var a = config.AltezzaCordolo + 0.03f;
            Scatola("Ponticello", gruppo, d.Centro, traverso, lunghezza, config.LarghezzaPonticello, da, a, m.Legno, true);
            var meta = config.LarghezzaPonticello * 0.5f - SpessoreParapetto * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
            {
                var centro = d.Centro + d.Lungo * (meta * lato);
                Scatola("Parapetto", gruppo, centro, traverso, lunghezza, SpessoreParapetto, a, a + config.AltezzaParapetto, m.Legno, false);
            }
        }

        static void Gradini(Transform gruppo, DettaglioCanale d, ConfigCanali config, CostruttoreCanali.Materiali m)
        {
            var traverso = Facciate.Sinistra(d.Lungo);
            var bordo = d.Larghezza * 0.5f - config.LarghezzaGradini * 0.5f;
            for (var i = 0; i < config.Gradini; i++)
            {
                var centro = d.Centro + traverso * bordo;
                var cima = config.AltezzaCordolo - (i + 1) * config.PassoGradini;
                Scatola($"Gradino {i}", gruppo, centro, d.Lungo, config.LarghezzaGradini, SpessoreGradino,
                    config.Fondo + 0.2f, cima, m.Pietra, true);
            }
        }

        static void Lavatoio(Transform gruppo, DettaglioCanale d, ConfigCanali config, CostruttoreCanali.Materiali m)
        {
            var traverso = Facciate.Sinistra(d.Lungo);
            var centro = d.Centro + traverso * (d.Larghezza * 0.5f + config.SpessoreSponda + config.LarghezzaLavatoio * 0.5f + 0.4f);
            // Il piano inclinato di pietra guarda l'acqua: pende verso il canale.
            var piano = Scatola("Piano del lavatoio", gruppo, centro, d.Lungo, config.LarghezzaLavatoio, 0.8f,
                0.15f, 0.35f, m.Pietra, true);
            piano.SetPositionAndRotation(piano.position, Lungo(d.Lungo) * Quaternion.Euler(-config.InclinazioneLavatoio, 0f, 0f));
            // Quattro pali di legno e il tetto di coppi a due falde sopra il piano.
            var metaLungo = config.LarghezzaLavatoio * 0.5f + 0.15f;
            var metaLargo = 0.65f;
            foreach (var lungo in new[] { -1f, 1f })
            foreach (var largo in new[] { -1f, 1f })
            {
                var palo = centro + d.Lungo * (metaLungo * lungo) + traverso * (metaLargo * largo);
                Scatola("Palo del lavatoio", gruppo, palo, d.Lungo, 0.12f, 0.12f, 0.15f, config.AltezzaLavatoio, m.Legno, false);
            }
            foreach (var largoTetto in new[] { -1f, 1f })
            {
                var colmo = centro + traverso * (metaLargo * largoTetto * 0.35f);
                var falda = Scatola("Tetto del lavatoio", gruppo, colmo, d.Lungo, config.LarghezzaLavatoio + 0.5f, 0.85f,
                    config.AltezzaLavatoio, config.AltezzaLavatoio + 0.1f, m.Coppi, false);
                var segno = largoTetto > 0 ? 1f : -1f;
                falda.SetPositionAndRotation(falda.position, Lungo(d.Lungo) * Quaternion.Euler(segno * 22f, 0f, 0f));
            }
        }
    }
}
