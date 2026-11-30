namespace OmbreDiBologna
{
    /// <summary>
    /// Quando un bersaglio che cammina (ser Anselmo) può muoversi. Prima del Segui deve restare fermo al suo posto: se
    /// partisse all'inizio della missione, Lucio lo troverebbe già dall'altra parte della piazza e il pedinamento non
    /// avrebbe senso. Vale anche dopo un <see cref="GestoreMissione.Riprova"/> o una ripresa da un salvataggio.
    /// </summary>
    public static class RegolePercorso
    {
        /// <summary>Vero se l'obiettivo attivo è il Segui (o uno dopo) e la missione non è fallita.</summary>
        public static bool PuoCamminare(int indiceObiettivo, int indiceSegui, StatoMissione stato) =>
            stato != StatoMissione.Fallita && indiceObiettivo >= indiceSegui;
    }
}
