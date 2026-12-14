using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Chiave di condivisione delle mesh dei pezzi sciolti (le missioni): stessa primitiva, stessa scala arrotondata al
    /// centimetro e stesso materiale danno le stesse coordinate di texture, quindi una mesh sola per tutti.
    /// </summary>
    public readonly struct ChiavePezzoUv : IEquatable<ChiavePezzoUv>
    {
        /// <summary>La scala si arrotonda al centimetro: mezzo centimetro non si vede e le mesh si condividono.</summary>
        public const float Passo = 0.01f;

        public readonly string Primitiva;
        public readonly Vector3Int Scala;
        public readonly string Materiale;

        ChiavePezzoUv(string primitiva, Vector3Int scala, string materiale)
        {
            Primitiva = primitiva;
            Scala = scala;
            Materiale = materiale;
        }

        /// <summary>La chiave del pezzo; la scala si prende in valore assoluto (uno specchio non cambia la texture).</summary>
        public static ChiavePezzoUv Di(string primitiva, Vector3 scala, string materiale)
        {
            if (string.IsNullOrEmpty(primitiva)) throw new ArgumentException("Serve il nome della primitiva.", nameof(primitiva));
            if (string.IsNullOrEmpty(materiale)) throw new ArgumentException("Serve il nome del materiale.", nameof(materiale));
            return new ChiavePezzoUv(primitiva, InCentimetri(scala), materiale);
        }

        /// <summary>La scala in metri con cui si proietta: quella arrotondata, uguale per tutte le mesh condivise.</summary>
        public Vector3 ScalaInMetri => new(Scala.x * Passo, Scala.y * Passo, Scala.z * Passo);

        /// <summary>Il nome dell'asset: la chiave scritta in chiaro, così si legge a colpo d'occhio.</summary>
        public string Nome => $"Pezzo_{Primitiva}_{Scala.x}x{Scala.y}x{Scala.z}_{Materiale}";

        static Vector3Int InCentimetri(Vector3 scala) => new(
            Mathf.RoundToInt(Mathf.Abs(scala.x) / Passo),
            Mathf.RoundToInt(Mathf.Abs(scala.y) / Passo),
            Mathf.RoundToInt(Mathf.Abs(scala.z) / Passo));

        public bool Equals(ChiavePezzoUv altro) => Scala == altro.Scala && Primitiva == altro.Primitiva &&
                                                   Materiale == altro.Materiale;

        public override bool Equals(object oggetto) => oggetto is ChiavePezzoUv altra && Equals(altra);

        public override int GetHashCode() => HashCode.Combine(Primitiva, Scala, Materiale);

        public static bool operator ==(ChiavePezzoUv a, ChiavePezzoUv b) => a.Equals(b);
        public static bool operator !=(ChiavePezzoUv a, ChiavePezzoUv b) => !a.Equals(b);
    }

    /// <summary>
    /// Quali pezzi sciolti vogliono le coordinate rifatte: le primitive di Unity (i loro UV sono 0-1 per faccia) con un
    /// materiale della guida di stile. Il resto resta com'è: le mesh già proiettate e i materiali a tinta piatta.
    /// </summary>
    public static class RegoleUvPezzi
    {
        /// <summary>Le mesh delle primitive di Unity: i loro UV sono 0-1 per faccia, non metri, e vanno rifatti.</summary>
        public static readonly HashSet<string> MeshesPrimitive = new()
        {
            "Cube", "Sphere", "Cylinder", "Capsule", "Quad", "Plane",
        };

        public static bool Primitiva(string nomeMesh) => !string.IsNullOrEmpty(nomeMesh) && MeshesPrimitive.Contains(nomeMesh);

        public static bool DaTrattare(string nomeMesh, string nomeMateriale) =>
            Primitiva(nomeMesh) && SceltaUv.Conosciuto(nomeMateriale);
    }
}
