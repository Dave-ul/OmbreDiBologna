using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Banchi con la tenda lungo la via stretta del Mercato di Mezzo (oggi via Rizzoli, sotto i 7 m nel punto più largo):
    /// due prefab, uno con la tenda chiara e uno rossa, posati a file sfalsate contro le case. Il bordo della tenda è una
    /// sommità da cui salire, la tenda un piano inclinato solido.
    /// </summary>
    public static class MercatoDiMezzo
    {
        const float SpessoreTenda = 0.06f;
        const float AggettoTenda = 0.35f;
        const float CaloTenda = 0.4f;
        const float LatoPalo = 0.08f;

        public static int Posa(Transform gruppo, PiantaStorica pianta, IReadOnlyList<CostruttoreLuoghi.Posato> luoghi, PezziLuoghi pezzi,
            CostruttoreLuoghi costruttore, ArchivioMeshUnite archivio)
        {
            var c = pezzi.Config;
            var strade = pianta.Strade.Where(s => s.Nome == c.ViaMercato).ToList();
            if (strade.Count == 0) throw new InvalidOperationException($"Nella pianta non c'è {c.ViaMercato}, la via del Mercato di Mezzo.");
            var prefab = new[]
            {
                costruttore.Prefab("Banco del mercato", "Bologna_Banco_0", t => Banco(t, pezzi, pezzi.Mat.Tela, GeneratoreTexture.StemmaFabbri), pezzi, archivio),
                costruttore.Prefab("Banco del mercato con tenda rossa", "Bologna_Banco_1", t => Banco(t, pezzi, pezzi.Mat.TelaRossa, GeneratoreTexture.StemmaBottai), pezzi, archivio),
            };
            var posati = 0;
            foreach (var strada in strade)
            foreach (var banco in DisposizioneBanchi.Lungo(strada.Punti, strada.Larghezza, c.PassoBanchi, c.MargineBanchi, c.ProfonditaBanco))
            {
                if (luoghi.Any(l => l.Impronta.Contiene(banco.Posizione))) continue;
                CostruttoreLuoghi.Posa(prefab[posati % prefab.Length], gruppo, banco.Posizione, PezziOrientati.Imbardata(banco.VersoLaVia));
                posati++;
            }
            return posati;
        }

        /// <summary>Il banco con il retro contro la casa (Z verso la via): piano, due pali davanti e la tenda che cala verso la via.</summary>
        static void Banco(Transform radice, PezziLuoghi p, Material tela, int stemma)
        {
            var c = p.Config;
            var banco = PezziLuoghi.Gruppo(RicettePiazza.Edificio, radice);
            var d = c.ProfonditaBanco;
            p.Blocco("Piano", banco, Vector3.zero, new Vector3(c.LarghezzaBanco, c.AltezzaBanco, d), p.Mat.Legno);
            foreach (var x in new[] { -1f, 1f })
                p.Blocco("Palo", banco, new Vector3(x * (c.LarghezzaBanco - LatoPalo) * 0.5f, 0f, d * 0.5f), new Vector3(LatoPalo, c.AltezzaTenda, LatoPalo),
                    p.Mat.Legno, false);
            var profondita = d + AggettoTenda;
            var pendenza = Mathf.Atan2(CaloTenda, profondita) * Mathf.Rad2Deg;
            var falda = PezziLuoghi.Gruppo("Tenda", banco);
            falda.SetLocalPositionAndRotation(new Vector3(0f, c.AltezzaTenda + CaloTenda * 0.5f, -d * 0.5f + profondita * 0.5f), Quaternion.Euler(pendenza, 0f, 0f));
            p.Blocco("Telo", falda, Vector3.down * (SpessoreTenda * 0.5f), new Vector3(c.LarghezzaBanco, SpessoreTenda, profondita / Mathf.Cos(pendenza * Mathf.Deg2Rad)), tela);
            p.Presa("Bordo della tenda", banco, new Vector3(0f, 0f, -d * 0.5f + profondita), Vector3.forward, c.AltezzaTenda, c.LarghezzaBanco, true);
            var marchio = DettagliOpere.Stemma(stemma, p.Dettagli.LarghezzaStemmaMestiere, p.Dettagli.AltezzaStemmaMestiere, p.Dettagli,
                "Stemma di mestiere del banco");
            p.AggiungiDettagli(banco, new[] { GeometriaDettagli.SuFaccia(marchio, new Vector3(0f, c.AltezzaBanco + 0.35f, d * 0.5f), Vector3.forward) });
        }
    }
}
