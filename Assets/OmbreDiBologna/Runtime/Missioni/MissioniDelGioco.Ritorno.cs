using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La missione 7 "Il ritorno" in due parti, tenuta a parte per non gonfiare <see cref="MissioniDelGioco"/>.
    /// </summary>
    public static partial class MissioniDelGioco
    {
        /// <summary>
        /// Missione 7, parte A di Docs/design.md: 27 maggio 1511, pomeriggio. I Bolognesi hanno riaperto le porte ai Bentivoglio
        /// e la folla abbatte la rocca di Galliera. Nel caos Lucio ascolta chi grida davanti ai ruderi, affronta in duello aperto
        /// il capitano Ferracane tra le macerie, fugge e chiude con Nerina.
        /// </summary>
        public static Missione IlRitornoRocca()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdIlRitornoRocca;
            missione.Titolo = "Il ritorno: la rocca";
            missione.Anno = "1511";
            missione.Data = "27 maggio 1511";
            missione.Giorno = new DataStorica(1511, 5, 27);
            missione.Ora = "pomeriggio";
            missione.OraDelGiorno = 15f;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. La folla davanti alla rocca che il legato ha lasciato.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi la folla alle rovine della rocca di Galliera",
                IdBersaglio = FollaAllaRocca,
                Raggio = 10f,
            });

            // 2. Le voci dei Bolognesi: chi è chiuso nella rocca e perché la abbattono.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Ascolta il capopopolo davanti ai ruderi",
                IdBersaglio = CapopopoloRocca,
                Raggio = 6f,
                IdDialogo = DialogoRitornoRocca,
            });

            // 3. Ferracane non si coglie alle spalle: è un duello aperto, con le parate.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Elimina,
                Descrizione = "Affronta Ferracane in duello aperto tra le rovine",
                IdBersaglio = Ferracane,
            });

            // 4. La fuga: la città è in mano ai Bentivoglio, ma i suoi uomini non perdonano.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi o semina gli uomini rimasti alla rocca",
                IdBersaglio = PuntoFugaRocca,
                Raggio = 10f,
            });

            // 5. Nerina aspetta sul tetto della casa accanto.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina dopo il duello",
                IdBersaglio = Nerina,
                Raggio = 3f,
                IdDialogo = DialogoNerinaRitornoRocca,
            });
            return missione;
        }

        /// <summary>
        /// Missione 7, parte B di Docs/design.md: 30 dicembre 1511, primo pomeriggio. La statua di Giulio II viene tirata giù
        /// dalla facciata di San Petronio davanti alla piazza piena; Lucio sale sui ponteggi e chiude i conti con Torrani, che ha
        /// già cambiato bandiera, poi fugge e parla con Nerina.
        /// </summary>
        public static Missione IlRitornoStatua()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdIlRitornoStatua;
            missione.Titolo = "Il ritorno: la statua";
            missione.Anno = "1511";
            missione.Data = "30 dicembre 1511";
            missione.Giorno = new DataStorica(1511, 12, 30);
            missione.Ora = "primo pomeriggio";
            missione.OraDelGiorno = 13f;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. La piazza piena, davanti a San Petronio.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi la piazza piena davanti a San Petronio",
                IdBersaglio = PiazzaPiena,
                Raggio = 10f,
            });

            // 2. La caduta: a dialogo finito la statua si stacca dalla facciata.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Ascolta,
                Descrizione = "Assisti alla caduta della statua del papa",
                IdBersaglio = CadutaDellaStatua,
                Raggio = 12f,
                IdDialogo = DialogoCadutaStatua,
            });

            // 3. I ponteggi della facciata: si sale fino alla statua.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Sali in cima ai ponteggi della facciata di San Petronio",
                IdBersaglio = CimaDeiPonteggi,
                Raggio = 3f,
                // I ponteggi stanno in verticale: dalla strada sotto la cima non si è saliti.
                DislivelloMassimo = 1f,
            });

            // 4. Torrani, che dopo il banco ha cambiato bandiera, aspetta lassù.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Elimina,
                Descrizione = "Elimina messer Ludovico Torrani sui ponteggi",
                IdBersaglio = TorraniDeiPonteggi,
            });

            // 5. La fuga dalla piazza, tra la folla che non guarda più in alto.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Fuggi,
                Descrizione = "Fuggi dalla piazza",
                IdBersaglio = PuntoFugaStatua,
                Raggio = 10f,
            });

            // 6. Nerina chiude la missione.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina",
                IdBersaglio = Nerina,
                Raggio = 3f,
                IdDialogo = DialogoNerinaRitornoStatua,
            });
            return missione;
        }
    }
}
