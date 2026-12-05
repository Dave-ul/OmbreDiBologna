using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti della pianta storica: proiezione, scala della città, tolleranze e larghezze delle strade.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config pianta", fileName = "ConfigPianta")]
    public sealed class ConfigPianta : ScriptableObject
    {
        [Serializable]
        public struct LarghezzaClasse
        {
            [Tooltip("Valore del tag highway di OSM.")]
            public string Classe;
            [Tooltip("Da facciata a facciata, in metri reali.")]
            [Min(1f)] public float Larghezza;
        }

        [Header("Proiezione")]
        [Tooltip("Origine del piano di gioco: centro di Piazza Maggiore (gradi WGS84).")]
        public double OrigineLatitudine = 44.49375;
        public double OrigineLongitudine = 11.34270;
        [Tooltip("Metri di gioco per metro reale. Dal 6.2 è 1: pianta, luoghi e torri a grandezza vera come le altezze (Docs/altezze-1506.md).")]
        [Range(0.05f, 1f)] public float Scala = 1f;

        [Header("Grafo delle strade (metri reali)")]
        [Tooltip("Due punti più vicini di così sono lo stesso incrocio.")]
        [Min(0.01f)] public float TolleranzaAggancio = 0.5f;
        [Tooltip("Facce più piccole sono isole di traffico o errori della pianta, non isolati (m²).")]
        [Min(0f)] public float AreaMinimaIsolato = 150f;
        [Tooltip("Una faccia è una piazza se almeno questa parte del bordo viene da vie con nome di piazza.")]
        [Range(0f, 1f)] public float QuotaBordoPiazza = 0.75f;
        [Tooltip("Una faccia è una piazza se le piazze OSM che contiene ne coprono almeno questa parte.")]
        [Range(0f, 1f)] public float QuotaAreaPiazza = 0.5f;
        public List<string> PrefissiPiazza = new() { "Piazza", "Piazzetta", "Piazzale", "Largo" };

        [Header("Confine lungo le mura")]
        [Tooltip("Settori angolari attorno all'origine: in ognuno il confine passa per il punto dei viali più vicino.")]
        [Min(8)] public int SettoriConfine = 720;
        [Tooltip("Passo con cui si campionano i viali prima di scegliere i punti (metri reali).")]
        [Min(0.5f)] public float PassoCampioniConfine = 5f;

        [Header("Larghezze delle strade (metri reali)")]
        public List<LarghezzaClasse> Larghezze = new()
        {
            new() { Classe = "primary", Larghezza = 12f },
            new() { Classe = "secondary", Larghezza = 10f },
            new() { Classe = "tertiary", Larghezza = 9f },
            new() { Classe = "unclassified", Larghezza = 7f },
            new() { Classe = "residential", Larghezza = 7f },
            new() { Classe = "pedestrian", Larghezza = 6f },
            new() { Classe = "living_street", Larghezza = 5f },
        };
        [Tooltip("Per le classi che non sono in elenco.")]
        [Min(1f)] public float LarghezzaPredefinita = 6f;

        public PuntoGeo Origine => new(OrigineLatitudine, OrigineLongitudine);

        public float LarghezzaDi(string classe)
        {
            foreach (var l in Larghezze)
                if (l.Classe == classe) return l.Larghezza;
            return LarghezzaPredefinita;
        }

        public bool NomeDiPiazza(string nome)
        {
            foreach (var prefisso in PrefissiPiazza)
                if (nome.StartsWith(prefisso + " ", StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
