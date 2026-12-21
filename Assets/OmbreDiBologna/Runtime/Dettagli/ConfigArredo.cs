using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti dell'arredo delle strade nel 1506 (prompt 9.3, passo D): misure dei tipi, divieti, passi,
    /// probabilità e tetto degli oggetti. Tutte le misure sono in metri di gioco.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config arredo", fileName = "ConfigArredo")]
    public sealed class ConfigArredo : ScriptableObject
    {
        [Header("Seme e tetto")]
        public int Seme = 1506;
        [Min(1)] public int MassimoOggetti = 1200;

        [Header("Divieti e passi")]
        [Tooltip("Nessun oggetto a meno di questa distanza da un punto delle missioni, da tuffi e bersagli.")]
        [Min(1f)] public float DistanzaMinimaMissione = 6f;
        [Tooltip("Spazio libero minimo che deve restare in mezzo alla strada.")]
        [Min(3f)] public float SpazioLiberoMinimo = 3f;
        [Min(0.5f)] public float PassoFacciata = 4.2f;
        [Tooltip("Distanza minima dello schienale dell'oggetto dallo spigolo del lotto (m).")]
        [Min(0.05f)] public float MargineFacciata = 0.25f;
        [Tooltip("Spazio che deve restare libero fra porta o banco e oggetto (m per lato).")]
        [Min(0.1f)] public float MargineApertura = 0.4f;
        [Tooltip("Spazio libero minimo fra l'oggetto e il filo degli archi nelle case col portico (m).")]
        [Min(1f)] public float SpazioLiberoPortico = 1.5f;
        [Min(0f)] public float DistaccoFacciata = 0.05f;
        [Tooltip("Distanza minima fra il centro di due oggetti in pianta.")]
        [Min(0.2f)] public float DistanzaTraOggetti = 1.2f;
        [Min(0.3f)] public float DistanzaTraLumi = 2f;
        [Tooltip("Cortili e piazzette più stretti di questa area non prendono il pozzo.")]
        [Min(10f)] public float AreaMinimaPozzo = 40f;
        [Tooltip("Le piazze fino a questa area sono piazzette e possono avere un pozzo.")]
        [Min(50f)] public float AreaMassimaPiazzetta = 900f;

        [Header("Probabilità dei tipi lungo le facciate")]
        [Range(0f, 1f)] public float ProbabilitaBotte = 0.24f;
        [Range(0f, 1f)] public float ProbabilitaCassa = 0.16f;
        [Range(0f, 1f)] public float ProbabilitaSecchio = 0.10f;
        [Range(0f, 1f)] public float ProbabilitaPanca = 0.08f;
        [Range(0f, 1f)] public float ProbabilitaCatasta = 0.12f;
        [Range(0f, 1f)] public float ProbabilitaSacco = 0.12f;
        [Range(0f, 1f)] public float ProbabilitaCarro = 0.02f;
        [Tooltip("Quanti carri al massimo in città: è un oggetto raro.")]
        [Min(0)] public int MassimoCarri = 25;
        [Tooltip("Distanza minima in pianta fra due carri.")]
        [Min(10f)] public float DistanzaMinimaTraCarri = 40f;
        [Tooltip("Quanto spesso una botte o una cassa diventa un gruppo con collider.")]
        [Range(0f, 1f)] public float ProbabilitaGruppo = 0.3f;

        [Header("Misure degli oggetti (m)")]
        [Min(0.1f)] public float LatoBotte = 0.65f;
        [Min(0.1f)] public float AltezzaBotte = 1f;
        [Min(0.1f)] public float LatoCassa = 0.7f;
        [Min(0.1f)] public float ProfonditaCassa = 0.6f;
        [Min(0.1f)] public float AltezzaCassa = 0.6f;
        [Min(0.1f)] public float LatoSecchio = 0.35f;
        [Min(0.1f)] public float AltezzaSecchio = 0.4f;
        [Min(0.2f)] public float LunghezzaPanca = 1.6f;
        [Min(0.1f)] public float ProfonditaPanca = 0.45f;
        [Min(0.1f)] public float AltezzaPanca = 0.45f;
        [Min(0.3f)] public float LunghezzaCatasta = 1.8f;
        [Min(0.1f)] public float ProfonditaCatasta = 0.9f;
        [Min(0.2f)] public float AltezzaCatasta = 0.62f;
        [Tooltip("Diametro dei tronchi esagonali della catasta (m).")]
        [Min(0.1f)] public float DiametroTronco = 0.22f;
        [Min(0.1f)] public float LarghezzaSacco = 0.6f;
        [Min(0.1f)] public float ProfonditaSacco = 0.5f;
        [Min(0.1f)] public float AltezzaSacco = 0.55f;
        [Min(1f)] public float LunghezzaCarro = 2.4f;
        [Min(0.4f)] public float LarghezzaCarro = 1.3f;
        [Min(0.5f)] public float AltezzaCarro = 1.05f;
        [Min(0.4f)] public float PianaleCarro = 0.75f;
        [Min(0.02f)] public float SpessorePianaleCarro = 0.08f;
        [Min(0.1f)] public float AltezzaSpondeCarro = 0.35f;
        [Min(0.5f)] public float DiametroRuotaCarro = 1.1f;
        [Min(0.05f)] public float SpessoreRuotaCarro = 0.12f;
        [Min(0.5f)] public float StangaCarro = 1.4f;
        [Min(0.03f)] public float LarghezzaStangaCarro = 0.08f;
        [Min(0.5f)] public float LatoPozzo = 1.6f;
        [Tooltip("Altezza del collider del pozzo: lo scavalco del parkour deve funzionare.")]
        [Min(0.5f)] public float AltezzaColliderPozzo = 1.1f;
        [Tooltip("Nessun collider d'arredo supera questa altezza.")]
        [Min(0.5f)] public float AltezzaMassimaCollider = 1.1f;

        [Header("Carro, panni stesi, stenditoi, edicole")]
        [Min(7f)] public float LarghezzaMinimaCarro = 7f;
        [Min(0.5f)] public float LarghezzaMinimaPanni = 3.5f;
        [Min(1f)] public float LarghezzaMassimaPanni = 6.5f;
        [Tooltip("Quota della corda dei panni stesi: sopra i 3,5 m e sotto i davanzali del secondo piano.")]
        [Min(3.5f)] public float AltezzaPanniStesi = 4.2f;
        [Min(3.6f)] public float QuotaSecondoPiano = 5.6f;
        [Min(1f)] public float PassoPanni = 24f;
        [Min(1)] public int MassimoPanni = 140;
        [Min(0.2f)] public float LarghezzaPannoMinima = 0.5f;
        [Min(0.2f)] public float LarghezzaPannoMassima = 1.1f;
        [Min(0.1f)] public float AltezzaPanno = 0.75f;
        [Min(0.1f)] public float CatenariaPanni = 0.06f;
        [Range(3, 4)] public int SegmentiCatenariaPanni = 4;
        [Tooltip("Distanza del primo panno dai muri e margine libero alle due estremità (m).")]
        [Min(0.1f)] public float MarginePanno = 0.3f;
        [Min(0.05f)] public float DistanzaTraPanni = 0.15f;
        [Tooltip("Corda più lunga di così: niente panni stesi (m).")]
        [Min(2f)] public float LarghezzaMassimaCordaPanni = 8f;
        [Tooltip("Raggio massimo con cui si cerca ciascun muro per i panni stesi (m).")]
        [Min(1f)] public float DistanzaMassimaMuroPanni = 5f;
        [Min(3f)] public float LunghezzaStenditoi = 5f;
        [Min(1.5f)] public float AltezzaStenditoi = 2.6f;
        [Min(0.5f)] public float DistaccoStenditoi = 2f;
        [Tooltip("Quanti posti si provano attorno a ogni tintoria: due lati e due capi, a passi di PassoStenditoi.")]
        [Min(1)] public int TentativiStenditoi = 3;
        [Min(0.5f)] public float PassoStenditoi = 2f;
        [Tooltip("Distanza minima di uno stenditoio dalle vasche, dal casotto e dagli altri ingombri.")]
        [Min(0.2f)] public float MargineStenditoi = 0.8f;
        [Min(0.3f)] public float LarghezzaEdicola = 0.6f;
        [Min(0.5f)] public float AltezzaEdicola = 0.9f;
        [Min(0.05f)] public float SpessoreCorniceEdicola = 0.07f;
        [Min(0.1f)] public float SporgenzaEdicola = 0.2f;
        [Min(0.02f)] public float SporgenzaTettoEdicola = 0.08f;
        [Min(0.02f)] public float AltezzaTettoEdicola = 0.06f;
        [Min(0.05f)] public float AltezzaCroceEdicola = 0.16f;
        [Tooltip("Quota da terra del davanzale dell'edicola votiva (m).")]
        [Min(1f)] public float QuotaEdicola = 1.8f;
        [Tooltip("Di quanto sale l'edicola a ogni tentativo, se tocca un'apertura (m).")]
        [Min(0.05f)] public float PassoEdicola = 0.3f;
        [Tooltip("Quanti tentativi in altezza si provano prima di rinunciare all'edicola.")]
        [Min(1)] public int TentativiEdicola = 4;

        /// <summary>Una configurazione nuova con i valori predefiniti, per i test e il builder quando l'asset manca.</summary>
        public static ConfigArredo Predefinita()
        {
            var config = CreateInstance<ConfigArredo>();
            config.name = "ConfigArredo";
            return config;
        }

        /// <summary>Errori della configurazione; vuoto se va bene.</summary>
        public List<string> Errori()
        {
            var errori = new List<string>();
            if (MassimoOggetti < 1 || MassimoOggetti > 1200) errori.Add("il massimo degli oggetti va da 1 a 1200");
            if (DistanzaMinimaMissione < 6f) errori.Add("i punti delle missioni vogliono almeno 6 m");
            if (SpazioLiberoMinimo < 3f) errori.Add("in strada devono restare liberi almeno 3 m");
            if (PassoFacciata <= 0f || MargineFacciata <= 0f || DistanzaTraOggetti <= 0f) errori.Add("passi dell'arredo non positivi");
            if (LarghezzaMinimaCarro < 7f) errori.Add("il carro vuole vie larghe almeno 7 m");
            if (MassimoCarri < 0 || MassimoCarri > 200) errori.Add("il massimo dei carri va da 0 a 200");
            if (DistanzaMinimaTraCarri < 10f) errori.Add("due carri vogliono almeno 10 m fra loro");
            if (TentativiStenditoi < 1 || PassoStenditoi <= 0f || MargineStenditoi <= 0f)
                errori.Add("i tentativi degli stenditoi non sono validi");
            if (AltezzaPanniStesi < 3.5f) errori.Add("i panni stesi stanno sopra i 3,5 m");
            if (AltezzaPanniStesi >= QuotaSecondoPiano) errori.Add("i panni stesi coprono le finestre del secondo piano");
            if (AltezzaMassimaCollider > 1.1f + 1e-4f) errori.Add("i collider dell'arredo superano 1,1 m");
            if (AltezzaColliderPozzo > AltezzaMassimaCollider + 1e-4f) errori.Add("il collider del pozzo supera il massimo");
            if (LarghezzaMinimaPanni < 2f || LarghezzaMassimaPanni <= LarghezzaMinimaPanni)
                errori.Add("la fascia delle vie con i panni stesi non è valida");
            ControllaProbabilita(errori, ProbabilitaBotte, "botti");
            ControllaProbabilita(errori, ProbabilitaCassa, "casse");
            ControllaProbabilita(errori, ProbabilitaSecchio, "secchi");
            ControllaProbabilita(errori, ProbabilitaPanca, "panche");
            ControllaProbabilita(errori, ProbabilitaCatasta, "cataste");
            ControllaProbabilita(errori, ProbabilitaSacco, "sacchi");
            ControllaProbabilita(errori, ProbabilitaCarro, "carro");
            ControllaProbabilita(errori, ProbabilitaGruppo, "gruppi");
            if (LatoBotte <= 0f || LatoCassa <= 0f || LatoSecchio <= 0f || LunghezzaPanca <= 0f || LunghezzaCatasta <= 0f ||
                LarghezzaSacco <= 0f || LunghezzaCarro <= 0f || LatoPozzo <= 0f || LarghezzaEdicola <= 0f || AltezzaEdicola <= 0f ||
                LunghezzaStenditoi <= 0f || AltezzaStenditoi <= 0f || PassoPanni <= 0f)
                errori.Add("misure dell'arredo non positive");
            if (MargineApertura <= 0f || SpazioLiberoPortico < 1f || MargineFacciata <= 0f)
                errori.Add("margini dell'arredo non validi");
            if (DiametroTronco <= 0f || PianaleCarro <= 0f || DiametroRuotaCarro <= 0.5f || StangaCarro <= 0.5f ||
                AltezzaSpondeCarro <= 0f || SpessoreRuotaCarro <= 0f)
                errori.Add("misure di catasta e carro non valide");
            if (LarghezzaPannoMinima < 0.2f || LarghezzaPannoMassima <= LarghezzaPannoMinima || CatenariaPanni < 0f ||
                SegmentiCatenariaPanni < 3 || SegmentiCatenariaPanni > 4 || MarginePanno <= 0f || DistanzaTraPanni <= 0f ||
                DistanzaMassimaMuroPanni <= 0f)
                errori.Add("misure dei panni stesi non valide");
            if (SpessoreCorniceEdicola <= 0f || PassoEdicola <= 0f || TentativiEdicola < 1 ||
                SporgenzaTettoEdicola <= 0f || AltezzaTettoEdicola <= 0f || AltezzaCroceEdicola <= 0f)
                errori.Add("misure dell'edicola non valide");
            return errori;
        }

        static void ControllaProbabilita(List<string> errori, float valore, string cosa)
        {
            if (valore < 0f || valore > 1f) errori.Add($"probabilità fuori da 0 a 1: {cosa}");
        }
    }
}
