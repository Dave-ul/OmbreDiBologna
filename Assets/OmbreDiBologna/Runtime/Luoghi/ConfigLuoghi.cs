using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Misure dei luoghi principali che i dati non danno. Le basi vengono da Dati/luoghi-1506.tsv; qui le parti, in metri di
    /// gioco: le altezze sono vere come quelle delle case, le misure in pianta delle parti grandi seguono la base del luogo.
    /// Dove non c'è una fonte il valore è una stima, ed è detto.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config luoghi", fileName = "ConfigLuoghi")]
    public sealed class ConfigLuoghi : ScriptableObject
    {
        [Header("Colori")]
        public Color Mattone = new(0.6f, 0.32f, 0.21f);
        public Color MattoneGrezzo = new(0.55f, 0.3f, 0.22f);
        public Color Marmo = new(0.86f, 0.82f, 0.74f);
        public Color Bronzo = new(0.36f, 0.27f, 0.16f);
        public Color Intonaco = new(0.78f, 0.58f, 0.38f);
        public Color Macerie = new(0.5f, 0.38f, 0.3f);
        public Color Tela = new(0.74f, 0.66f, 0.5f);
        public Color TelaRossa = new(0.6f, 0.2f, 0.14f);

        [Header("Appigli su facciate e torri")]
        [Min(0.5f)] public float PassoAppigli = 2.4f;
        [Min(0.5f)] public float PrimoAppiglio = 2.4f;
        [Min(0f)] public float MargineAppigli = 0.6f;

        [Header("Merli")]
        [Min(0.4f)] public float PassoMerli = 1.7f;
        [Min(0.2f)] public float LarghezzaMerlo = 0.9f;
        [Min(0.2f)] public float AltezzaMerli = 1.2f;
        [Min(0.1f)] public float SpessoreMerli = 0.5f;

        [Header("San Petronio (WP-Petronio)")]
        [Tooltip("Nel 1469 la chiesa era finita fino alla quinta campata, con il coro provvisorio.")]
        [Min(1)] public int CampateCostruite = 5;
        [Tooltip("Metri reali di una campata: stima dall'altare a circa 75 m dalla porta, nella quarta campata.")]
        [Min(5f)] public float CampataReale = 18.7f;
        [Tooltip("Parte della larghezza occupata dalla navata centrale; il resto sono navatelle e cappelle (stima).")]
        [Range(0.2f, 0.6f)] public float QuotaNavata = 0.34f;
        [Range(0.2f, 1f)] public float AltezzaNavatelle = 0.62f;
        [Range(0.1f, 1f)] public float AltezzaCappelle = 0.4f;
        [Tooltip("Basamento in marmo della facciata (stima); sopra il mattone è grezzo.")]
        [Min(1f)] public float AltezzaBasamento = 7f;
        [Min(1f)] public float LarghezzaPortaMagna = 5f;
        [Min(2f)] public float AltezzaPortaMagna = 9.5f;
        [Tooltip("Statua di Giulio II nella nicchia sopra la Porta Magna: quota della base e altezza della figura seduta (stime).")]
        [Min(2f)] public float QuotaStatua = 12f;
        [Min(1f)] public float AltezzaStatua = 3.2f;

        [Header("Palazzi")]
        [Tooltip("Portico del Podestà (1484) e di San Giacomo (1477-1481): profondità, altezza, passo degli archi (stime).")]
        [Min(1f)] public float ProfonditaPortico = 4f;
        [Min(2.66f)] public float AltezzaPortico = 7f;
        [Min(1f)] public float PassoArchi = 4f;
        [Min(0.3f)] public float LatoPilastro = 0.8f;
        [Tooltip("Voltone del Podestà sotto la torre dell'Arengo: altezza della volta (stima).")]
        [Min(3f)] public float AltezzaVoltone = 9f;

        [Header("Due Torri")]
        [Tooltip("Rocchetta del 1488 attorno alla base dell'Asinelli (SM-DueTorri): profondità e altezza stimate.")]
        [Min(1f)] public float ProfonditaRocchetta = 3f;
        [Min(2f)] public float AltezzaRocchetta = 4.5f;
        [Tooltip("Cupoletta rifatta sulla cima dopo il 1505, senza le colonne di prima (INGV): misure stimate.")]
        [Min(1f)] public float LatoCupoletta = 2.2f;
        [Min(1f)] public float AltezzaCupoletta = 1.6f;
        [Tooltip("Fuori piombo della Garisenda e azimut verso cui pende: est-sud-est (WP-Garisenda).")]
        [Min(0f)] public float StrapiomboGarisenda = 3.22f;
        public float AzimutPendenzaGarisenda = 112f;

        [Header("Palazzo Bentivoglio (WP-Palazzo)")]
        [Min(1)] public int Cortili = 5;
        [Tooltip("Spessore in pianta delle ali attorno ai cortili (stima).")]
        [Min(2f)] public float SpessoreAli = 4f;
        [Tooltip("Parte della profondità occupata dal giardino sul retro (stima).")]
        [Range(0f, 0.5f)] public float QuotaGiardino = 0.2f;
        [Tooltip("La torre di 160 piedi (circa 60 m) abbassata di circa due terzi dopo il terremoto del 1505 (INGV).")]
        [Min(5f)] public float AltezzaTorreBentivoglio = 20f;
        [Min(3f)] public float LatoTorreBentivoglio = 7f;
        [Min(0)] public int CumuliGuasto = 70;
        [Min(0.5f)] public float AltezzaMacerie = 2.6f;
        public int SemeMacerie = 1507;

        [Header("Rocca di Galliera (SB-Galliera: fossato e otto torrioni; misure stimate)")]
        [Min(2f)] public float LatoTorrioni = 8f;
        [Min(4f)] public float AltezzaTorrioni = 18f;
        [Min(0.5f)] public float SpessoreCortina = 2.5f;
        [Tooltip("Il fossato non è scavato nel suolo (che non cambia con gli anni): un muretto di controscarpa ne segna il bordo.")]
        [Min(0f)] public float LarghezzaFossato = 6f;
        [Min(0)] public int CumuliRovine = 45;

        [Header("Mercato di Mezzo (WP-Mercato)")]
        [Tooltip("Strada della pianta lungo cui stanno banchi e tende.")]
        public string ViaMercato = "Via Francesco Rizzoli";
        public string FonteMercato = "WP-Mercato";
        [Min(1f)] public float PassoBanchi = 3.5f;
        [Min(0f)] public float MargineBanchi = 3f;
        [Min(0.5f)] public float LarghezzaBanco = 2f;
        [Min(0.3f)] public float ProfonditaBanco = 0.9f;
        [Min(0.5f)] public float AltezzaBanco = 0.9f;
        [Tooltip("Quota del bordo della tenda sopra il banco: è una sommità da cui salire.")]
        [Min(1.5f)] public float AltezzaTenda = 2.4f;
    }
}
