using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I dettagli del suolo di Bologna 1506 del passo D: il componente della neve sui tetti e la terra battuta
    /// sotto i portici di legno e in una fascia dentro le mura. Stanno in una classe a parte per non far crescere
    /// <see cref="CostruttoreBologna"/>.
    /// </summary>
    public static class DettagliBologna
    {
        public const string NomeNeve = "Neve";
        const string FileNeve = "Assets/OmbreDiBologna/Dati/neve-1506.tsv";
        public const string NomeTerra = "Terra battuta";
        /// <summary>La fascia di terra battuta lungo il lato interno delle mura, in metri; il bordo varia fino a questo scarto.</summary>
        public const float FasciaMura = 8f;
        public const float ScartoBordoMura = 1.6f;
        /// <summary>Quota della lastra di terra battuta: appena sopra il suolo, sotto piazze e orti.</summary>
        public const float QuotaTerra = 0.015f;
        /// <summary>Rientro del rettangolo del portico dal filo della facciata, per non coprire il muro.</summary>
        const float RientroPortico = 0.02f;

        /// <summary>Aggiunge alla scena comune il componente che scambia i coppi con la neve secondo la data.</summary>
        public static NeveCitta AggiungiNeve(Transform radice, MaterialiCitta materiali, Material orto = null)
        {
            var go = new GameObject(NomeNeve);
            go.transform.SetParent(radice, false);
            var neve = go.AddComponent<NeveCitta>();
            neve.Imposta(materiali.Coppi, materiali.CoppiNeve, orto, materiali.OrtoNeve);
            neve.ImpostaPeriodi(File.ReadAllText(FileNeve));
            return neve;
        }

        /// <summary>
        /// Lastra di terra battuta (senza collider) con il bordo irregolare: sotto i portici di legno e nella fascia
        /// dentro le mura. Ritagliata sulle celle di scavo come orti e piazze, così non copre canali e vasche.
        /// </summary>
        public static int CreaTerra(Transform radice, CittaStorica disposta, AnelloMura anello, ConfigCitta citta,
            MaterialiCitta materiali, ArchivioMeshUnite archivio, ConfigMateriali stile, RasterSuolo scavo, ConfigDettagli dettagli)
        {
            var poligoni = new List<List<Vector2>>();
            AggiungiPorticiLegno(poligoni, disposta, citta, dettagli);
            AggiungiFasciaMura(poligoni, anello);
            if (poligoni.Count == 0) return 0;
            var materiale = MaterialiStile.Superficie("Citta_Terra", stile, TipoSuperficie.TerraBattuta, CostruttoreBologna.Fonte, Color.white);
            var maschera = SuoloBologna.Maschera(scavo, poligoni, RasterSuolo.Citta);
            var unione = new UnioneMesh();
            var metri = stile != null ? stile.MetriDi(SceltaUv.Superficie(materiale.name)) : 6f;
            var rettangoli = 0;
            foreach (var r in maschera.Rettangoli(RasterSuolo.Citta))
            {
                var vertici = new[]
                {
                    new Vector3(r.Minimo.x, QuotaTerra, r.Minimo.y), new Vector3(r.Minimo.x, QuotaTerra, r.Massimo.y),
                    new Vector3(r.Massimo.x, QuotaTerra, r.Massimo.y), new Vector3(r.Massimo.x, QuotaTerra, r.Minimo.y),
                };
                var normali = Enumerable.Repeat(Vector3.up, vertici.Length).ToArray();
                var uv = UvSuolo.UvQuadrato(r.Minimo, r.Massimo, metri);
                unione.Aggiungi(0, vertici, normali, uv, new[] { 0, 1, 2, 0, 2, 3 }, Matrix4x4.identity);
                rettangoli++;
            }
            if (unione.Vertici.Count == 0) return 0;
            var go = new GameObject(NomeTerra) { isStatic = true };
            go.transform.SetParent(radice, false);
            go.AddComponent<MeshFilter>().sharedMesh = archivio.Salva(unione, "Bologna_Terra", false, true);
            go.AddComponent<MeshRenderer>().sharedMaterial = materiale;
            return rettangoli;
        }

        /// <summary>Il rettangolo del portico per ogni casa con il portico di legno, nello spazio della casa.</summary>
        static void AggiungiPorticiLegno(List<List<Vector2>> poligoni, CittaStorica disposta, ConfigCitta citta, ConfigDettagli dettagli)
        {
            foreach (var isolato in disposta.Isolati)
            foreach (var casa in isolato.Case)
            {
                if (!casa.Portico) continue;
                var stile = SceltaStileCasa.Scegli(casa, casa.Via, citta.Seme, dettagli);
                if (stile.Sostegno != TipoSostegno.Legno) continue;
                var w = casa.Larghezza * 0.5f - RientroPortico;
                var davanti = RientroPortico;
                var dietro = -citta.ProfonditaPortico + RientroPortico;
                var locali = new[]
                {
                    new Vector3(-w, 0f, dietro), new Vector3(w, 0f, dietro),
                    new Vector3(w, 0f, davanti), new Vector3(-w, 0f, davanti),
                };
                poligoni.Add(locali.Select(p =>
                {
                    var ruotato = casa.Rotazione * p;
                    return new Vector2(casa.Origine.x + ruotato.x, casa.Origine.z + ruotato.z);
                }).ToList());
            }
        }

        /// <summary>La fascia dentro le mura: un quadrilatero per tratto, con il bordo interno che varia d'angolo in angolo.</summary>
        static void AggiungiFasciaMura(List<List<Vector2>> poligoni, AnelloMura anello)
        {
            if (anello == null || anello.Interno.Count < 3) return;
            var punti = anello.Interno;
            var n = punti.Count;
            var interno = new Vector2[n];
            for (var i = 0; i < n; i++)
            {
                var prima = punti[(i - 1 + n) % n];
                var qui = punti[i];
                var dopo = punti[(i + 1) % n];
                var bisettrice = (NormaleSinistra(prima, qui) + NormaleSinistra(qui, dopo)).normalized;
                var scarto = CasoPunto(i) * ScartoBordoMura;
                interno[i] = qui + bisettrice * (FasciaMura + scarto);
            }
            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                var quad = new List<Vector2> { punti[i], punti[j], interno[j], interno[i] };
                poligoni.Add(quad);
            }
        }

        /// <summary>La normale sinistra del tratto: con l'anello antiorario punta dentro la città.</summary>
        static Vector2 NormaleSinistra(Vector2 a, Vector2 b)
        {
            var lungo = (b - a).normalized;
            return new Vector2(-lungo.y, lungo.x);
        }

        /// <summary>Numero stabile in [0, 1) dall'indice del punto: niente Random, il bordo è uguale a ogni build.</summary>
        static float CasoPunto(int i)
        {
            var x = unchecked((uint)(i * 1103515245 + 12345));
            return (x & 0xFFFF) / 65536f;
        }
    }
}
