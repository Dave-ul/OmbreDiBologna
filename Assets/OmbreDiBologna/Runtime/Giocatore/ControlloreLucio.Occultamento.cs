using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Occultamento di Lucio, calcolato alla fine di ogni fotogramma con le <see cref="RegoleOccultamento"/>: conta i popolani
    /// vicini, cerca il nascondiglio che contiene il busto e legge acqua e movimento. In mezzo a un gruppo la camminata va al passo
    /// dei popolani (dal fotogramma dopo), così camminando piano resta confuso. Chi combatte non si nasconde. Senza
    /// configurazione vale solo l'acqua.
    /// </summary>
    public sealed partial class ControlloreLucio
    {
        [SerializeField] ConfigOccultamento configOccultamento;

        float limiteCamminata;

        public Copertura Copertura { get; private set; }
        /// <summary>Le guardie non lo vedono.</summary>
        public bool Nascosto => Copertura != Copertura.Nessuna;
        public int PopolaniVicini { get; private set; }

        public void ImpostaOccultamento(ConfigOccultamento config) => configOccultamento = config;

        void AggiornaOccultamento()
        {
            if (configOccultamento == null)
            {
                Copertura = nuoto.Nascosta ? Copertura.Acqua : Copertura.Nessuna;
                return;
            }
            var piedi = transform.position;
            PopolaniVicini = ContaPopolani(piedi, out var velocitaMedia);
            limiteCamminata = RegoleOccultamento.PassoInGruppo(PopolaniVicini, velocitaMedia, configOccultamento);
            var situazione = new SituazioneLucio
            {
                ATerra = ATerra,
                Movimento = motore.Stato,
                Velocita = Orizzontale(motore.Velocita).magnitude,
                InAcqua = nuoto.Attivo,
                Immerso = nuoto.Immersa,
                AcquaCopre = nuoto.AcquaCopre,
                Nascondiglio = Nascondiglio.Cerca(piedi + Vector3.up * (AltezzaCorpo * 0.5f)),
                PopolaniVicini = PopolaniVicini,
                Combatte = combatte,
            };
            Copertura = RegoleOccultamento.Calcola(situazione, configOccultamento);
        }

        int ContaPopolani(Vector3 piedi, out float velocitaMedia)
        {
            var vicini = 0;
            var somma = 0f;
            foreach (var popolano in Popolano.Attivi)
            {
                if (!RegoleOccultamento.Vicino(piedi, popolano.transform.position, configOccultamento)) continue;
                vicini++;
                somma += Orizzontale(popolano.Velocita).magnitude;
            }
            velocitaMedia = vicini > 0 ? somma / vicini : 0f;
            return vicini;
        }
    }
}
