using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti e voci delle animazioni delle figure (prompt 9.5): una <see cref="VoceAnimazione"/> per ogni
    /// <see cref="AnimazioneFigura"/>, le due miscele (locomozione e accovacciata) e le soglie dei ritmi e della vetrina.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config animazioni", fileName = "ConfigAnimazioni")]
    public sealed class ConfigAnimazioni : ScriptableObject
    {
        [Header("Stati")]
        public VoceAnimazione[] Voci = VociPredefinite();

        [Header("Miscela locomozione (fermo, camminata, corsa leggera, corsa)")]
        public VoceLocomozione[] Locomozione = LocomozionePredefinita();

        [Header("Miscela accovacciata (ferma, in cammino)")]
        public VoceLocomozione[] Accovacciata = AccovacciataPredefinita();

        [Header("Ritmo del passo")]
        [Tooltip("Sotto questa velocità (m/s) la figura sta ferma.")]
        [Min(0f)] public float SogliaFermo = 0.1f;
        [Tooltip("Ritmo minimo di riproduzione del passo (frazione).")]
        [Min(0.05f)] public float RitmoMinimo = 0.5f;
        [Tooltip("Ritmo massimo di riproduzione del passo (frazione).")]
        [Min(0.05f)] public float RitmoMassimo = 1.8f;
        [Min(0f)] public float SogliaMovimento = 0.1f;

        [Header("Parametri e stati dell'Animator")]
        public string ParametroVelocita = "Velocita";
        public string ParametroRitmo = "Ritmo";
        public string StatoLocomozione = "Locomozione";
        public string StatoAccovacciata = "Accovacciata";

        [Header("Vetrina e soglie")]
        [Min(1)] public int FotogrammiVetrina = 8;
        [Min(64)] public int LatoVetrina = 320;
        [Min(1)] public int FpsGif = 15;
        [Tooltip("Sotto terra ammesso per i piedi (m).")]
        [Min(0f)] public float PenetrazioneMassima = 0.06f;
        [Tooltip("Altezza massima dei piedi da terra in appoggio (m).")]
        [Min(0f)] public float AltezzaPiediMinima = 0.12f;
        [Tooltip("Scivolamento massimo della punta del piede in appoggio (cm per passo), compresi tallone e stacco.")]
        [Min(0f)] public float ScivolamentoMassimo = 18f;
        [Tooltip("Lo stesso accovacciati: il passo di Quaternius striscia e tiene il piede a terra per quasi tutto il ciclo.")]
        [Min(0f)] public float ScivolamentoMassimoAccovacciata = 30f;
        [Min(1)] public int CampioniMisura = 24;

        [Header("Regole in scena")]
        [Tooltip("Per quanto la figura tiene l'ultima animazione di movimento quando la macchina torna aggrappata (s).")]
        [Min(0f)] public float TenutaArrampicata = 0.15f;
        [Tooltip("Altezza di caduta da cui parte l'animazione di atterraggio (m).")]
        [Min(0f)] public float AltezzaMinimaAtterraggio = 1f;
        [Tooltip("Per quanto si vede l'animazione di atterraggio, se Lucio non si muove (s).")]
        [Min(0.01f)] public float DurataAtterraggio = 0.35f;
        [Tooltip("Per quanto si vede il lancio dopo un tiro (s).")]
        [Min(0.01f)] public float DurataLancio = 0.45f;
        [Tooltip("Sotto questa velocità (m/s) Lucio conta fermo per il lancio.")]
        [Min(0f)] public float VelocitaMassimaLancio = 2.2f;

        [Header("Quota della figura in acqua (m, solo figura)")]
        [Tooltip("Scostamento verticale della figura a galla da fermo: nelle clip di Quaternius lo zero è il pelo dell'acqua, quindi vale ConfigAcqua.ProfonditaGalleggiamento.")]
        public float ScostamentoGalleggiamento = 1.35f;
        [Tooltip("Scostamento verticale della figura mentre nuota.")]
        public float ScostamentoNuoto = 1.35f;
        [Tooltip("Scostamento verticale della figura immersa.")]
        public float ScostamentoImmerso = 1.2f;
        [Tooltip("Velocità (m/s) con cui la figura passa da una quota all'altra: va d'accordo con la dissolvenza delle clip.")]
        [Min(0.1f)] public float VelocitaQuota = 5.4f;
        [Tooltip("Sotto questa velocità (m/s) la guardia accecata tossisce invece di camminare.")]
        [Min(0f)] public float SogliaAccecamentoFermo = 0.1f;

        /// <summary>Il parametro del Motion Time di uno stato guidato dal progresso: uno per stato, così chi esce non salta.</summary>
        public string ParametroProgressoDi(AnimazioneFigura quale) => "Progresso" + quale;

        public VoceAnimazione Voce(AnimazioneFigura quale)
        {
            var indice = (int)quale;
            return Voci != null && indice >= 0 && indice < Voci.Length ? Voci[indice] : null;
        }

        public float DissolvenzaIngresso(AnimazioneFigura quale)
        {
            var voce = Voce(quale);
            return voce != null ? Mathf.Max(0f, voce.DissolvenzaIngresso) : 0.15f;
        }

        /// <summary>Configurazione con i valori predefiniti (per i test, senza asset).</summary>
        public static ConfigAnimazioni DaPredefiniti()
        {
            var config = CreateInstance<ConfigAnimazioni>();
            config.Voci = VociPredefinite();
            config.Locomozione = LocomozionePredefinita();
            config.Accovacciata = AccovacciataPredefinita();
            return config;
        }

        static VoceAnimazione V(AnimazioneFigura quale, string clip, bool ciclo, bool progresso, float dissolvenza = 0.15f) =>
            new VoceAnimazione
            {
                NomeStato = quale.ToString(),
                Clip = null,
                InCiclo = ciclo,
                GuidataDalProgresso = progresso,
                DissolvenzaIngresso = dissolvenza,
                Inizio = 0f,
                Fine = 0f,
            };

        /// <summary>Le voci predefinite: lo stato per ogni <see cref="AnimazioneFigura"/>; le clip le assegna il costruttore.</summary>
        public static VoceAnimazione[] VociPredefinite()
        {
            var voci = new VoceAnimazione[Enum.GetValues(typeof(AnimazioneFigura)).Length];
            void Metti(AnimazioneFigura quale, bool ciclo, bool progresso, float dissolvenza = 0.15f) =>
                voci[(int)quale] = V(quale, "", ciclo, progresso, dissolvenza);
            Metti(AnimazioneFigura.Locomozione, true, false, 0.2f);
            Metti(AnimazioneFigura.Accovacciata, true, false, 0.2f);
            Metti(AnimazioneFigura.Salto, false, false, 0.1f);
            Metti(AnimazioneFigura.Volo, true, false, 0.15f);
            Metti(AnimazioneFigura.Atterraggio, false, true, 0.1f);
            Metti(AnimazioneFigura.Appeso, true, false, 0.2f);
            Metti(AnimazioneFigura.SpostamentoAppeso, true, false, 0.15f);
            Metti(AnimazioneFigura.SalitaBordo, false, true, 0.1f);
            Metti(AnimazioneFigura.Pioli, true, false, 0.15f);
            Metti(AnimazioneFigura.Scavalco, false, true, 0.1f);
            Metti(AnimazioneFigura.Scivolata, true, false, 0.1f);
            Metti(AnimazioneFigura.Tuffo, false, true, 0.1f);
            Metti(AnimazioneFigura.Galleggia, true, false, 0.25f);
            Metti(AnimazioneFigura.Nuoto, true, false, 0.25f);
            Metti(AnimazioneFigura.AttaccoPugnale, false, true, 0.08f);
            Metti(AnimazioneFigura.AttaccoSpada, false, true, 0.08f);
            Metti(AnimazioneFigura.InGuardia, true, false, 0.15f);
            Metti(AnimazioneFigura.Parata, false, true, 0.08f);
            Metti(AnimazioneFigura.Schivata, false, true, 0.08f);
            Metti(AnimazioneFigura.Colpito, false, true, 0.08f);
            Metti(AnimazioneFigura.Sbilanciata, false, true, 0.1f);
            Metti(AnimazioneFigura.CadutaIndietro, false, false, 0.1f);
            Metti(AnimazioneFigura.FurtivoColpo, false, true, 0.1f);
            Metti(AnimazioneFigura.FurtivoPiombata, false, true, 0.08f);
            Metti(AnimazioneFigura.FurtivoVittima, false, true, 0.1f);
            Metti(AnimazioneFigura.Lancio, false, true, 0.08f);
            Metti(AnimazioneFigura.Corda, true, false, 0.15f);
            Metti(AnimazioneFigura.Chinarsi, false, true, 0.15f);
            Metti(AnimazioneFigura.Parla, true, false, 0.25f);
            Metti(AnimazioneFigura.Racconta, true, false, 0.25f);
            Metti(AnimazioneFigura.Tosse, true, false, 0.2f);
            Metti(AnimazioneFigura.Seduto, true, false, 0.25f);
            Metti(AnimazioneFigura.BracciaConserte, true, false, 0.25f);
            return voci;
        }

        public static VoceLocomozione[] LocomozionePredefinita() => new[]
        {
            new VoceLocomozione { NomeStato = "Fermo", VelocitaNaturale = 0f },
            new VoceLocomozione { NomeStato = "Camminata", VelocitaNaturale = 1.4f },
            new VoceLocomozione { NomeStato = "CorsaLeggera", VelocitaNaturale = 3.2f },
            new VoceLocomozione { NomeStato = "Corsa", VelocitaNaturale = 6.5f },
        };

        public static VoceLocomozione[] AccovacciataPredefinita() => new[]
        {
            new VoceLocomozione { NomeStato = "Fermo", VelocitaNaturale = 0f },
            new VoceLocomozione { NomeStato = "Cammino", VelocitaNaturale = 1.2f },
        };
    }
}
