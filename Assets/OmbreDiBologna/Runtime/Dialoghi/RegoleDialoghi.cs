namespace OmbreDiBologna
{
    /// <summary>
    /// Il filtro dei sottotitoli nei dialoghi: con l'opzione spenta scorrono lo stesso, ma si leggono solo le battute con le
    /// scelte e quella che le precede (senza la domanda le scelte sarebbero mute).
    /// </summary>
    public static class RegoleDialoghi
    {
        public static bool SiMostra(Dialogo dialogo, BattutaDialogo battuta, bool sottotitoliAttivi)
        {
            if (battuta == null) return false;
            if (sottotitoliAttivi) return true;
            if (battuta.Scelte != null && battuta.Scelte.Count > 0) return true;
            var dopo = dialogo != null ? dialogo.Nodo(battuta.Prossimo) : null;
            return dopo != null && dopo.Scelte != null && dopo.Scelte.Count > 0;
        }
    }
}
