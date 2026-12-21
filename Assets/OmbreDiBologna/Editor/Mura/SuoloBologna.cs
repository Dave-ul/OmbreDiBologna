using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Il suolo della città: selciato dentro le mura e campagna fuori, con i buchi dove passano canali, fossato e vasche.
    /// Le celle uguali diventano rettangoli di una sola mesh con il suo collider.
    /// </summary>
    public static class SuoloBologna
    {
        /// <summary>Il suolo va oltre la barriera di tanto, così dalle mura non se ne vede il bordo.</summary>
        const float OltreLaBarriera = 40f;
        /// <summary>Le vasche si scavano fino a metà del loro bordo, che copre il gradino delle celle.</summary>
        const float MezzoBordo = 0.5f;
        const int SottoMeshCitta = 0;
        const int SottoMeshCampagna = 1;
        /// <summary>Una ripetizione della texture della campagna ogni tanti metri: la campagna è una tinta unita.</summary>
        const float PassoUvCampagna = 4f;

        public readonly struct Esito
        {
            public readonly Mesh Mesh;
            public readonly int Rettangoli;
            public readonly int CelleScavate;

            public Esito(Mesh mesh, int rettangoli, int celleScavate)
            {
                Mesh = mesh;
                Rettangoli = rettangoli;
                CelleScavate = celleScavate;
            }
        }

        public static RasterSuolo Scava(AnelloMura anello, ReteCanali rete, IReadOnlyList<TrattoCanale> fossato, Opifici opifici, ConfigCanali config)
        {
            var minimo = anello.Barriera.Aggregate(Vector2.positiveInfinity, Vector2.Min) - Vector2.one * OltreLaBarriera;
            var massimo = anello.Barriera.Aggregate(Vector2.negativeInfinity, Vector2.Max) + Vector2.one * OltreLaBarriera;
            var raster = new RasterSuolo(minimo, massimo, config.Cella);
            raster.Riempi(anello.Interno, RasterSuolo.Citta);
            foreach (var tratto in rete.Tratti.Concat(fossato))
                raster.Capsula(tratto.A, tratto.B, tratto.Larghezza * 0.5f + config.MargineScavo, RasterSuolo.Scavo);
            foreach (var volta in rete.Volte) raster.Riempi(volta.Impronta, RasterSuolo.Citta);
            foreach (var vasca in opifici.Tintorie.SelectMany(t => t.Vasche))
            {
                var r = CostruttoreCanali.Rettangolo.Di(vasca);
                var bordo = config.BordoVasche * MezzoBordo * 2f;
                raster.Riempi(PostiPorte.Rettangolo(r.Centro, r.Lungo, r.Lunghezza + bordo, r.Larghezza + bordo), RasterSuolo.Scavo);
            }
            return raster;
        }

        /// <summary>Maschera dei poligoni (orti o piazze) con le celle di scavo (canali, fossato, vasche) già tolte.</summary>
        public static RasterSuolo Maschera(RasterSuolo scavo, IEnumerable<List<Vector2>> poligoni, byte codice)
        {
            if (scavo == null) throw new System.ArgumentNullException(nameof(scavo));
            var massimo = scavo.Minimo + new Vector2(scavo.Colonne * scavo.Cella, scavo.Righe * scavo.Cella);
            var maschera = new RasterSuolo(scavo.Minimo, massimo, scavo.Cella);
            foreach (var poligono in poligoni)
                if (poligono != null && poligono.Count >= 3) maschera.RiempiTogliendo(poligono, codice, scavo);
            return maschera;
        }

        /// <summary>Una sotto-mesh per il selciato e una per la campagna, tutte a quota zero con la faccia in su.</summary>
        /// <param name="passoCitta">Metri di una ripetizione del selciato: la voce della griglia di stile.</param>
        public static Esito Mesh(RasterSuolo raster, ArchivioMeshUnite archivio, string nome, float passoCitta)
        {
            if (passoCitta <= 0f) throw new System.ArgumentException($"Passo del selciato non positivo: {passoCitta}.", nameof(passoCitta));
            var unione = new UnioneMesh();
            var rettangoli = 0;
            foreach (var (codice, sottoMesh, passo) in new[]
                     {
                         (RasterSuolo.Citta, SottoMeshCitta, passoCitta),
                         (RasterSuolo.Campagna, SottoMeshCampagna, PassoUvCampagna),
                     })
                foreach (var r in raster.Rettangoli(codice))
                {
                    Quadrato(unione, sottoMesh, r, passo);
                    rettangoli++;
                }
            // Il suolo si vede e fa da MeshCollider: la mesh resta leggibile alla CPU e con UV a 32 bit, così il
            // selciato lontano dal centro non fa strisce.
            return new Esito(archivio.Salva(unione, nome, leggibile: true, uvFloat32: true), rettangoli, raster.Conta(RasterSuolo.Scavo));
        }

        static void Quadrato(UnioneMesh unione, int sottoMesh, RettangoloSuolo r, float passoUv)
        {
            var vertici = new[]
            {
                new Vector3(r.Minimo.x, 0f, r.Minimo.y), new Vector3(r.Minimo.x, 0f, r.Massimo.y),
                new Vector3(r.Massimo.x, 0f, r.Massimo.y), new Vector3(r.Massimo.x, 0f, r.Minimo.y),
            };
            var normali = Enumerable.Repeat(Vector3.up, vertici.Length).ToArray();
            var uv = UvSuolo.UvQuadrato(r.Minimo, r.Massimo, passoUv);
            unione.Aggiungi(sottoMesh, vertici, normali, uv, new[] { 0, 1, 2, 0, 2, 3 }, Matrix4x4.identity);
        }
    }
}
