using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti della notorietà: punti per reato e soglie dei livelli, chi fa da testimone, quante guardie lo cercano a ogni livello,
    /// quanto dura la fuga, bandi e cantastorie che la abbassano.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config notorietà", fileName = "ConfigNotorieta")]
    public sealed class ConfigNotorieta : ScriptableObject
    {
        [Header("Punti e livelli")]
        [Min(1f)] public float Massimo = 100f;
        [Tooltip("Punti a cui si sale di livello, in ordine: sconosciuto, notato, ricercato, famigerato.")]
        public float[] Soglie = { 25f, 50f, 80f };

        [Header("Reati (punti)")]
        [Tooltip("Una guardia lo scopre e gli dà la caccia: una volta per caccia.")]
        [Min(0f)] public float PuntiAvvistato = 15f;
        [Tooltip("Visto lanciare un sasso: le monete non sono un reato.")]
        [Min(0f)] public float PuntiLancio = 8f;
        [Min(0f)] public float PuntiTaglioPanni = 12f;
        [Tooltip("Visto strappare un bando: invece di calare, la notorietà sale.")]
        [Min(0f)] public float PuntiStrappoBando = 6f;
        [Tooltip("Per il combattimento del 4.1.")]
        [Min(0f)] public float PuntiAggressione = 25f;
        [Min(0f)] public float PuntiUccisione = 40f;
        [Tooltip("Una guardia è testimone se lo vede almeno così (visibilità da 0 a 1, nascondigli compresi).")]
        [Range(0f, 1f)] public float VisibilitaTestimone = 0.25f;

        [Header("Caccia")]
        [Tooltip("Guardie chiamate oltre a quella che lo caccia, per livello di notorietà.")]
        public int[] RinforziPerLivello = { 0, 1, 2, 3 };
        [Tooltip("Si chiamano solo le guardie entro tanto dall'ultimo avvistamento, in pianta (m).")]
        [Min(0f)] public float RaggioRinforzi = 60f;
        [Tooltip("Secondi fuori dalla vista delle guardie in caccia perché la fuga riesca e la caccia si chiuda.")]
        [Min(0f)] public float TempoFuga = 10f;

        [Header("Bandi")]
        [Tooltip("Un bando strappato senza testimoni toglie tanti punti; si affigge un bando per ogni strappo che serve ad arrivare a zero.")]
        [Min(0.1f)] public float RiduzioneBando = 15f;
        [Tooltip("Da quanto lontano si strappa un bando, in pianta dal foglio ai piedi (m).")]
        [Min(0f)] public float DistanzaBando = 1.3f;
        [Tooltip("I piedi di Lucio stanno al massimo tanto sotto il foglio (m).")]
        [Min(0f)] public float SottoIlBando = 2.2f;

        [Header("Cantastorie")]
        [Min(0f)] public float RiduzioneCantastorie = 50f;
        [Tooltip("In soldi bolognesi (20 soldi una lira).")]
        [Min(0)] public int CostoCantastorie = 12;
        [Min(0f)] public float DistanzaCantastorie = 2f;
        [Tooltip("Secondi che canta dopo essere stato pagato; intanto non prende altri soldi.")]
        [Min(0f)] public float DurataCanto = 6f;
        [Tooltip("Gradi di cui alza e abbassa il braccio mentre canta, e quante volte al secondo.")]
        [Range(0f, 180f)] public float AmpiezzaGesto = 70f;
        [Min(0f)] public float GestiAlSecondo = 0.8f;
        [Tooltip("Soldi nella borsa di Lucio a inizio partita.")]
        [Min(0)] public int SoldiIniziali = 30;

        public float Punti(Reato reato) => reato switch
        {
            Reato.Avvistato => PuntiAvvistato,
            Reato.Lancio => PuntiLancio,
            Reato.TaglioPanni => PuntiTaglioPanni,
            Reato.StrappoBando => PuntiStrappoBando,
            Reato.Aggressione => PuntiAggressione,
            Reato.Uccisione => PuntiUccisione,
            _ => 0f,
        };
    }
}
