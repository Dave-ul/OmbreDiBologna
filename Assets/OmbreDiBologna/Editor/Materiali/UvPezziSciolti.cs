using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I pezzi sciolti delle missioni: cubi creati con la primitiva di Unity e vestiti con i materiali della città, che
    /// tengono gli UV 0-1 del cubo (ciottoli da un metro e mezzo, coppi a strisce larghe). Qui la mesh si sostituisce con
    /// una copia con le coordinate in metri, la stessa regola dell'unione: proiezione a scatola nello spazio del pezzo con
    /// la sua scala, fascia del trim sheet o riquadro dell'atlante. Collider e appigli non si toccano: i BoxCollider
    /// restano dove sono.
    /// </summary>
    public static class UvPezziSciolti
    {
        /// <summary>
        /// Rifà gli UV dei pezzi sotto la radice. Le mesh uguali (stessa primitiva, scala arrotondata al centimetro e
        /// materiale) si condividono; si salvano in <see cref="ArchivioMeshUnite"/>, che a fine costruzione toglie quelle
        /// non più usate. Restituisce quanti renderer sono stati trattati.
        /// </summary>
        public static int Applica(Transform radice, ConfigMateriali stile, ArchivioMeshUnite archivio) =>
            Applica(radice, stile, archivio, new Dictionary<ChiavePezzoUv, Mesh>());

        /// <summary>
        /// Come sopra, con le mesh già fatte in comune fra più radici: l'archivio non accetta due volte lo stesso nome, e
        /// le missioni si somigliano abbastanza da avere pezzi uguali.
        /// </summary>
        public static int Applica(Transform radice, ConfigMateriali stile, ArchivioMeshUnite archivio,
            Dictionary<ChiavePezzoUv, Mesh> condivise)
        {
            if (radice == null) throw new ArgumentException("Serve la radice dei pezzi.", nameof(radice));
            if (stile == null) throw new ArgumentException("Serve la guida di stile.", nameof(stile));
            if (archivio == null) throw new ArgumentException("Serve l'archivio delle mesh.", nameof(archivio));
            if (condivise == null) throw new ArgumentException("Serve il registro delle mesh condivise.", nameof(condivise));
            var atlante = ProiezionePezzo.Atlante(stile);
            var trattati = 0;
            foreach (var pezzo in radice.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filtro = pezzo.GetComponent<MeshFilter>();
                var mesh = filtro != null ? filtro.sharedMesh : null;
                var materiale = pezzo.sharedMaterial;
                if (mesh == null || materiale == null || !RegoleUvPezzi.DaTrattare(mesh.name, materiale.name)) continue;
                var chiave = ChiavePezzoUv.Di(mesh.name, pezzo.transform.lossyScale, materiale.name);
                if (!condivise.TryGetValue(chiave, out var nuova))
                {
                    nuova = Crea(chiave, mesh, stile, atlante, archivio);
                    condivise[chiave] = nuova;
                }
                filtro.sharedMesh = nuova;
                trattati++;
            }
            return trattati;
        }

        /// <summary>Una copia della primitiva con gli UV in metri, salvata con il nome della chiave.</summary>
        static Mesh Crea(ChiavePezzoUv chiave, Mesh mesh, ConfigMateriali stile, AtlanteEdifici atlante,
            ArchivioMeshUnite archivio)
        {
            if (mesh.subMeshCount != 1) throw new InvalidOperationException($"La mesh {mesh.name} ha {mesh.subMeshCount} sotto-mesh.");
            var vertici = mesh.vertices;
            var normali = mesh.normals;
            if (normali.Length != vertici.Length) normali = new Vector3[vertici.Length];
            var uv = mesh.uv;
            if (uv.Length != vertici.Length) uv = new Vector2[vertici.Length];
            var triangoli = mesh.triangles;
            // La scala del pezzo è la misura: un cubo da 8 m si proietta come 8 m. Senza la rotazione del pezzo, se no un
            // muro girato a 45 gradi stira i ciottoli. Il seme dell'atlante è quello della chiave: la stessa mesh ha lo
            // stesso riquadro in qualsiasi radice.
            var spazio = Matrix4x4.Scale(chiave.ScalaInMetri);
            var nuove = ProiezionePezzo.Uv(vertici, normali, uv, triangoli, chiave.Materiale, spazio, stile, atlante,
                SceltaUv.Seme(chiave.Nome), true);
            var unione = new UnioneMesh();
            unione.Aggiungi(0, vertici, normali, nuove, triangoli, Matrix4x4.identity);
            return archivio.Salva(unione, chiave.Nome);
        }
    }
}
