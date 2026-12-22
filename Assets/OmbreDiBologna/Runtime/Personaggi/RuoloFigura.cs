using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>I ruoli delle figure del 9.4: protagonisti, storici, guardie e folle.</summary>
    public enum RuoloFigura
    {
        Lucio, Nerina, GuardiaOrdine, Capitano, UomoPagato, Papa, Michelangelo, Marescotti, Gentiluomo,
        Notaio, Mercante, Cantastorie, Popolano, Popolana, Anziano, Anziana, MestiereMercato,
        MestiereCanali, Demolitore, Compagnia, Serva,
    }

    public enum CorpoFigura { Maschio, Femmina }

    /// <summary>I capi fatti da codice (prompt 9.4, passo A).</summary>
    public enum CapoFigura
    {
        BerrettaTagliere, BerrettaMorbida, CappelloPaglia, Cuffia, VeloSpalle, Camauro, Mozzetta,
        MantelloCorto, VesteLungaMaschile, GonnaLunga, Grembiule, ManichePendenti, TabarroPartito,
        StemmaPetto, Fascia, Pennacchio, FaldaCappello,
    }

    /// <summary>Le zone di colore: ogni vertice della figura porta la sua zona, il colore sta nel vertice.</summary>
    public enum ZonaFigura
    {
        Pelle, Capelli, Barba, Veste, VesteSecondaria, Calze, Scarpe, Grembiule, ManiTinte, Cappello,
        Mantello, Stemma, Fascia, Pennacchio, Oro, Bianco, Cuoio, Occhi,
        MacchiaGuado, MacchiaRobbia, MacchiaGuaderella, CalzeSecondaria,
    }

    public enum PosaFigura { InPiedi, Parla, BracciaConserte, BracciaAlzate, InSella }

    public enum TipoCavallo { Cavallo, Mula }

    [Serializable]
    public struct PesoOsso
    {
        public string Osso;
        public float Peso;
        public PesoOsso(string osso, float peso) { Osso = osso; Peso = peso; }
    }

    /// <summary>
    /// Descrizione pura di una figura: corpo, pezzi Quaternius, capi da codice, colori per zona, altezza e
    /// corporatura. La produce <see cref="SceltaFigura"/> dal ruolo e dal seme.
    /// </summary>
    public sealed class DescrizioneFigura
    {
        public RuoloFigura Ruolo;
        public CorpoFigura Corpo;
        public string CorpoBase = string.Empty;
        public string Abito = string.Empty;
        public string Acconciatura = string.Empty;
        public string Barba = string.Empty;
        public readonly List<CapoFigura> Capi = new List<CapoFigura>();

        public Color32 Pelle;
        public Color32 Capelli;
        public Color32 BarbaColore;
        public Color32 Veste;
        public Color32 VesteSecondaria;
        public Color32 Calze;
        /// <summary>La calza della gamba destra: nel popolo può avere un altro colore.</summary>
        public Color32 CalzeSecondaria;
        public Color32 Scarpe;
        public Color32 Grembiule;
        public Color32 Cappello;
        public Color32 Mantello;
        public Color32 Stemma;
        public Color32 Fascia;
        public Color32 Pennacchio;
        public Color32 Cuoio;
        public Color32 Oro;
        public Color32 Bianco;
        public Color32[] Macchie = Array.Empty<Color32>();

        public float Altezza = 1.74f;
        public float Corporatura = 1f;
        public bool ManiTinte;

        public bool HaCapo(CapoFigura capo) => Capi.Contains(capo);
        public bool VesteLunga => HaCapo(CapoFigura.VesteLungaMaschile) || HaCapo(CapoFigura.GonnaLunga);

        /// <summary>Tutti i pezzi Quaternius richiesti (per il controllo sui pezzi vietati).</summary>
        public IEnumerable<string> PartiQuaternius()
        {
            yield return CorpoBase;
            yield return Abito;
            if (!string.IsNullOrEmpty(Acconciatura)) yield return Acconciatura;
            if (!string.IsNullOrEmpty(Barba)) yield return Barba;
        }

        public Color32 Colore(ZonaFigura zona) => zona switch
        {
            ZonaFigura.Pelle => Pelle,
            ZonaFigura.Capelli => Capelli,
            ZonaFigura.Barba => BarbaColore,
            ZonaFigura.Veste => Veste,
            ZonaFigura.VesteSecondaria => VesteSecondaria,
            ZonaFigura.Calze => Calze,
            ZonaFigura.CalzeSecondaria => CalzeSecondaria,
            ZonaFigura.Scarpe => Scarpe,
            ZonaFigura.Grembiule => Grembiule,
            ZonaFigura.ManiTinte => ManiTinte ? Color.Lerp(Pelle, Macchie.Length > 0 ? Macchie[0] : Pelle, 0.45f) : Pelle,
            ZonaFigura.Cappello => Cappello,
            ZonaFigura.Mantello => Mantello,
            ZonaFigura.Stemma => Stemma,
            ZonaFigura.Fascia => Fascia,
            ZonaFigura.Pennacchio => Pennacchio,
            ZonaFigura.Oro => Oro,
            ZonaFigura.Bianco => Bianco,
            ZonaFigura.Cuoio => Cuoio,
            ZonaFigura.Occhi => new Color32(255, 255, 255, 255),
            ZonaFigura.MacchiaGuado => Macchia(0),
            ZonaFigura.MacchiaRobbia => Macchia(1),
            ZonaFigura.MacchiaGuaderella => Macchia(2),
            _ => Pelle,
        };

        Color32 Macchia(int indice) => Macchie.Length == 0 ? Grembiule : Macchie[indice % Macchie.Length];
    }
}
