using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Gli attrezzi della ruota: i coltelli da lancio, le bombe di fumo e la corda con il rampino.</summary>
    public enum TipoAttrezzo { Coltelli, Fumo, Rampino }

    /// <summary>I tre tipi nell'ordine della ruota e delle ricariche dal mercante.</summary>
    public static class TipiAttrezzo
    {
        public static readonly TipoAttrezzo[] Tutti = { TipoAttrezzo.Coltelli, TipoAttrezzo.Fumo, TipoAttrezzo.Rampino };
    }

    /// <summary>Scorta e prezzo di un tipo: quanti se ne hanno all'inizio, quanti al massimo, ogni quanto si può usare e quanto costa uno.</summary>
    [Serializable]
    public struct ParametriAttrezzo
    {
        [Min(0)] public int Iniziali;
        [Tooltip("Scorta massima; la ricarica dal mercante non la supera.")]
        [Min(0)] public int Massimi;
        [Tooltip("Secondi minimi tra due usi dello stesso tipo.")]
        [Min(0f)] public float IntervalloUso;
        [Tooltip("Soldi bolognesi per un pezzo dal mercante.")]
        [Min(0)] public int PrezzoUnita;
    }

    /// <summary>Come vola un coltello da lancio e quanto fa male.</summary>
    [Serializable]
    public struct ParametriColtello
    {
        [Tooltip("Velocità iniziale (m/s).")]
        [Min(0.1f)] public float Velocita;
        [Min(0f)] public float Gravita;
        [Tooltip("Oltre questa distanza il lancio non conta più (m).")]
        [Min(0f)] public float PortataMassima;
        [Tooltip("Salute tolta alla guardia colpita.")]
        [Min(0f)] public float Danno;
        [Tooltip("Raggio entro cui il segmento del volo tocca il corpo (m).")]
        [Min(0.01f)] public float RaggioColpo;
        [Tooltip("Secondi in cui il coltello resta conficcato prima di sparire.")]
        [Min(0.1f)] public float DurataConficcato;
        [Tooltip("Oltre la portata cade ancora per tanto prima di sparire (s).")]
        [Min(0.1f)] public float DurataCaduta;
    }

    /// <summary>La bomba di fumo: quanto è grande la nube, quanto dura e quanto acceca dopo che se n'è usciti.</summary>
    [Serializable]
    public struct ParametriFumo
    {
        [Tooltip("Raggio della nube (m).")]
        [Min(0.1f)] public float Raggio;
        [Tooltip("Secondi di vita della nube.")]
        [Min(0.1f)] public float Durata;
        [Tooltip("Secondi in cui la guardia resta accecata dopo essere uscita dalla nube (s).")]
        [Min(0f)] public float AccecamentoResiduo;
        [Tooltip("Velocità con cui la bomba parte verso la mira (m/s).")]
        [Min(0.1f)] public float Velocita;
        [Tooltip("Gradi sopra l'orizzonte del lancio della bomba.")]
        [Range(-90f, 90f)] public float Alzo;
        [Min(0f)] public float Gravita;
        [Tooltip("Il tonfo della bomba si sente fin qui, senza muri in mezzo (m).")]
        [Min(0f)] public float RaggioRumore;
        [Tooltip("Beccheggio della telecamera a cui la bomba ha l'alzo dei parametri: abbassandola il tiro sale.")]
        public float BeccheggioNeutro;
        [Range(-90f, 90f)] public float AlzoMinimo;
        [Range(-90f, 90f)] public float AlzoMassimo;
    }

    /// <summary>La corda con il rampino: fin dove si aggancia e quanto in fretta tira su Lucio.</summary>
    [Serializable]
    public struct ParametriRampino
    {
        [Tooltip("Distanza massima dell'appiglio (m).")]
        [Min(0.1f)] public float Portata;
        [Tooltip("Scarto massimo tra la mira della telecamera e l'appiglio (gradi).")]
        [Range(0f, 90f)] public float AngoloMiraMassimo;
        [Tooltip("Velocità di salita, più alta dei passi dell'arrampicata (m/s).")]
        [Min(0.1f)] public float VelocitaSalita;
        [Tooltip("Quanto il bordo deve stare sopra le mani perché valga la pena (m).")]
        [Min(0f)] public float AltezzaMinima;
    }

    /// <summary>Costanti degli attrezzi: scorte, intervalli e prezzi, il volo del coltello, la nube di fumo e il rampino.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config attrezzi", fileName = "ConfigAttrezzi")]
    public sealed class ConfigAttrezzi : ScriptableObject
    {
        [Header("Scorte e mercante")]
        [Tooltip("Coltelli da lancio: quattro in borsa, otto al massimo.")]
        public ParametriAttrezzo Coltelli = new() { Iniziali = 4, Massimi = 8, IntervalloUso = 0.35f, PrezzoUnita = 5 };
        [Tooltip("Bombe di fumo: due in borsa, quattro al massimo.")]
        public ParametriAttrezzo Fumo = new() { Iniziali = 2, Massimi = 4, IntervalloUso = 1.5f, PrezzoUnita = 14 };
        [Tooltip("Rampino: tre tiri di corda, sei al massimo.")]
        public ParametriAttrezzo Rampino = new() { Iniziali = 3, Massimi = 6, IntervalloUso = 2f, PrezzoUnita = 9 };

        [Header("Coltello da lancio")]
        public ParametriColtello Coltello = new()
        {
            Velocita = 18f, Gravita = 9.81f, PortataMassima = 20f, Danno = 30f, RaggioColpo = 0.35f,
            DurataConficcato = 10f, DurataCaduta = 1.5f,
        };

        [Header("Bomba di fumo")]
        public ParametriFumo Nube = new()
        {
            Raggio = 4f, Durata = 8f, AccecamentoResiduo = 3f, Velocita = 7f, Alzo = 40f, Gravita = 9.81f, RaggioRumore = 9f,
            BeccheggioNeutro = 15f, AlzoMinimo = 5f, AlzoMassimo = 60f,
        };

        [Header("Corda con rampino")]
        public ParametriRampino Corda = new()
        {
            Portata = 15f, AngoloMiraMassimo = 35f, VelocitaSalita = 6f, AltezzaMinima = 2f,
        };

        [Header("Lancio e mercante")]
        [Tooltip("Da dove partono coltello e bomba, sopra i piedi di Lucio (m).")]
        [Min(0f)] public float AltezzaLancio = 1.5f;
        [Tooltip("E quanto davanti a lui (m).")]
        [Min(0f)] public float AvantiLancio = 0.4f;
        [Tooltip("Distanza in pianta a cui il mercante si può pagare (m).")]
        [Min(0f)] public float DistanzaMercante = 2f;

        public ParametriAttrezzo Parametri(TipoAttrezzo tipo) => tipo switch
        {
            TipoAttrezzo.Fumo => Fumo,
            TipoAttrezzo.Rampino => Rampino,
            _ => Coltelli,
        };
    }
}
