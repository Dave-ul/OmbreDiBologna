using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Canali scoperti, suolo scavato, mulini e tintorie. Le larghezze dei canali sono in metri reali (stime: le fonti non
    /// le danno) e si moltiplicano per la scala della pianta; quote e misure degli edifici sono a grandezza vera.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config canali", fileName = "ConfigCanali")]
    public sealed class ConfigCanali : ScriptableObject
    {
        [Serializable]
        public struct LarghezzaCanale
        {
            [Tooltip("Nome del canale come in OpenStreetMap.")]
            public string Nome;
            [Tooltip("Metri reali, stima.")]
            [Min(1f)] public float Larghezza;
        }

        [Header("Larghezze (metri reali, stime)")]
        public List<LarghezzaCanale> Larghezze = new()
        {
            new() { Nome = "Canale di Reno", Larghezza = 7f },
            new() { Nome = "Canale delle Moline", Larghezza = 5f },
            new() { Nome = "Canale Cavaticcio", Larghezza = 4f },
            new() { Nome = "Canale Navile", Larghezza = 7f },
            new() { Nome = "Navile", Larghezza = 7f },
            new() { Nome = "Canale di Savena", Larghezza = 3f },
            new() { Nome = "Torrente Aposa", Larghezza = 4f },
        };
        [Min(1f)] public float LarghezzaPredefinita = 3f;
        [Tooltip("Canali di cui si tiene anche il tratto fuori dalle mura, fino al confine giocabile.")]
        public List<string> OltreLeMura = new() { "Canale Navile", "Navile" };

        [Header("Sezione (metri di gioco)")]
        [Tooltip("Dalla superficie al bordo della sponda c'è circa mezzo metro: da lì Lucio esce aggrappandosi.")]
        public float Superficie = -0.45f;
        [Tooltip("Profondo abbastanza per i tuffi dai tetti, come nella Palestra.")]
        public float Fondo = -5.5f;
        [Min(0.3f)] public float SpessoreSponda = 1f;
        [Tooltip("Il cordolo della sponda sporge di poco sopra il selciato.")]
        [Min(0f)] public float AltezzaCordolo = 0.15f;

        [Header("Scavo del suolo")]
        [Tooltip("Lato delle celle con cui si scava il selciato: le sponde coprono il bordo a gradini.")]
        [Min(0.1f)] public float Cella = 0.5f;
        [Tooltip("Lo scavo va oltre l'acqua di così, sotto le sponde.")]
        [Min(0f)] public float MargineScavo = 0.5f;
        [Tooltip("Due capi più vicini di così sono lo stesso canale che continua (metri di gioco).")]
        [Min(0.01f)] public float TolleranzaGiunzione = 1f;

        [Header("Volte sotto le strade")]
        [Tooltip("Una strada che incrocia il canale con un seno dell'angolo più piccolo gli corre accanto e non fa volta.")]
        [Range(0f, 1f)] public float SenoMinimoVolta = 0.5f;
        [Tooltip("La volta copre il canale oltre la strada di così per lato.")]
        [Min(0f)] public float MargineVolta = 0.5f;
        [Tooltip("Volta più lunga di così: la strada è quasi parallela al canale e la volta si ferma qui.")]
        [Min(1f)] public float VoltaMassima = 20f;

        [Header("Mulini e tintorie (WP-Canali; posizioni a regola, non da fonte)")]
        public string CanaleOpifici = "Canale delle Moline";
        [Tooltip("Lungo il canale, da un opificio al successivo (metri di gioco: 90 a grandezza vera, quanti erano a 45 con la " +
                 "scala 0,5): si alternano mulino e tintoria.")]
        [Min(10f)] public float PassoOpifici = 90f;
        [Tooltip("Gli opifici stanno almeno così lontano da volte e capi del canale.")]
        [Min(0f)] public float DistanzaLibera = 6f;
        [Min(3f)] public float LunghezzaMulino = 7f;
        [Tooltip("Il mulino sta a cavallo del canale e ne esce di tanto per lato oltre le sponde.")]
        [Min(0f)] public float SbalzoMulino = 1f;
        [Min(3f)] public float AltezzaMulino = 7f;
        [Min(0.5f)] public float RaggioRuota = 1.6f;
        [Min(0.1f)] public float LarghezzaRuota = 0.6f;
        [Tooltip("Lungo il canale.")]
        [Min(4f)] public float LunghezzaTintoria = 8f;
        [Tooltip("Dal bordo della sponda verso l'isolato.")]
        [Min(3f)] public float ProfonditaTintoria = 6f;
        public Vector2 Vasca = new(2.4f, 2f);
        [Tooltip("Spazio tra le vasche e attorno.")]
        [Min(0.3f)] public float BordoVasche = 0.6f;
        public float FondoVasca = -2.2f;
        public float SuperficieVasca = -0.4f;
        [Min(2f)] public float AltezzaCasotto = 4.5f;

        [Header("Gradini, lavatoi e ponticelli sui canali aperti")]
        [Tooltip("Massimo di dettagli in tutta la città.")]
        [Min(0)] public int MassimoDettagliCanali = 12;
        [Tooltip("Distanza minima fra due dettagli.")]
        [Min(1f)] public float PassoMinimoDettagli = 55f;
        [Tooltip("Distanza minima da volte, mulini, tintorie, capi, tuffi e punti di missione.")]
        [Min(1f)] public float DistanzaDettagliLibera = 22f;
        [Tooltip("Quanto il ponticello va oltre le sponde per capo.")]
        [Min(0f)] public float SbalzoPonticello = 0.3f;
        [Min(1f)] public float LarghezzaPonticello = 1.6f;
        [Min(0.2f)] public float AltezzaParapetto = 0.75f;
        [Min(0.3f)] public float LarghezzaGradini = 0.9f;
        [Min(2)] public int Gradini = 4;
        [Min(0.05f)] public float PassoGradini = 0.13f;
        [Min(1f)] public float LarghezzaLavatoio = 2f;
        [Range(0f, 30f)] public float InclinazioneLavatoio = 12f;
        [Min(1f)] public float AltezzaLavatoio = 2.2f;

        [Header("Colori")]
        public Color Acqua = new(0.16f, 0.34f, 0.36f, 0.6f);
        public Color Sponda = new(0.55f, 0.5f, 0.44f);
        public Color Robbia = new(0.55f, 0.08f, 0.07f, 0.93f);
        public Color Guado = new(0.1f, 0.18f, 0.45f, 0.93f);

        public float LarghezzaDi(string nome)
        {
            foreach (var l in Larghezze)
                if (l.Nome == nome) return l.Larghezza;
            return LarghezzaPredefinita;
        }

        public List<string> Errori()
        {
            var errori = new List<string>();
            if (Fondo >= Superficie) errori.Add("il fondo dei canali deve stare sotto la superficie");
            if (FondoVasca >= SuperficieVasca) errori.Add("il fondo delle vasche deve stare sotto la superficie");
            if (Superficie >= 0f) errori.Add("l'acqua dei canali deve stare sotto il selciato");
            if (Cella > SpessoreSponda) errori.Add("la cella dello scavo deve essere più piccola della sponda, che ne copre i gradini");
            if (MargineScavo + Cella * 0.75f > SpessoreSponda) errori.Add("lo scavo oltre l'acqua deve restare sotto la sponda");
            return errori;
        }
    }
}
