using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La missione 8, l'epilogo, tenuta a parte come le due parti del ritorno.
    /// </summary>
    public static partial class MissioniDelGioco
    {
        public const string IdEpilogo = "l-epilogo";
        /// <summary>Il bersaglio dell'ultimo obiettivo: il passo B lo sposta alla porta o lo lascia sui tetti dei tintori.</summary>
        public const string Destino = "destino";

        /// <summary>
        /// L'epilogo di Docs/design.md: 13 giugno 1512, sera, alle vasche dei tintori sul Canale delle Moline, dove Nerina
        /// aspettava la prima notte. I Francesi si ritirano dopo Ravenna, i Bentivoglio ripartono per Ferrara e il duca di
        /// Urbino riprende Bologna per la Chiesa: Lucio parla con Nerina e sceglie se partire con i fratelli o restare.
        /// </summary>
        public static Missione Epilogo()
        {
            var missione = ScriptableObject.CreateInstance<Missione>();
            missione.Id = IdEpilogo;
            missione.Titolo = "L'epilogo";
            missione.Anno = "1512";
            missione.Data = "13 giugno 1512";
            missione.Giorno = new DataStorica(1512, 6, 13);
            missione.Ora = "sera";
            missione.OraDelGiorno = 20f;
            // La città passa di mano senza che Lucio debba correre: la fuga di un epilogo non chiama tutti in caccia.
            missione.InseguimentoAlFuggi = false;

            missione.Fallimenti.Add(CondizioneFallimento.LucioSconfitto);

            // 1. Le vasche dei tintori, la casa di Nerina dalla prima notte.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi le vasche dei tintori sul Canale delle Moline",
                IdBersaglio = VascheTintori,
                Raggio = 8f,
            });

            // 2. Nerina ha tenuto il conto: il dialogo cambia col giudizio, il passo B sceglie il file.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Parla,
                Descrizione = "Parla con Nerina",
                IdBersaglio = Nerina,
                Raggio = 3f,
                IdDialogo = RegoleEpilogo.DialogoAlto,
            });

            // 3. L'ultima scena: la porta della città se Lucio parte, i tetti dei tintori se resta.
            missione.Obiettivi.Add(new ObiettivoMissione
            {
                Tipo = TipoObiettivo.Raggiungi,
                Descrizione = "Raggiungi il punto dove finisce la tua storia",
                IdBersaglio = Destino,
                Raggio = 4f,
            });
            return missione;
        }
    }
}
