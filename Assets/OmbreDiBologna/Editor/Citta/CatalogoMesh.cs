using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mesh dei tetti e degli archi salvate come asset in Generati/Mesh, una per misura: le case con le stesse
    /// misure condividono la stessa mesh. A fine costruzione si tolgono quelle che nessuno usa più.
    /// </summary>
    public sealed class CatalogoMesh
    {
        public const string Cartella = AssetGenerati.Radice + "/Mesh";
        const string FormatoMisura = "0.000";

        readonly Dictionary<string, Mesh> fatte = new();
        readonly ConfigCitta config;

        public CatalogoMesh(ConfigCitta config)
        {
            this.config = config;
            AssetGenerati.AssicuraCartella(Cartella);
        }

        public Mesh Tetto(float larghezza) =>
            Prendi($"Tetto_{Misura(larghezza)}x{Misura(config.ProfonditaCase)}_g{Misura(config.Gronda)}_p{Misura(config.PendenzaFalde)}",
                () => MeshTetto.Capanna(larghezza, config.ProfonditaCase, config.Gronda, config.PendenzaFalde));

        public Mesh Arco(float luce, float altezza) =>
            Prendi($"Arco_{Misura(luce)}x{Misura(altezza)}_s{Misura(config.LatoPilastro)}_n{config.SegmentiArco}",
                () => MeshArco.Pannello(luce, altezza, config.LatoPilastro, config.SegmentiArco));

        /// <summary>Cancella le mesh della cartella che questa costruzione non ha usato.</summary>
        public int RimuoviNonUsate()
        {
            var usate = new HashSet<string>(fatte.Values.Select(AssetDatabase.GetAssetPath));
            var vecchie = AssetDatabase.FindAssets("t:Mesh", new[] { Cartella })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(percorso => !usate.Contains(percorso))
                .ToList();
            foreach (var percorso in vecchie)
                if (!AssetDatabase.DeleteAsset(percorso)) throw new InvalidOperationException($"Non riesco a cancellare {percorso}.");
            return vecchie.Count;
        }

        static string Misura(float valore) => valore.ToString(FormatoMisura, CultureInfo.InvariantCulture);

        Mesh Prendi(string nome, Func<DatiMesh> crea)
        {
            if (fatte.TryGetValue(nome, out var esistente)) return esistente;
            var mesh = Converti(crea(), nome);
            var salvata = AssetGenerati.Salva(mesh, $"{Cartella}/{nome}.asset");
            fatte[nome] = salvata;
            return salvata;
        }

        static Mesh Converti(DatiMesh dati, string nome)
        {
            var mesh = new Mesh { name = nome };
            mesh.SetVertices(dati.Vertici.ToList());
            mesh.SetNormals(dati.Normali.ToList());
            mesh.SetUVs(0, dati.Uv.ToList());
            mesh.SetTriangles(dati.Triangoli.ToList(), 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
