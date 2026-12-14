using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Unisce tutto ciò che si vede in un isolato in una sola mesh con una sotto-mesh per materiale, appesa al
    /// figlio "Aspetto". Restano come oggetti solo collider e appigli: renderer e filtri spariscono, e con loro gli
    /// oggetti rimasti vuoti (cornici, finestre, archi).
    /// </summary>
    public static class UnioneIsolato
    {
        public const string NomeAspetto = "Aspetto";

        public readonly struct Esito
        {
            public readonly int Pezzi;
            public readonly int OggettiTolti;
            public readonly int Vertici;

            public Esito(int pezzi, int oggettiTolti, int vertici)
            {
                Pezzi = pezzi;
                OggettiTolti = oggettiTolti;
                Vertici = vertici;
            }
        }

        sealed class Forma
        {
            public Vector3[] Vertici;
            public Vector3[] Normali;
            public Vector2[] Uv;
            public int[] Triangoli;
        }

        /// <summary>
        /// Unisce il gruppo. Con la guida di stile ricalcola le coordinate dei cubi (proiezione a scatola, fascia del trim
        /// sheet o riquadro dell'atlante) e divide le UV già in metri per la ripetizione del loro materiale.
        /// </summary>
        public static Esito Unisci(Transform isolato, string nome, ArchivioMeshUnite archivio, ConfigMateriali stile = null)
        {
            var renderer = isolato.GetComponentsInChildren<MeshRenderer>(true);
            var materiali = new List<Material>();
            var forme = new Dictionary<Mesh, Forma>();
            var unione = new UnioneMesh();
            var spazioIsolato = isolato.worldToLocalMatrix;
            var atlante = ProiezionePezzo.Atlante(stile);
            var seme = SceltaUv.Seme(nome);
            foreach (var pezzo in renderer)
            {
                var forma = FormaDi(pezzo, forme);
                var sottoMesh = IndiceMateriale(pezzo, materiali);
                // Si proietta nello spazio del corpo (la casa, il muro, la torre), non in quello dell'isolato: le case sono
                // ruotate verso la loro strada e nello spazio dell'isolato i mattoni si stirerebbero. Per le primitive la
                // scala è la misura: un cubo da 8 m non si proietta come un cubo da 1 m.
                var primitiva = Primitiva(pezzo);
                var spazioPezzo = primitiva
                    ? SpazioProiezione.MatricePrimitiva(isolato, pezzo.transform)
                    : SpazioProiezione.Matrice(isolato, pezzo.transform);
                var uv = ProiezionePezzo.Uv(forma.Vertici, forma.Normali, forma.Uv, forma.Triangoli,
                    pezzo.sharedMaterials[0].name, spazioPezzo, stile, atlante, seme, primitiva);
                unione.Aggiungi(sottoMesh, forma.Vertici, forma.Normali, uv, forma.Triangoli,
                    spazioIsolato * pezzo.transform.localToWorldMatrix);
                var filtro = pezzo.GetComponent<MeshFilter>();
                Object.DestroyImmediate(pezzo);
                Object.DestroyImmediate(filtro);
            }
            var tolti = TogliVuoti(isolato);
            CreaAspetto(isolato, archivio.Salva(unione, nome), materiali);
            return new Esito(renderer.Length, tolti, unione.Vertici.Count);
        }

        static Forma FormaDi(MeshRenderer pezzo, Dictionary<Mesh, Forma> forme)
        {
            var filtro = pezzo.GetComponent<MeshFilter>();
            var mesh = filtro != null ? filtro.sharedMesh : null;
            if (mesh == null) throw new InvalidOperationException($"{pezzo.name} ha un renderer senza mesh.");
            if (forme.TryGetValue(mesh, out var nota)) return nota;
            if (mesh.subMeshCount != 1) throw new InvalidOperationException($"La mesh {mesh.name} ha {mesh.subMeshCount} sotto-mesh.");
            var forma = new Forma { Vertici = mesh.vertices, Normali = mesh.normals, Uv = mesh.uv, Triangoli = mesh.triangles };
            if (forma.Uv.Length == 0) forma.Uv = new Vector2[forma.Vertici.Length];
            forme[mesh] = forma;
            return forma;
        }

        static bool Primitiva(MeshRenderer pezzo)
        {
            var filtro = pezzo.GetComponent<MeshFilter>();
            return filtro != null && filtro.sharedMesh != null && RegoleUvPezzi.Primitiva(filtro.sharedMesh.name);
        }

        static int IndiceMateriale(MeshRenderer pezzo, List<Material> materiali)
        {
            var propri = pezzo.sharedMaterials;
            if (propri.Length != 1 || propri[0] == null)
                throw new InvalidOperationException($"{pezzo.name} deve avere un solo materiale, ne ha {propri.Length}.");
            var indice = materiali.IndexOf(propri[0]);
            if (indice >= 0) return indice;
            materiali.Add(propri[0]);
            return materiali.Count - 1;
        }

        /// <summary>Toglie dal basso gli oggetti senza figli e con il solo Transform; l'isolato resta.</summary>
        public static int TogliVuoti(Transform isolato)
        {
            var vuoti = isolato.GetComponentsInChildren<Transform>(true)
                .Where(t => t != isolato)
                .Reverse()
                .ToList();
            var tolti = 0;
            foreach (var t in vuoti)
            {
                if (t.childCount > 0 || t.GetComponents<Component>().Length > 1) continue;
                Object.DestroyImmediate(t.gameObject);
                tolti++;
            }
            return tolti;
        }

        /// <summary>
        /// Statico ma fuori dallo static batching: la mesh è già unita, e il batching di Unity rovina le normali a 8 bit
        /// (in Play mode interi isolati diventavano neri).
        /// </summary>
        static void CreaAspetto(Transform isolato, Mesh mesh, List<Material> materiali)
        {
            var aspetto = new GameObject(NomeAspetto) { isStatic = true };
            var statico = GameObjectUtility.GetStaticEditorFlags(aspetto);
            GameObjectUtility.SetStaticEditorFlags(aspetto, statico & ~StaticEditorFlags.BatchingStatic);
            aspetto.transform.SetParent(isolato, false);
            aspetto.AddComponent<MeshFilter>().sharedMesh = mesh;
            aspetto.AddComponent<MeshRenderer>().sharedMaterials = materiali.ToArray();
        }
    }
}
