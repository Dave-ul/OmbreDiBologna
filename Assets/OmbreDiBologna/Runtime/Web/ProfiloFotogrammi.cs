using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// La prova profilo: raccoglie i fotogrammi di un secondo (fps, millisecondi, tempi CPU e GPU di
    /// FrameTimingManager, la stima sincrona quando i tempi GPU non ci sono, e i contatori di rendering e memoria), ne fa
    /// la riga TSV, e tiene i totali della prova per il riepilogo con medie e massimi. I tempi che Unity non dà restano
    /// NaN e si scrivono <c>nd</c>.
    /// </summary>
    public sealed class ProfiloFotogrammi
    {
        public static readonly string IntestazioneTsv =
            string.Join(RigaContatori.SeparatoreTsv, new[] { "t", "fps", "ms", "cpuMs", "gpuMs", "gpuSyncMs" }) +
            RigaContatori.SeparatoreTsv + RigaContatori.IntestazioneTsv();

        readonly FinestraFotogrammi secondo = new();
        readonly FinestraFotogrammi totale = new();
        readonly FinestraContatori contatoriSecondo = new();
        readonly FinestraContatori contatoriTotale = new();

        double cpuSomma;
        int cpuCampioni;
        double gpuSomma;
        int gpuCampioni;
        double gpuSyncSomma;
        int gpuSyncCampioni;
        double cpuSommaTotale;
        int cpuCampioniTotali;
        double gpuSommaTotale;
        int gpuCampioniTotali;
        double gpuSyncSommaTotale;
        int gpuSyncCampioniTotali;

        /// <summary>I secondi misurati nel secondo in corso.</summary>
        public double Secondi => secondo.Secondi;

        /// <summary>I secondi misurati dall'inizio della prova.</summary>
        public double SecondiTotali => totale.Secondi;

        /// <summary>Vero quando il secondo in corso ha almeno un secondo di fotogrammi.</summary>
        public bool SecondoCompleto => secondo.Secondi >= 1.0;

        /// <summary>
        /// Il fotogramma appena passato: durata, tempi CPU e GPU (NaN se non disponibili), la stima del tempo GPU fatta
        /// aspettando il disegno con una lettura sincrona (NaN se non serve o non c'è) e i contatori.
        /// </summary>
        public void Aggiungi(float deltaSecondi, double cpuMs, double gpuMs, IReadOnlyList<double> contatori,
            double gpuSyncMs = double.NaN)
        {
            secondo.Aggiungi(deltaSecondi);
            totale.Aggiungi(deltaSecondi);
            if (Numero.Valido(cpuMs))
            {
                cpuSomma += cpuMs;
                cpuCampioni++;
                cpuSommaTotale += cpuMs;
                cpuCampioniTotali++;
            }
            if (Numero.Valido(gpuMs))
            {
                gpuSomma += gpuMs;
                gpuCampioni++;
                gpuSommaTotale += gpuMs;
                gpuCampioniTotali++;
            }
            if (Numero.Valido(gpuSyncMs))
            {
                gpuSyncSomma += gpuSyncMs;
                gpuSyncCampioni++;
                gpuSyncSommaTotale += gpuSyncMs;
                gpuSyncCampioniTotali++;
            }
            contatoriSecondo.Aggiungi(contatori);
            contatoriTotale.Aggiungi(contatori);
        }

        /// <summary>La riga TSV del secondo concluso, con i contatori del secondo; non svuota (lo fa <see cref="SvuotaSecondo"/>).</summary>
        public string RigaSecondo(float secondi)
        {
            var campi = new List<string>
            {
                Numero.Testo(secondi, 1),
                Numero.Testo(secondo.FpsMedio, 1),
                Numero.Testo(MillisecondiMedi, 1),
                Numero.Testo(Media(cpuSomma, cpuCampioni), 1),
                Numero.Testo(Media(gpuSomma, gpuCampioni), 1),
                Numero.Testo(Media(gpuSyncSomma, gpuSyncCampioni), 1),
            };
            return string.Join(RigaContatori.SeparatoreTsv, campi) + RigaContatori.SeparatoreTsv +
                   RigaContatori.Tsv(contatoriSecondo);
        }

        public void SvuotaSecondo()
        {
            secondo.Svuota();
            contatoriSecondo.Svuota();
            cpuSomma = 0.0;
            cpuCampioni = 0;
            gpuSomma = 0.0;
            gpuCampioni = 0;
            gpuSyncSomma = 0.0;
            gpuSyncCampioni = 0;
        }

        /// <summary>Il massimo di un contatore su tutta la prova; NaN se non se ne è letto nessuno.</summary>
        public double MassimoContatore(ContatoreProfilo contatore) => contatoriTotale.Massimo(contatore);

        /// <summary>Il riepilogo della prova: medie di fps, millisecondi, tempi e contatori, e i massimi dove servono.</summary>
        public string Riepilogo()
        {
            var medie = $"medie: fps={Numero.Testo(ConFotogrammi(totale.FpsMedio), 1)}" +
                        $" ms={Numero.Testo(MillisecondiMediTotali, 1)}" +
                        $" fpsMin={Numero.Testo(ConFotogrammi(totale.FpsMinimo), 1)}" +
                        $" msMax={Numero.Testo(ConFotogrammi(totale.MillisecondiPeggiore), 1)}" +
                        $" cpuMs={Numero.Testo(Media(cpuSommaTotale, cpuCampioniTotali), 1)}" +
                        $" gpuMs={Numero.Testo(Media(gpuSommaTotale, gpuCampioniTotali), 1)}";
            if (gpuSyncCampioniTotali > 0)
                medie += $" gpuSyncMs={Numero.Testo(Media(gpuSyncSommaTotale, gpuSyncCampioniTotali), 1)}";
            return medie + " | " + RigaContatori.Riga(contatoriTotale, massimi: true);
        }

        /// <summary>Il millisecondo medio del fotogramma: i secondi misurati fratto i fotogrammi.</summary>
        double MillisecondiMedi => ConFotogrammi(secondo.Secondi > 0.0
            ? 1000.0 * secondo.Secondi / secondo.Fotogrammi
            : double.NaN);

        double MillisecondiMediTotali => ConFotogrammi(totale.Secondi > 0.0
            ? 1000.0 * totale.Secondi / totale.Fotogrammi
            : double.NaN);

        /// <summary>La finestra vuota dà zero: per il riepilogo quello è <c>nd</c>, non zero fps.</summary>
        double ConFotogrammi(double valore) => totale.Fotogrammi > 0 ? valore : double.NaN;

        static double Media(double somma, int campioni) => campioni > 0 ? somma / campioni : double.NaN;
    }
}
