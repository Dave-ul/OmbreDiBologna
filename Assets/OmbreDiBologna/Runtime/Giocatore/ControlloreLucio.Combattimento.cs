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
