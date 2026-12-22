using System;
using UnityEngine;

namespace OmbreDiBologna
{
    public enum RegioneAtlante { Abito, PelleMaschio, PelleFemmina, Capelli1, Capelli2, Occhi, Bianco }

    /// <summary>
    /// L'atlante unico delle figure (1024, 512 nel Web): rettangoli in UV normalizzate, mappatura delle UV
    /// originali dentro il loro riquadro e riquadro bianco per i capi da codice.
    /// </summary>
    public static class AtlanteFigura
    {
        public const float Margine = 0.004f;

        public static Rect Riquadro(RegioneAtlante regione) => regione switch
        {
            RegioneAtlante.Abito => new Rect(0f, 0f, 0.5f, 0.5f),
            RegioneAtlante.PelleMaschio => new Rect(0.5f, 0f, 0.5f, 0.5f),
            RegioneAtlante.PelleFemmina => new Rect(0f, 0.5f, 0.5f, 0.5f),
            RegioneAtlante.Capelli1 => new Rect(0.5f, 0.5f, 0.25f, 0.25f),
            RegioneAtlante.Capelli2 => new Rect(0.75f, 0.5f, 0.25f, 0.25f),
            RegioneAtlante.Occhi => new Rect(0.5f, 0.75f, 0.25f, 0.25f),
            _ => new Rect(0.75f, 0.75f, 0.25f, 0.25f),
        };

        public static Vector2 Uv(RegioneAtlante regione, Vector2 originale)
        {
            var r = Riquadro(regione);
            var u = Mathf.Clamp01(originale.x);
            var v = Mathf.Clamp01(originale.y);
            var margineU = Margine / Mathf.Max(0.01f, r.width);
            var margineV = Margine / Mathf.Max(0.01f, r.height);
            // Il riquadro non è tutto l'atlante: senza il prodotto per larghezza e altezza le UV uscivano dal
            // riquadro e finivano in quello accanto (mezzo viso e metà petto nel riquadro sbagliato).
            return new Vector2(r.x + r.width * Mathf.Lerp(margineU, 1f - margineU, u),
                r.y + r.height * Mathf.Lerp(margineV, 1f - margineV, v));
        }

        public static Vector2 Centro(RegioneAtlante regione)
        {
            var r = Riquadro(regione);
            return new Vector2(r.x + r.width * 0.5f, r.y + r.height * 0.5f);
        }

        /// <summary>La regione dell'atlante di un materiale Quaternius (o del riquadro bianco).</summary>
        public static RegioneAtlante RegioneDi(string materiale)
        {
            var nome = materiale ?? string.Empty;
            if (nome.IndexOf("Eyes", StringComparison.OrdinalIgnoreCase) >= 0) return RegioneAtlante.Occhi;
            if (nome.IndexOf("Hair_2", StringComparison.OrdinalIgnoreCase) >= 0) return RegioneAtlante.Capelli2;
            if (nome.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0) return RegioneAtlante.Capelli1;
            if (nome.IndexOf("Superhero_Female", StringComparison.OrdinalIgnoreCase) >= 0) return RegioneAtlante.PelleFemmina;
            if (nome.IndexOf("Superhero", StringComparison.OrdinalIgnoreCase) >= 0) return RegioneAtlante.PelleMaschio;
            if (nome.IndexOf("Peasant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                nome.IndexOf("Ranger", StringComparison.OrdinalIgnoreCase) >= 0) return RegioneAtlante.Abito;
            return RegioneAtlante.Bianco;
        }
    }

    /// <summary>Regole dei vestiti: ossa coperte dalle vesti lunghe, pezzi Quaternius vietati alle figure del 1506.</summary>
    public static class RegoleVeste
    {
        static readonly string[] OssaCoperte =
        {
            "pelvis", "spine_01", "thigh_l", "thigh_r", "calf_l", "calf_r",
        };

        public static bool PezzoVietato(string percorso)
        {
            if (string.IsNullOrEmpty(percorso)) return false;
            foreach (var vietato in SceltaFigura.PezziVietati)
                if (percorso.IndexOf(vietato, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public static bool OssoCoperto(string osso)
        {
            foreach (var coperto in OssaCoperte)
                if (osso == coperto) return true;
            return false;
        }

        /// <summary>Un triangolo è sotto una veste lunga o una gonna quando tutti i suoi vertici stanno su ossa coperte.</summary>
        public static bool TriangoloSottoVeste(bool vesteLunga, string ossoA, string ossoB, string ossoC) =>
            vesteLunga && OssoCoperto(ossoA) && OssoCoperto(ossoB) && OssoCoperto(ossoC);
    }
}
