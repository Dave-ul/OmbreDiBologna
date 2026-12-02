using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I suggerimenti dei tasti della missione 4: quando una lanterna accesa, una guardia o la salita rendono utile un
    /// attrezzo, l'HUD lo dice una volta sola. Usa la riga dei messaggi di missione che c'è già.
    /// </summary>
    public sealed class SuggerimentiLucio : MonoBehaviour
    {
        const float DistanzaGuardia = 12f;
        const float DistanzaLanterna = 20f;
        const float DistanzaSalita = 45f;
        const float Secondi = 4f;

        [SerializeField] HudLucio hud;
        [SerializeField] AttrezziLucio attrezzi;
        [SerializeField] GestoreMissione gestore;
        [SerializeField] ConfigLanterne lanterne;
        [SerializeField] Vector3 baseAsinelli;

        readonly SuggerimentiAttrezzi visti = new();

        /// <summary>L'ultimo suggerimento mostrato, per le prove.</summary>
        public SuggerimentoAttrezzo Ultimo { get; private set; } = SuggerimentoAttrezzo.Nessuno;
        public int Maschera => visti.Maschera;

        public void Imposta(HudLucio hud, AttrezziLucio attrezzi, GestoreMissione gestore, ConfigLanterne lanterne,
            Vector3 baseAsinelli)
        {
            this.hud = hud;
            this.attrezzi = attrezzi;
            this.gestore = gestore;
            this.lanterne = lanterne;
            this.baseAsinelli = baseAsinelli;
        }

        void Update()
        {
            if (hud == null || attrezzi == null || gestore == null || gestore.Avanzamento?.Missione == null) return;
            if (gestore.Avanzamento.Missione.Id != MissioniDelGioco.IdIlLumeDellAsinelli) return;
            var mostra = visti.Suggerisci(Decidi());
            if (mostra == SuggerimentoAttrezzo.Nessuno) return;
            Ultimo = mostra;
            hud.MostraMessaggioMissione(Testo(mostra), Secondi);
        }

        /// <summary>Il primo bisogno che vale la pena dire, o nessuno.</summary>
        SuggerimentoAttrezzo Decidi()
        {
            var lanterna = LanternaVicina();
            if (lanterna && !visti.Visto(SuggerimentoAttrezzo.Coltelli)) return SuggerimentoAttrezzo.Coltelli;
            if (GuardiaVicina() && !visti.Visto(SuggerimentoAttrezzo.Fumo)) return SuggerimentoAttrezzo.Fumo;
            if (SullaSalita() && !visti.Visto(SuggerimentoAttrezzo.Rampino)) return SuggerimentoAttrezzo.Rampino;
            if (lanterna && attrezzi.Ruota.Scelto != TipoAttrezzo.Coltelli) return SuggerimentoAttrezzo.CambioAttrezzo;
            if (SullaSalita() && attrezzi.Ruota.Scelto != TipoAttrezzo.Rampino) return SuggerimentoAttrezzo.CambioAttrezzo;
            return SuggerimentoAttrezzo.Nessuno;
        }

        bool LanternaVicina()
        {
            if (lanterne == null) return false;
            var piedi = attrezzi.transform.position;
            foreach (var lanterna in LanternaRonda.Attive)
                if (lanterna != null && lanterna.Accesa &&
                    Vector3.Distance(piedi, lanterna.Posizione) <= Mathf.Min(DistanzaLanterna, lanterne.RaggioLuce))
                    return true;
            return false;
        }

        static bool GuardiaVicina()
        {
            var lucio = Object.FindAnyObjectByType<ControlloreLucio>();
            if (lucio == null) return false;
            foreach (var guardia in Guardia.Attive)
                if (guardia != null && !guardia.Abbattuta &&
                    Vector3.Distance(lucio.transform.position, guardia.transform.position) <= DistanzaGuardia)
                    return true;
            return false;
        }

        bool SullaSalita()
        {
            if (gestore.IndiceObiettivo != 4) return false;
            var piedi = attrezzi.transform.position;
            return new Vector2(piedi.x - baseAsinelli.x, piedi.z - baseAsinelli.z).magnitude <= DistanzaSalita;
        }

        static string Testo(SuggerimentoAttrezzo suggerimento) => suggerimento switch
        {
            SuggerimentoAttrezzo.Coltelli => "1 sceglie i coltelli, V li lancia: da lontano spegni la lanterna di ronda.",
            SuggerimentoAttrezzo.Fumo => "2 sceglie il fumo, V lo getta: acceca le guardie che ti stanno addosso.",
            SuggerimentoAttrezzo.Rampino => "3 sceglie il rampino, V lo tira: prendi i bordi della torre e sali.",
            SuggerimentoAttrezzo.CambioAttrezzo => "1, 2 e 3 cambiano attrezzo; V usa quello scelto.",
            _ => "",
        };
    }
}
