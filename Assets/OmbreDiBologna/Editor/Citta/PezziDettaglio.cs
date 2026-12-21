using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Crea il GameObject di un <see cref="DettaglioMesh"/>: mesh provvisoria, materiale del ruolo, marca
    /// <see cref="AspettoPezzo"/> con riquadro, fascia e se è dettaglio; i dettagli vanno nel livello Dettagli
    /// e non proiettano ombre. Un solo metodo per case, corpi e luoghi.
    /// </summary>
    public static class PezziDettaglio
    {
        public static GameObject Crea(Transform genitore, DettaglioMesh pezzo, Material materiale, List<Mesh> provvisorie,
            bool? dettaglio = null)
        {
            var mesh = Converti(pezzo.Dati, pezzo.Nome);
            provvisorie?.Add(mesh);
            var go = new GameObject(pezzo.Nome) { isStatic = true };
            go.transform.SetParent(genitore, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materiale;
            var marca = go.AddComponent<AspettoPezzo>();
            marca.Riquadro = pezzo.Riquadro ?? string.Empty;
            marca.Fascia = MaterialiCitta.FasciaDiRuolo(pezzo.Ruolo);
            marca.Dettaglio = dettaglio ?? pezzo.Dettaglio;
            if (!marca.Dettaglio) return go;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var livello = LayerMask.NameToLayer(LivelliGioco.Dettagli);
            if (livello >= 0) go.layer = livello;
            return go;
        }

        public static Mesh Converti(DatiMesh dati, string nome)
        {
            var mesh = new Mesh { name = nome };
            mesh.SetVertices(dati.Vertici.ToList());
            mesh.SetNormals(dati.Normali.ToList());
            mesh.SetUVs(0, dati.Uv.ToList());
            mesh.SetTriangles(dati.Triangoli.ToList(), 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
