using System.Collections.Generic;
using UnityEngine;
using static OmbreDiBologna.Editor.PezziLuoghi;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le Due Torri (Asinelli scalabile fino in cima con la rocchetta del 1488 e la cupoletta rifatta dopo il 1505, Garisenda
    /// mozza e pendente), le chiese a navata unica con il tetto a capanna, il Santo Sepolcro a pianta ottagonale e San Giacomo
    /// Maggiore con il portico dei Bentivoglio su Strada San Donato.
    /// </summary>
    public static class RicetteTorriEChiese
    {
        const int LatiSepolcro = 8;
        const float PendenzaPiramide = 30f;
        const float RientroFacciata = 0.05f;
        const float LarghezzaPortale = 3f;
        const float AltezzaPortale = 5.5f;

        /// <summary>La rocchetta gira davanti e sui fianchi: dietro c'è la Garisenda (il fronte del luogo le volta le spalle).</summary>
        public static void Asinelli(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var edificio = Gruppo(RicettePiazza.Edificio, luogo);
            var lato = im.Larghezza;
            p.Torre("Fusto", edificio, Vector3.zero, lato, im.Profondita, d.Altezza, p.Mat.Mattone);
            p.AggiungiDettagli(edificio, DettagliOpere.Torre(Mathf.Min(im.Larghezza, im.Profondita), d.Altezza, false, false, p.Dettagli,
                "Asinelli"));
            var cima = Vector3.up * d.Altezza;
            p.Blocco("Cupoletta", edificio, cima, new Vector3(c.LatoCupoletta, c.AltezzaCupoletta, c.LatoCupoletta), p.Mat.Mattone);
            var quadrato = Quadrato(c.LatoCupoletta * 0.5f);
            p.Forma("Cupola", edificio, MeshCorpo.Padiglione(quadrato, 0f, PendenzaPiramide), p.Mat.Coppi, cima + Vector3.up * c.AltezzaCupoletta,
                Quaternion.identity, false);
            var r = c.ProfonditaRocchetta;
            var largo = lato + r * 2f;
            p.Corpo("Rocchetta davanti", edificio, Vector3.forward * (im.Profondita * 0.5f + r * 0.5f), largo, r, c.AltezzaRocchetta, p.Mat.Mattone, false);
            foreach (var x in new[] { -1f, 1f })
                p.Corpo(x < 0f ? "Rocchetta a sinistra" : "Rocchetta a destra", edificio, Vector3.right * (x * (lato + r) * 0.5f), r, im.Profondita,
                    c.AltezzaRocchetta, p.Mat.Mattone, false);
        }

        /// <summary>Fusto inclinato verso est-sud-est attorno al piede, senza appigli: la Garisenda non si scala.</summary>
        public static void Garisenda(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var edificio = Gruppo(RicettePiazza.Edificio, luogo);
            var verso = ImprontaLuogo.Direzione(c.AzimutPendenzaGarisenda - d.Fronte);
            var asse = Vector3.Cross(Vector3.up, new Vector3(verso.x, 0f, verso.y));
            var fusto = Gruppo("Fusto pendente", edificio);
            fusto.localRotation = Quaternion.AngleAxis(TorrePendente.Inclinazione(c.StrapiomboGarisenda, d.Altezza), asse);
            p.Blocco("Fusto", fusto, Vector3.zero, new Vector3(im.Larghezza, d.Altezza, im.Profondita), p.Mat.Mattone);
            p.AggiungiDettagli(fusto, DettagliOpere.Torre(Mathf.Min(im.Larghezza, im.Profondita), d.Altezza, false, false, p.Dettagli,
                "Garisenda"));
        }

        /// <summary>Navata con il tetto a capanna, facciata scalabile con il portale, gronde sui fianchi e i dettagli delle chiese.</summary>
        public static void Chiesa(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var edificio = Gruppo(RicettePiazza.Edificio, luogo);
            Navata(edificio, Vector3.zero, im.Larghezza, im.Profondita, d.Altezza, p);
            p.AggiungiDettagli(edificio, DettagliOpere.Chiesa(im.Larghezza, im.Profondita, d.Altezza, false, 0f, 0f, 0f, 0f, p.Dettagli));
        }

        static void Navata(Transform edificio, Vector3 piede, float larghezza, float profondita, float altezza, PezziLuoghi p)
        {
            var corpo = p.Corpo("Navata", edificio, piede, larghezza, profondita, altezza, p.Mat.Mattone, false);
            p.Facciata(corpo, new Vector3(0f, 0f, profondita * 0.5f), Vector3.forward, larghezza, 0f, altezza);
            p.Capanna("Tetto", edificio, piede + Vector3.up * altezza, profondita, larghezza, p.Mat.Coppi);
            p.AggiungiDettagli(edificio, new[]
            {
                Pannello("Portale", AtlanteEdifici.Portone, LarghezzaPortale, AltezzaPortale,
                    piede.z + profondita * 0.5f + RientroFacciata + 0.1f),
            });
        }

        /// <summary>Ottagono inscritto nella base, pareti con le gronde su ogni lato e il tetto a padiglione.</summary>
        public static void Sepolcro(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var edificio = Gruppo(RicettePiazza.Edificio, luogo);
            var raggio = Mathf.Min(im.Larghezza, im.Profondita) * 0.5f;
            var contorno = new List<Vector2>();
            for (var i = 0; i < LatiSepolcro; i++)
            {
                var a = (i + 0.5f) * Mathf.PI * 2f / LatiSepolcro;
                contorno.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * raggio);
            }
            p.Forma("Pareti", edificio, MeshCorpo.Pareti(contorno, d.Altezza), p.Mat.Mattone, Vector3.zero, Quaternion.identity, true);
            p.Forma("Tetto", edificio, MeshCorpo.Padiglione(contorno, d.Altezza, p.Citta.PendenzaFalde), p.Mat.Coppi, Vector3.zero, Quaternion.identity, true);
            for (var i = 0; i < contorno.Count; i++)
            {
                var a = contorno[i];
                var b = contorno[(i + 1) % contorno.Count];
                var medio = (a + b) * 0.5f;
                var fuori = medio.normalized;
                p.Presa($"Gronda {i}", edificio, new Vector3(medio.x, 0f, medio.y), new Vector3(fuori.x, 0f, fuori.y), d.Altezza, Vector2.Distance(a, b), true);
                if (i == 0)
                {
                    var portale = PezziLuoghi.Pannello("Portale", AtlanteEdifici.Portone, LarghezzaPortale, AltezzaPortale, RientroFacciata + 0.06f);
                    p.AggiungiDettagli(edificio, new[] { GeometriaDettagli.SuFaccia(portale, new Vector3(medio.x, 0f, medio.y), new Vector3(fuori.x, 0f, fuori.y)) });
                }
                else
                {
                    var monofora = PezziComuni.Monofora(0f, d.Altezza * 0.45f, p.Dettagli.LarghezzaMonoforaTorre, p.Dettagli.AltezzaMonoforaTorre, p.Dettagli, false, $"Sepolcro monofora {i}");
                    foreach (var pezzo in monofora)
                        p.AggiungiDettagli(edificio, new[] { GeometriaDettagli.SuFaccia(pezzo, new Vector3(medio.x, 0f, medio.y), new Vector3(fuori.x, 0f, fuori.y)) });
                }
            }
        }

        /// <summary>
        /// La chiesa con il portico lungo il fianco sinistro (quello su Strada San Donato), dentro la base: colonne ogni passo,
        /// la copertura del portico come terrazza da cui si sale alla gronda.
        /// </summary>
        public static void SanGiacomo(Transform luogo, ImprontaLuogo im, LuogoDati d, PezziLuoghi p)
        {
            var c = p.Config;
            var edificio = Gruppo(RicettePiazza.Edificio, luogo);
            var portico = Mathf.Min(c.ProfonditaPortico, im.Larghezza * 0.3f);
            var chiesa = im.Larghezza - portico;
            Navata(edificio, Vector3.right * (portico * 0.5f), chiesa, im.Profondita, d.Altezza, p);
            var filo = -im.Larghezza * 0.5f;
            var copertura = p.Corpo("Copertura del portico", edificio, new Vector3(filo + portico * 0.5f, c.AltezzaPortico, 0f), portico, im.Profondita,
                c.LatoPilastro, p.Mat.Coppi, false);
            copertura.name = "Portico dei Bentivoglio";
            var colonne = Mathf.Max(1, Mathf.RoundToInt(im.Profondita / c.PassoArchi));
            var passo = im.Profondita / colonne;
            for (var i = 0; i <= colonne; i++)
            {
                var z = Mathf.Clamp(-im.Profondita * 0.5f + i * passo, -im.Profondita * 0.5f + c.LatoPilastro, im.Profondita * 0.5f - c.LatoPilastro);
                p.Blocco($"Colonna {i}", edificio, new Vector3(filo + c.LatoPilastro * 0.5f, 0f, z), new Vector3(c.LatoPilastro * 0.6f, c.AltezzaPortico,
                    c.LatoPilastro * 0.6f), p.Mat.Pietra);
            }
            p.AggiungiDettagli(edificio, DettagliOpere.Chiesa(im.Larghezza, im.Profondita, d.Altezza, true, portico, c.AltezzaPortico,
                c.PassoArchi, c.LatoPilastro, p.Dettagli));
        }

        static List<Vector2> Quadrato(float mezzo) => new()
        {
            new Vector2(-mezzo, -mezzo), new Vector2(mezzo, -mezzo), new Vector2(mezzo, mezzo), new Vector2(-mezzo, mezzo),
        };
    }
}
