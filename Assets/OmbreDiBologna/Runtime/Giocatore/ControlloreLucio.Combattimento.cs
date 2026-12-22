using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il corpo di Lucio nel combattimento: nelle azioni che lo impegnano non cammina (gravità e frenata, senza comandi),
    /// nella schivata scatta alla velocità data al posto dei comandi. I colpi tolgono salute e, finita la salute, Lucio
    /// torna alla partenza con la salute piena (una sconfitta). Chi combatte non si nasconde.
    /// </summary>
    public sealed partial class ControlloreLucio
    {
        Vector3 velocitaSchivata;
        float schivataRimasta;
        bool impegnato;
        bool combatte;

        /// <summary>Volte che la salute è finita, per cadute o colpi, e Lucio è tornato alla partenza.</summary>
        public int Sconfitte { get; private set; }
        public float SaluteMassima => salute.Massima;
        public bool InSchivata => schivataRimasta > 0f;
        /// <summary>Direzione orizzontale unitaria della schivata in corso; zero se non sta schivando.</summary>
        public Vector3 DirezioneSchivata
        {
            get
            {
                if (schivataRimasta <= 0f) return Vector3.zero;
                var orizzontale = new Vector3(velocitaSchivata.x, 0f, velocitaSchivata.z);
                return orizzontale.sqrMagnitude > 0f ? orizzontale.normalized : Vector3.zero;
            }
        }
        /// <summary>Mentre afferra una vittima: il corpo lo muove <see cref="CombattimentoLucio"/>.</summary>
        public bool InAttaccoFurtivo { get; private set; }
        /// <summary>In aria e in discesa, né appeso, né in parkour, né in acqua: si può piombare su chi sta sotto.</summary>
        public bool InCaduta => !corpo.isGrounded && !arrampicata.Appeso && !parkour.Attiva && !nuoto.Attivo &&
                                motore.Velocita.y < 0f;

        /// <summary>Comincia un attacco silenzioso: il CharacterController si spegne e la caduta in corso non conta più.</summary>
        public void IniziaFurtivo()
        {
            InAttaccoFurtivo = true;
            caduta.Interrompi();
            corpo.enabled = false;
        }

        /// <summary>Porta Lucio dove dice l'animazione, fermo e girato come la vittima.</summary>
        public void PortaA(Vector3 piedi, float imbardata)
        {
            // Lo spostamento non è una caduta: senza interromperla, un salto da un tetto al suolo conterebbe il dislivello
            // come caduta all'atterraggio (e un teletrasporto da 16 m ammazzerebbe Lucio).
            caduta.Interrompi();
            // Un teletrasporto non può lasciare la macchina dell'arrampicata agganciata: al fotogramma dopo riporterebbe
            // il corpo sulla presa, lontano da dove lo si è messo.
            arrampicata.Interrompi();
            // Il CharacterController ha una posizione sua: spostare il transform con il corpo acceso non lo sposta, e al
            // primo Move torna dov'era. Si spegne per un istante, come fa TornaAllaPartenza. Il corpo però era spento
            // anche mentre si era appesi (lo spegne ProvaAdAggrapparti): dopo il teletrasporto va riacceso, o Lucio resta
            // sospeso in aria. Durante l'attacco silenzioso resta spento apposta.
            var corpoAcceso = !InAttaccoFurtivo;
            corpo.enabled = false;
            transform.SetPositionAndRotation(piedi, Quaternion.Euler(0f, imbardata, 0f));
            corpo.enabled = corpoAcceso;
            motore.Riprendi(Vector3.zero, imbardata);
        }

        /// <summary>Finito l'attacco silenzioso: il CharacterController torna a muovere Lucio, da fermo.</summary>
        public void FineFurtivo()
        {
            corpo.enabled = true;
            caduta.Interrompi();
            motore.Riprendi(Vector3.zero, motore.Imbardata);
            InAttaccoFurtivo = false;
        }

        public void ImpostaCombattimento(bool impegnato, bool combatte)
        {
            this.impegnato = impegnato;
            this.combatte = combatte;
        }

        /// <summary>Scatta nella direzione data (solo la parte orizzontale) per la durata data.</summary>
        public void Schiva(Vector3 velocita, float durata)
        {
            velocitaSchivata = new Vector3(velocita.x, 0f, velocita.z);
            schivataRimasta = Mathf.Max(0f, durata);
        }

        /// <summary>Si gira di scatto verso l'imbardata data, senza aspettare la velocità di rotazione.</summary>
        public void Gira(float imbardata)
        {
            motore.Riprendi(motore.Velocita, imbardata);
            transform.rotation = Quaternion.Euler(0f, imbardata, 0f);
        }

        /// <summary>Toglie salute; se la finisce, Lucio torna alla partenza con la salute piena.</summary>
        public void Ferisci(float danno)
        {
            salute.Subisci(danno);
            if (salute.Esaurita) Sconfiggi();
        }

        void Sconfiggi()
        {
            salute.Ripristina();
            Sconfitte++;
            schivataRimasta = 0f;
            TornaAllaPartenza();
        }

        /// <summary>
        /// Muove il corpo mentre è impegnato o schiva, senza leggere i comandi; falso se non c'è niente di speciale da fare
        /// e tocca alla corsa libera.
        /// </summary>
        bool MuoviInCombattimento(float dt)
        {
            if (!InSchivata && !impegnato) return false;
            var velocita = motore.Aggiorna(new IngressoMovimento(), LeggiContatti(), dt);
            if (InSchivata) velocita = AggiornaSchivata(velocita, dt);
            corpo.Move(velocita * dt);
            transform.rotation = Quaternion.Euler(0f, motore.Imbardata, 0f);
            return true;
        }

        /// <summary>Sostituisce la parte orizzontale con quella della schivata; finita, il motore riparte da fermo.</summary>
        Vector3 AggiornaSchivata(Vector3 velocita, float dt)
        {
            schivataRimasta = Mathf.Max(0f, schivataRimasta - dt);
            if (schivataRimasta > 0f) return new Vector3(velocitaSchivata.x, velocita.y, velocitaSchivata.z);
            motore.Riprendi(new Vector3(0f, velocita.y, 0f), motore.Imbardata);
            return new Vector3(0f, velocita.y, 0f);
        }
    }
}
